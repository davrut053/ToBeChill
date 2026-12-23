"""ToBeChill: rilevazione YuNet e preparazione del volto per EfficientNet."""
from test_webcam import (MODELLO, apri_webcam, consenso_locale, crea_rilevatore,
                         disegna_volto, esegui_anteprima, rileva_volti)

import math

import cv2
import numpy as np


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
    matrice = cv2.getRotationMatrix2D(centro, angolo, 224 / lato)
    matrice[:, 2] += np.array([111.5, 111.5]) - centro

    # Evita ritagli riempiti artificialmente quando il volto esce dal frame.
    vertici = np.float32([[[0, 0], [223, 0], [223, 223], [0, 223]]])
    origine = cv2.transform(vertici, cv2.invertAffineTransform(matrice))[0]
    altezza, larghezza = frame.shape[:2]
    if (origine < 0).any() or (origine > (larghezza - 1, altezza - 1)).any():
        return None, None, "Centra il volto"

    ritaglio = cv2.warpAffine(frame, matrice, (224, 224))
    piccolo = cv2.resize(ritaglio, (64, 64), interpolation=cv2.INTER_AREA)
    grigio = cv2.cvtColor(piccolo, cv2.COLOR_BGR2GRAY)
    nitidezza = cv2.Laplacian(grigio, cv2.CV_64F).var()
    if nitidezza < SOGLIA_NITIDEZZA:
        return ritaglio, None, f"Bassa nitidezza: {nitidezza:.0f}"

    tensore = cv2.cvtColor(ritaglio, cv2.COLOR_BGR2RGB).astype(np.float32) / 255.0
    tensore -= np.float32([0.485, 0.456, 0.406])
    tensore /= np.float32([0.229, 0.224, 0.225])
    tensore = np.ascontiguousarray(tensore.transpose(2, 0, 1)[None])
    return ritaglio, tensore, f"Ritaglio valido - nitidezza: {nitidezza:.0f}"


def analizza_frame(rilevatore, frame):
    volti = rileva_volti(rilevatore, frame)
    if volti is None or len(volti) == 0:
        return volti, None, None, "Nessun volto"
    if len(volti) > 1:
        return volti, None, None, "Piu volti: inquadra una sola persona"
    return volti, *prepara_volto(frame, volti[0])


def main():
    if not consenso_locale():
        print("Webcam disattivata.")
        return
    if not MODELLO.is_file():
        print(f"Modello mancante: {MODELLO}")
        return

    rilevatore = crea_rilevatore()

    def mostra(frame):
        volti, ritaglio, tensore, stato = analizza_frame(rilevatore, frame)

        # Disegna solo dopo il preprocessing per tenere pulito l'input.
        if volti is not None:
            for volto in volti:
                disegna_volto(frame, volto)
        colore = (0, 255, 0) if tensore is not None else (0, 190, 255)
        cv2.putText(frame, stato, (12, 28), cv2.FONT_HERSHEY_SIMPLEX,
                    0.6, colore, 2, cv2.LINE_AA)
        if ritaglio is None:
            ritaglio = np.zeros((64, 64), dtype=np.uint8)
        anteprima = cv2.resize(ritaglio, (256, 256), interpolation=cv2.INTER_NEAREST)
        cv2.imshow("ToBeChill - Webcam", frame)
        cv2.imshow("ToBeChill - Ritaglio 224x224", anteprima)

    esegui_anteprima(mostra, "Premi Q in una delle finestre video per uscire.",
                     "Fotogramma non disponibile.")


if __name__ == "__main__":
    main()
