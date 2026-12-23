"""Benchmark EfficientNet su una foto locale o sul primo frame webcam valido."""
import sys
from time import perf_counter
import cv2
import numpy as np
import test_efficientnet as eff
from test_webcam import crea_rilevatore, consenso_locale, apri_webcam


def acquisisci():
    if len(sys.argv) > 1:
        frame = cv2.imread(sys.argv[1])
        if frame is None:
            raise SystemExit("Immagine non leggibile")
        return frame
    if not consenso_locale():
        raise SystemExit("Webcam disattivata")
    webcam = apri_webcam(0)
    rilevatore = crea_rilevatore()
    try:
        for _ in range(150):
            ok, frame = webcam.read()
            if ok and eff.analizza_frame(rilevatore, frame)[2] is not None:
                return frame
    finally:
        webcam.release()
    raise SystemExit("Nessun volto valido")


def misura(frame, rete):
    rilevatore = crea_rilevatore()
    calcolo = eff.CalcolatoreVAS()
    tempi = []
    for i in range(110):
        inizio = perf_counter()
        _, _, x, stato = eff.analizza_frame(rilevatore, frame)
        if x is None:
            raise SystemExit(stato)
        t = perf_counter()
        dati = eff.classifica(rete, x)
        fine = perf_counter()
        metriche = calcolo.aggiorna(*dati, inizio)
        if i >= 10:
            tempi.append((fine - t, perf_counter() - inizio))
    print(eff.__name__, metriche["dominant_expression"])
    for nome, valori in zip(("Inferenza", "Pipeline"), np.array(tempi).T):
        mediana, p95 = np.percentile(valori * 1000, [50, 95])
        print(f"{nome}: mediana {mediana:.2f} ms, p95 {p95:.2f} ms")


if __name__ == "__main__":
    cv2.setNumThreads(1)
    frame = acquisisci()
    misura(frame, eff.carica_rete())
