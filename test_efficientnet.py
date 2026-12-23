"""ToBeChill: classificazione EfficientNet sui ritagli validi della webcam."""
import argparse
import json
import socket
import sys
from queue import Empty
from threading import Event, Lock, Thread
from time import monotonic, time_ns

import cv2
import numpy as np

import onnxruntime as ort

from test_preprocessing_efficientnet import MODELLO, analizza_frame
from test_webcam import Acquisizione, consenso_locale, crea_rilevatore

MODELLO_EFFICIENTNET = MODELLO.with_name("enet_b0_8_va_mtl.onnx")
# Ordine delle otto uscite di HSEmotion. Le ultime due sono V e A.
CLASSI = ("anger", "contempt", "disgust", "fear",
          "happiness", "neutral", "sadness", "surprise")


INTERVALLO_OUTPUT_S = 1.0
TAU_EMA_S = 0.35
SCADENZA_S = 0.5
SOGLIA_MODERATA = 0.125
SOGLIA_ALTA = 0.275
PERSISTENZA_S = 1.0  # Valore iniziale da calibrare nelle prove del prototipo.


class CalcolatoreVAS:
    """Mantiene il filtro di una sessione. Usa tempi di acquisizione monotoni in secondi."""

    def __init__(self, tau=TAU_EMA_S):
        if not np.isfinite(tau) or tau <= 0:
            raise ValueError("La costante di tempo deve essere positiva e finita.")
        self.tau = tau
        self.reset()

    def reset(self):
        self.va = None
        self.ultimo_tempo = None
        self.interrompi()

    def interrompi(self):
        """Sospende la decisione. La memoria EMA scade dopo SCADENZA_S."""
        self.candidata = None
        self.inizio_candidata = None
        self.confermata = None

    def aggiorna(self, probabilita, va, tempo):
        """Riceve le probabilità e le stime V-A e restituisce metriche e diagnostica del frame."""
        p = np.asarray(probabilita, dtype=float)
        if (p.shape != (len(CLASSI),) or not np.isfinite(p).all()
                or np.any(p < 0) or not np.isclose(p.sum(), 1, atol=1e-6, rtol=0)):
            self.interrompi()
            raise ValueError("Distribuzione EfficientNet non valida.")
        if not np.isfinite(tempo) or (self.ultimo_tempo is not None and tempo <= self.ultimo_tempo):
            self.reset()
            raise ValueError("Timestamp non valido.")
        va = np.asarray(va, dtype=float)
        if va.shape != (2,) or not np.isfinite(va).all():
            raise ValueError("Valence o arousal non validi")
        # La testa di regressione può superare gli estremi del contratto.
        va = np.clip(va, -1.0, 1.0)
        p = p / p.sum()
        if self.ultimo_tempo is None or tempo - self.ultimo_tempo > SCADENZA_S:
            self.interrompi()
            self.va = va.copy()
        else:
            alpha = -np.expm1(-(tempo - self.ultimo_tempo) / self.tau)
            self.va += alpha * (va - self.va)
        self.ultimo_tempo = tempo
        v, a = map(float, self.va)
        # EMA su coordinate limitate a [-1, 1]. Entrambi gli indici sono in [0, 1].
        negativo = max(0.0, -v)
        s = negativo * max(0.0, a)
        s_ipo = negativo * max(0.0, -a)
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
            "s_ipo": s_ipo,  # Solo diagnostica locale, escluso dallo schema UDP.
            "fascia_confermata": self.confermata,
            "dominant_expression": CLASSI[int(np.argmax(p))],
            "max_model_probability": float(ordinate[-1]),
            "probability_margin": float(ordinate[-1] - ordinate[-2]),
            "entropy_bits": float(-np.sum(positive * np.log2(positive))),
        }


def carica_rete():
    opzioni = ort.SessionOptions()
    opzioni.intra_op_num_threads = 1
    rete = ort.InferenceSession(str(MODELLO_EFFICIENTNET), opzioni,
                                providers=["CPUExecutionProvider"])
    classifica(rete, np.zeros((1, 3, 224, 224), dtype=np.float32))
    return rete


def classifica(rete, tensore):
    nome = rete.get_inputs()[0].name
    risultato = rete.run(None, {nome: tensore})[0]
    if risultato.shape != (1, 10) or not np.isfinite(risultato).all():
        raise ValueError("Attesa una riga di 8 logits, valence e arousal")
    logits = risultato[0, :8].astype(float)
    pesi = np.exp(logits - logits.max())
    return pesi / pesi.sum(), risultato[0, 8:].astype(float)


def crea_messaggio(sequence_id, acquisizione_ms, emissione_ms, numero_volti,
                   ritaglio_valido, metriche, obsoleto):
    """Serializza lo stato del singolo fotogramma secondo lo schema UDP 1.2."""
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
        "schema_version": "1.2",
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


