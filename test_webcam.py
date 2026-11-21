from pathlib import Path

import cv2


MODELLO = (
    Path(__file__).resolve().parent
    / "models"
    / "face_detection_yunet_2023mar.onnx"
)

# Ordine dei cinque punti restituiti da YuNet.
# DX e SX si riferiscono alla persona inquadrata.
ETICHETTE_PUNTI = (
    "Occhio DX",
    "Occhio SX",
    "Naso",
    "Bocca DX",
    "Bocca SX",
)


def disegna_volto(frame, volto):
    """Disegna il rettangolo del volto e i cinque punti facciali."""
    x, y, larghezza, altezza = map(int, volto[:4])
    cv2.rectangle(
        frame,
        (x, y),
        (x + larghezza, y + altezza),
        (0, 255, 0),
        2,
    )

    # Le dieci coordinate successive formano cinque coppie (x, y).
    punti_facciali = volto[4:14].reshape(5, 2)

    for etichetta, punto in zip(ETICHETTE_PUNTI, punti_facciali):
        px, py = map(int, punto)

        cv2.circle(frame, (px, py), 3, (0, 255, 255), -1)
        cv2.putText(
            frame,
            etichetta,
            (px + 5, py - 5),
            cv2.FONT_HERSHEY_SIMPLEX,
            0.4,
            (0, 255, 255),
            1,
            cv2.LINE_AA,
        )


def main():
    consenso = input("Autorizzi ToBeChill a usare la webcam? [s/n] ")
    if consenso.strip().lower() != "s":
        print("Webcam disattivata. Test terminato.")
        return

    if not MODELLO.is_file():
        print(f"Modello YuNet mancante. Percorso previsto: {MODELLO}")
        return

    rilevatore = cv2.FaceDetectorYN.create(
        str(MODELLO), "", (640, 480), 0.9
    )

    webcam = cv2.VideoCapture(0)

    try:
        if not webcam.isOpened():
            print("Impossibile aprire la webcam.")
            return

        webcam.set(cv2.CAP_PROP_FRAME_WIDTH, 640)
        webcam.set(cv2.CAP_PROP_FRAME_HEIGHT, 480)

        print("Webcam aperta. Premi Q nella finestra video per uscire.")

        while True:
            letto, frame = webcam.read()
            if not letto:
                print("La webcam non ha restituito un fotogramma.")
                break

            # Usa la risoluzione effettivamente fornita dalla webcam.
            altezza, larghezza = frame.shape[:2]
            rilevatore.setInputSize((larghezza, altezza))
            _, volti = rilevatore.detect(frame)

            stato = "Nessun volto"
            if volti is not None and len(volti) > 0:
                stato = f"Volti rilevati: {len(volti)}"
                for volto in volti:
                    disegna_volto(frame, volto)

            cv2.putText(
                frame,
                stato,
                (15, 30),
                cv2.FONT_HERSHEY_SIMPLEX,
                0.7,
                (255, 255, 255),
                2,
                cv2.LINE_AA,
            )
            cv2.imshow("ToBeChill - Punti facciali", frame)

            tasto = cv2.waitKey(1) & 0xFF
            if tasto in (ord("q"), ord("Q")):
                break

    finally:
        webcam.release()
        cv2.destroyAllWindows()


if __name__ == "__main__":
    main()