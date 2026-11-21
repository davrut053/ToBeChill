"""ToBeChill: rilevazione YuNet e preparazione del volto per FERPlus."""
import math
from pathlib import Path

import cv2
import numpy as np


MODELLO = Path(__file__).resolve().parent / "models" / "face_detection_yunet_2023mar.onnx"
ETICHETTE = ("Occhio DX", "Occhio SX", "Naso", "Bocca DX", "Bocca SX")
# Valore iniziale da calibrare sulla webcam, misurato sul ritaglio 64 x 64.
SOGLIA_NITIDEZZA = 40.0


def prepara_volto(frame, volto):
    """Restituisce ritaglio, tensore valido e stato. Lavora sul frame originale."""
    x, y, w, h = volto[:4]
    occhi = volto[4:8].reshape(2, 2)
    if not np.isfinite(volto[:14]).all() or min(w, h) < 64:
        return None, None, "Volto piccolo o geometria non valida"

    dx, dy = occhi[1] - occhi[0]
    if dx <= 0 or math.hypot(dx, dy) < 8:
        return None, None, "Occhi non utilizzabili"

    # Una sola trasformazione ruota il volto e centra un ritaglio quadrato.
    centro = (float(x + w / 2), float(y + h / 2))
    lato = float(max(w, h))
    angolo = math.degrees(math.atan2(dy, dx))
    matrice = cv2.getRotationMatrix2D(centro, angolo, 64 / lato)
    matrice[:, 2] += np.array([31.5, 31.5]) - centro

    # Evita ritagli riempiti artificialmente quando il volto esce dal frame.
    vertici = np.float32([[[0, 0], [63, 0], [63, 63], [0, 63]]])
    origine = cv2.transform(vertici, cv2.invertAffineTransform(matrice))[0]
    altezza, larghezza = frame.shape[:2]
    if (origine < 0).any() or (origine > (larghezza - 1, altezza - 1)).any():
        return None, None, "Centra il volto"

    ritaglio = cv2.warpAffine(frame, matrice, (64, 64))
    grigio = cv2.cvtColor(ritaglio, cv2.COLOR_BGR2GRAY)
    nitidezza = cv2.Laplacian(grigio, cv2.CV_64F).var()
    if nitidezza < SOGLIA_NITIDEZZA:
        return grigio, None, f"Bassa nitidezza: {nitidezza:.0f}"

    tensore = grigio.astype(np.float32).reshape(1, 1, 64, 64)
    return grigio, tensore, f"Ritaglio valido - nitidezza: {nitidezza:.0f}"


def disegna_volto(frame, volto):
    x, y, w, h = map(int, volto[:4])
    cv2.rectangle(frame, (x, y), (x + w, y + h), (0, 255, 0), 2)
    for nome, punto in zip(ETICHETTE, volto[4:14].reshape(5, 2)):
        px, py = map(int, punto)
        cv2.circle(frame, (px, py), 3, (0, 255, 255), -1)
        cv2.putText(frame, nome, (px + 5, py - 5), cv2.FONT_HERSHEY_SIMPLEX,
                    0.4, (0, 255, 255), 1, cv2.LINE_AA)


def main():
    if input("Autorizzi ToBeChill a usare la webcam? [s/n] ").strip().lower() != "s":
        print("Webcam disattivata.")
        return
    if not MODELLO.is_file():
        print(f"Modello mancante: {MODELLO}")
        return

    rilevatore = cv2.FaceDetectorYN.create(str(MODELLO), "", (640, 480), 0.9)
    webcam = cv2.VideoCapture(0)
    try:
        if not webcam.isOpened():
            print("Impossibile aprire la webcam.")
            return
        webcam.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        webcam.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)
        print("Premi Q in una delle finestre video per uscire.")
        while True:
            letto, frame = webcam.read()
            if not letto:
                print("Fotogramma non disponibile.")
                break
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

            # Disegna solo dopo il preprocessing per tenere pulito l'input.
            if numero:
                for volto in volti:
                    disegna_volto(frame, volto)
            colore = (0, 255, 0) if tensore is not None else (0, 190, 255)
            cv2.putText(frame, stato, (12, 28), cv2.FONT_HERSHEY_SIMPLEX,
                        0.6, colore, 2, cv2.LINE_AA)
            if ritaglio is None:
                ritaglio = np.zeros((64, 64), dtype=np.uint8)
            anteprima = cv2.resize(ritaglio, (256, 256), interpolation=cv2.INTER_NEAREST)
            cv2.imshow("ToBeChill - Webcam", frame)
            cv2.imshow("ToBeChill - Ritaglio 64x64 (zoom 4x)", anteprima)
            if (cv2.waitKey(1) & 0xFF) in (ord("q"), ord("Q")):
                break
    finally:
        webcam.release()
        cv2.destroyAllWindows()


if __name__ == "__main__":
    main()
