"""Acquisizione webcam condivisa e anteprima di prova autonoma."""
from pathlib import Path
from queue import Empty, Full, Queue
from threading import Thread
from time import monotonic, time_ns

import cv2


MODELLO = Path(__file__).resolve().parent / "models" / "face_detection_yunet_2023mar.onnx"
# DX e SX si riferiscono alla persona inquadrata.
ETICHETTE_PUNTI = ("Occhio DX", "Occhio SX", "Naso", "Bocca DX", "Bocca SX")


def crea_rilevatore():
    return cv2.FaceDetectorYN.create(str(MODELLO), "", (640, 480), 0.9)


def rileva_volti(rilevatore, frame):
    altezza, larghezza = frame.shape[:2]
    rilevatore.setInputSize((larghezza, altezza))
    _, volti = rilevatore.detect(frame)
    return volti


def disegna_volto(frame, volto):
    """Disegna il rettangolo del volto e i cinque punti facciali."""
    x, y, larghezza, altezza = map(int, volto[:4])
    cv2.rectangle(frame, (x, y), (x + larghezza, y + altezza), (0, 255, 0), 2)
    punti_facciali = volto[4:14].reshape(5, 2)
    for etichetta, punto in zip(ETICHETTE_PUNTI, punti_facciali):
        px, py = map(int, punto)
        cv2.circle(frame, (px, py), 3, (0, 255, 255), -1)
        cv2.putText(frame, etichetta, (px + 5, py - 5), cv2.FONT_HERSHEY_SIMPLEX,
                    0.4, (255, 255, 255), 1, cv2.LINE_AA)


def consenso_locale():
    return input("Autorizzi ToBeChill a usare la webcam? [s/n] ").strip().lower() == "s"


def apri_webcam(indice=0):
    webcam = cv2.VideoCapture(indice)
    if webcam.isOpened():
        webcam.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        webcam.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        webcam.set(cv2.CAP_PROP_FPS, 30)
        webcam.set(cv2.CAP_PROP_BUFFERSIZE, 1)
    return webcam


class Acquisizione(Thread):
    """La coda conserva solo il frame più recente con i tempi di lettura."""
    def __init__(self, indice, stop):
        super().__init__(daemon=True)
        self.indice = indice
        self.stop = stop
        self.frame = Queue(maxsize=1)

    def pubblica(self, dato):
        try:
            self.frame.put_nowait(dato)
        except Full:
            try:
                self.frame.get_nowait()
            except Empty:
                pass
            self.frame.put_nowait(dato)

    def run(self):
        while not self.stop.is_set():
            webcam = None
            try:
                webcam = apri_webcam(self.indice)
                while webcam.isOpened() and not self.stop.is_set():
                    ok, frame = webcam.read()
                    if not ok:
                        break
                    self.pubblica((monotonic(), time_ns() // 1_000_000, frame))
            except cv2.error:
                pass
            finally:
                if webcam is not None:
                    webcam.release()
            self.pubblica((None, None, None))
            self.stop.wait(0.25)


def esegui_anteprima(mostra, messaggio_avvio, messaggio_frame_mancante):
    webcam = apri_webcam()
    try:
        if not webcam.isOpened():
            print("Impossibile aprire la webcam.")
            return
        print(messaggio_avvio)
        while True:
            letto, frame = webcam.read()
            if not letto:
                print(messaggio_frame_mancante)
                break
            mostra(frame)
            if (cv2.waitKey(1) & 0xFF) in (ord("q"), ord("Q")):
                break
    finally:
        webcam.release()
        cv2.destroyAllWindows()


def main():
    if not consenso_locale():
        print("Webcam disattivata. Test terminato.")
        return
    if not MODELLO.is_file():
        print(f"Modello YuNet mancante. Percorso previsto: {MODELLO}")
        return
    rilevatore = crea_rilevatore()

    def mostra(frame):
        volti = rileva_volti(rilevatore, frame)
        stato = "Nessun volto"
        if volti is not None and len(volti) > 0:
            stato = f"Volti rilevati: {len(volti)}"
            for volto in volti:
                disegna_volto(frame, volto)
        cv2.putText(frame, stato, (15, 30), cv2.FONT_HERSHEY_SIMPLEX,
                    0.7, (255, 255, 255), 2, cv2.LINE_AA)
        cv2.imshow("ToBeChill - Punti facciali", frame)

    esegui_anteprima(mostra, "Webcam aperta. Premi Q nella finestra video per uscire.",
                     "La webcam non ha restituito un fotogramma.")


if __name__ == "__main__":
    main()