class UscitaUDP(Thread):
    """Pubblica una fotografia dello stato, indipendentemente dai tempi di OpenCV."""

    def __init__(self, indirizzo, stop, terminale):
        super().__init__(daemon=True)
        self.indirizzo = indirizzo
        self.terminale = terminale
        self.errore = None
        self.stop_event = stop
        self.lock = Lock()
        self.campione = (None, None, 0, False, None)

    def aggiorna(self, tempo, timestamp, numero, valido, metriche):
        with self.lock:
            self.campione = (tempo, timestamp, numero, valido, metriche)

    def run(self):
        try:
            with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
                self.trasmetti(sock)
        except OSError as errore:
            self.errore = errore
            self.stop_event.set()

    def trasmetti(self, sock):
        sequenza = 0
        scadenza = prossima_stampa = monotonic()
        while not self.stop_event.is_set():
            with self.lock:
                tempo, timestamp, numero, valido, metriche = self.campione
            ora = monotonic()
            sequenza += 1
            dati = crea_messaggio(sequenza, timestamp, time_ns() // 1_000_000,
                                  numero, valido, metriche,
                                  tempo is not None and ora - tempo > SCADENZA_S)
            sock.sendto(dati.encode("utf-8"), self.indirizzo)
            if self.terminale and ora >= prossima_stampa:
                print(dati, end="\n\n", flush=True)
                prossima_stampa += INTERVALLO_OUTPUT_S
                if prossima_stampa <= ora:
                    prossima_stampa = ora + INTERVALLO_OUTPUT_S
            scadenza += 0.1
            if scadenza <= ora:
                scadenza = ora + 0.1
            self.stop_event.wait(max(0.0, scadenza - monotonic()))


def ascolta_arresto(stop):
    for riga in sys.stdin:
        if riga.strip().upper() == "STOP":
            break
    stop.set()  # Anche la chiusura della pipe da parte di Unity termina la sessione.


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", action="store_true", help="Consenso già raccolto dalla GUI")
    parser.add_argument("--host", choices=["127.0.0.1"], default="127.0.0.1")
    parser.add_argument("--port", type=int, default=5055)
    parser.add_argument("--camera", type=int, default=0)
    args = parser.parse_args()
    if not 1 <= args.port <= 65535 or args.camera < 0:
        parser.error("Porta o indice webcam fuori intervallo.")
    if not args.unity and not consenso_locale():
        print("Webcam disattivata.")
        return 0
    if not MODELLO.is_file():
        print(f"Modello mancante: {MODELLO}", file=sys.stderr)
        return 1

    if not MODELLO_EFFICIENTNET.is_file():
        print(f"Modello EfficientNet mancante: {MODELLO_EFFICIENTNET}", file=sys.stderr)
        return 1
    try:
        rete = carica_rete()
    except Exception as errore:
        print(f"Impossibile caricare EfficientNet. Controlla il download: {errore}", file=sys.stderr)
        return 1

    rilevatore = crea_rilevatore()
    stop = Event()
    acquisizione = Acquisizione(args.camera, stop)
    uscita = UscitaUDP((args.host, args.port), stop, terminale=not args.unity)
    calcolatore = CalcolatoreVAS()
    if args.unity:
        Thread(target=ascolta_arresto, args=(stop,), daemon=True).start()
    else:
        print("Webcam attiva senza anteprima. Premi Ctrl+C nel terminale per terminare.")
    try:
        uscita.start()
        acquisizione.start()
        while not stop.is_set():
            try:
                tempo_frame, acquisizione_ms, frame = acquisizione.frame.get(timeout=0.1)
            except Empty:
                continue
            if frame is None:
                uscita.aggiorna(None, None, 0, False, None)
                calcolatore.interrompi()
                continue
            volti, _, tensore, _ = analizza_frame(rilevatore, frame)
            numero = 0 if volti is None else len(volti)
            metriche = None
            if tensore is not None:
                try:
                    probabilita, va = classifica(rete, tensore)
                    metriche = calcolatore.aggiorna(probabilita, va, tempo_frame)
                except (ValueError, cv2.error):
                    calcolatore.interrompi()
            elif numero > 1:
                calcolatore.reset()
            else:
                calcolatore.interrompi()

            uscita.aggiorna(tempo_frame, acquisizione_ms, numero, tensore is not None, metriche)
    except KeyboardInterrupt:
        pass
    finally:
        stop.set()
        if acquisizione.is_alive():
            acquisizione.join(timeout=1)
        if uscita.is_alive():
            uscita.join()
    if uscita.errore:
        print(f"Errore UDP: {uscita.errore}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())

