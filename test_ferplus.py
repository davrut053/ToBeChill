"""ToBeChill: classificazione FERPlus sui ritagli validi della webcam."""
import json
from threading import Event, Lock, Thread
from time import monotonic, time_ns

import cv2
import numpy as np

from test_preprocessing import MODELLO, disegna_volto, prepara_volto

MODELLO_FERPLUS = MODELLO.with_name("emotion-ferplus-8.onnx")
CLASSI = ("neutral", "happiness", "surprise", "sadness",
          "anger", "disgust", "fear", "contempt")


# Coordinate (valence, arousal) del prototipo nello stesso ordine di CLASSI.
COORDINATE_VA = np.array([
    (0.00, 0.00),    # neutral
    (0.75, 0.55),    # happiness
    (0.20, 0.75),    # surprise
    (-0.70, -0.50),  # sadness
    (-0.70, 0.70),   # anger
    (-0.70, 0.25),   # disgust
    (-0.75, 0.65),   # fear
    (-0.45, 0.10),   # contempt
])


INTERVALLO_OUTPUT_S = 1.0
TAU_EMA_S = 0.35
SCADENZA_S = 0.5
SOGLIA_MODERATA = 0.25
SOGLIA_ALTA = 0.55
PERSISTENZA_S = 1.0  # Valore iniziale da calibrare nelle prove del prototipo.


class CalcolatoreVAS:
    """Mantiene il filtro di una sessione. Usa tempi di acquisizione monotoni in secondi."""

    def __init__(self, tau=TAU_EMA_S):
        if not np.isfinite(tau) or tau <= 0:
            raise ValueError("La costante di tempo deve essere positiva e finita.")
        self.tau = tau
        self.reset()

    def reset(self):
        self.filtrate = None
        self.ultimo_tempo = None
        self.interrompi()

    def interrompi(self):
        """Sospende la decisione. La memoria EMA scade dopo SCADENZA_S."""
        self.candidata = None
        self.inizio_candidata = None
        self.confermata = None

    def aggiorna(self, probabilita, tempo):
        """Riceve il vettore dopo softmax e restituisce metriche e diagnostica del frame."""
        p = np.asarray(probabilita, dtype=float)
        if (p.shape != (len(CLASSI),) or not np.isfinite(p).all()
                or np.any(p < 0) or not np.isclose(p.sum(), 1, atol=1e-6, rtol=0)):
            self.interrompi()
            raise ValueError("Distribuzione FERPlus non valida.")
        if not np.isfinite(tempo) or (self.ultimo_tempo is not None and tempo <= self.ultimo_tempo):
            self.reset()
            raise ValueError("Timestamp non valido.")
        p = p / p.sum()
        if self.ultimo_tempo is None or tempo - self.ultimo_tempo > SCADENZA_S:
            self.interrompi()
            self.filtrate = p.copy()
        else:
            alpha = -np.expm1(-(tempo - self.ultimo_tempo) / self.tau)
            self.filtrate += alpha * (p - self.filtrate)
        self.ultimo_tempo = tempo
        v, a = map(float, self.filtrate @ COORDINATE_VA)
        s = 2 * max(0.0, -v) * max(0.0, a)
        if s >= SOGLIA_ALTA:
            fascia = "alta"
        elif s >= SOGLIA_MODERATA:
            fascia = "moderata"
        else:
            fascia = "bassa"
        if fascia != self.candidata:
            self.candidata = fascia
            self.inizio_candidata = tempo
        if tempo - self.inizio_candidata >= PERSISTENZA_S:
            self.confermata = fascia

        ordinate = np.sort(p)
        positive = p[p > 0]
        return {
            "valence": v, "arousal": a, "altered_state_score": s,
            "fascia_confermata": self.confermata,
            "dominant_expression": CLASSI[int(np.argmax(p))],
            "max_model_probability": float(ordinate[-1]),
            "probability_margin": float(ordinate[-1] - ordinate[-2]),
            "entropy_bits": float(-np.sum(positive * np.log2(positive))),
        }


def classifica(rete, tensore):
    """Calcola gli otto punteggi normalizzati nell'ordine di CLASSI."""
    rete.setInput(tensore)
    logits = rete.forward().reshape(-1)
    if logits.size != len(CLASSI) or not np.isfinite(logits).all():
        raise ValueError("Uscita FERPlus inattesa: servono otto valori finiti.")
    pesi = np.exp(logits - np.max(logits))
    return pesi / pesi.sum()


def crea_messaggio(sequence_id, acquisizione_ms, emissione_ms, numero_volti,
                   ritaglio_valido, metriche, obsoleto):
    """Serializza lo stato del singolo fotogramma secondo lo schema UDP 1.1."""
    if acquisizione_ms is None:
        qualita = "frame_unavailable"
    elif obsoleto:
        qualita = "stale"
    elif numero_volti == 0:
        qualita = "face_missing"
    elif numero_volti > 1:
        qualita = "multiple_faces"
    elif not ritaglio_valido:
        qualita = "low_quality"
    elif metriche is None:
        qualita = "invalid_metrics"
    else:
        qualita = "ok"

    messaggio = {
        "schema_version": "1.1",
        "sequence_id": sequence_id,
        "capture_timestamp_unix_ms": acquisizione_ms,
        "sent_timestamp_unix_ms": emissione_ms,
        "tracking_valid": numero_volti == 1 and not obsoleto,
        "metrics_valid": qualita == "ok",
        "quality_flag": qualita,
    }
    for campo in ("valence", "arousal", "altered_state_score",
                  "dominant_expression", "max_model_probability"):
        messaggio[campo] = metriche[campo] if qualita == "ok" else None
    return json.dumps(messaggio, separators=(",", ":"), allow_nan=False)


class UscitaTerminale(Thread):
    """Pubblica una fotografia dello stato, indipendentemente dai tempi di OpenCV."""

    def __init__(self):
        super().__init__(daemon=True)
        self.stop_event = Event()
        self.lock = Lock()
        self.campione = (None, None, 0, False, None)

    def aggiorna(self, tempo, timestamp, numero, valido, metriche):
        with self.lock:
            self.campione = (tempo, timestamp, numero, valido, metriche)

    def run(self):
        sequenza = 0
        scadenza = monotonic()
        while not self.stop_event.is_set():
            with self.lock:
                tempo, timestamp, numero, valido, metriche = self.campione
            sequenza += 1
            obsoleto = tempo is not None and monotonic() - tempo > SCADENZA_S
            print(crea_messaggio(sequenza, timestamp, time_ns() // 1_000_000,
                                 numero, valido, metriche, obsoleto), end="\n\n", flush=True)
            scadenza += INTERVALLO_OUTPUT_S
            if scadenza <= monotonic():
                scadenza = monotonic() + INTERVALLO_OUTPUT_S
            self.stop_event.wait(max(0.0, scadenza - monotonic()))


def main():
    if input("Autorizzi ToBeChill a usare la webcam? [s/n] ").strip().lower() != "s":
        print("Webcam disattivata.")
        return
    if not MODELLO.is_file():
        print(f"Modello mancante: {MODELLO}")
        return

    if not MODELLO_FERPLUS.is_file():
        print(f"Modello FERPlus mancante: {MODELLO_FERPLUS}")
        return
    try:
        rete = cv2.dnn.readNetFromONNX(str(MODELLO_FERPLUS))
    except cv2.error as errore:
        print(f"Impossibile caricare FERPlus. Controlla il download: {errore}")
        return

    rilevatore = cv2.FaceDetectorYN.create(str(MODELLO), "", (640, 480), 0.9)
    uscita = UscitaTerminale()
    webcam = cv2.VideoCapture(0)
    try:
        if not webcam.isOpened():
            print("Impossibile aprire la webcam.")
            return
        webcam.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        webcam.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        print("Premi Q in una delle finestre video per uscire.")
        calcolatore = CalcolatoreVAS()
        print("Output JSON attivo: un messaggio al secondo.", flush=True)
        uscita.start()
        while True:
            letto, frame = webcam.read()
            tempo_frame = monotonic()
            acquisizione_ms = time_ns() // 1_000_000
            if not letto:
                uscita.aggiorna(None, None, 0, False, None)
                calcolatore.interrompi()
                if (cv2.waitKey(100) & 0xFF) in (ord("q"), ord("Q")):
                    break
                continue
            altezza, larghezza = frame.shape[:2]
            rilevatore.setInputSize((larghezza, altezza))
            _, volti = rilevatore.detect(frame)
            numero = 0 if volti is None else len(volti)
            ritaglio = tensore = None
            stato = "Nessun volto"
            if numero == 1:
                ritaglio, tensore, stato = prepara_volto(frame, volti[0])
            elif numero > 1:
                stato = "Piu volti: inquadra una sola persona"

            metriche = None
            if tensore is not None:
                try:
                    probabilita = classifica(rete, tensore)
                    metriche = calcolatore.aggiorna(probabilita, tempo_frame)
                except ValueError as errore:
                    stato = str(errore)
                    calcolatore.interrompi()
            elif numero > 1:
                calcolatore.reset()
            else:
                calcolatore.interrompi()

            uscita.aggiorna(tempo_frame, acquisizione_ms, numero, tensore is not None, metriche)

            risultato = "FERPlus: in attesa di dati validi"
            indicatori = "V/A/S: non disponibili"
            if metriche is not None:
                risultato = (f"FERPlus: {metriche['dominant_expression']} "
                             f"({metriche['max_model_probability']:.1%})")
                indicatori = (f"V: {metriche['valence']:+.3f}   A: {metriche['arousal']:+.3f}   "
                              f"S: {metriche['altered_state_score']:.3f}")

                fascia = metriche["fascia_confermata"] or "in verifica"
                indicatori += f"   Fascia: {fascia}"

            # Disegna solo dopo il preprocessing per tenere pulito l'input.
            if numero:
                for volto in volti:
                    disegna_volto(frame, volto)
            colore = (0, 255, 0) if metriche is not None else (0, 190, 255)
            cv2.putText(frame, stato, (12, 28), cv2.FONT_HERSHEY_SIMPLEX,
                        0.6, colore, 2, cv2.LINE_AA)
            cv2.putText(frame, risultato, (12, 55), cv2.FONT_HERSHEY_SIMPLEX,
                        0.6, colore, 2, cv2.LINE_AA)
            cv2.putText(frame, indicatori, (12, 82), cv2.FONT_HERSHEY_SIMPLEX,
                        0.6, colore, 2, cv2.LINE_AA)
            if ritaglio is None:
                ritaglio = np.zeros((64, 64), dtype=np.uint8)
            anteprima = cv2.resize(ritaglio, (256, 256), interpolation=cv2.INTER_NEAREST)
            cv2.imshow("ToBeChill - Webcam", frame)
            cv2.imshow("ToBeChill - Ritaglio 64x64 (zoom 4x)", anteprima)
            if (cv2.waitKey(1) & 0xFF) in (ord("q"), ord("Q")):
                break
    finally:
        uscita.stop_event.set()
        if uscita.is_alive():
            uscita.join()
        webcam.release()
        cv2.destroyAllWindows()


if __name__ == "__main__":
    main()
