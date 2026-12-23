from pathlib import Path
import cv2
import test_efficientnet as ai

rete = ai.carica_rete()
det = ai.crea_rilevatore()
foto_test = sorted((Path(__file__).resolve().parent / "emozioni").glob("*.png"))
if not foto_test:
    raise SystemExit("Inserisci i file PNG nella cartella emozioni.")
for foto in foto_test:
    frame = cv2.imread(str(foto))
    if frame is None:
        print(foto.name, "illeggibile")
        continue
    _, _, x, stato = ai.analizza_frame(det, frame)
    if x is None:
        print(foto.name, stato)
        continue
    p, va = ai.classifica(rete, x)
    classe = ai.CLASSI[p.argmax()]
    m = ai.CalcolatoreVAS().aggiorna(p, va, 1.0)
    print(f"{foto.stem:10} -> {classe:10} {p.max():6.2%} "
          f"V={m['valence']:+.3f} A={m['arousal']:+.3f} "
          f"S={m['altered_state_score']:.3f} S_ipo={m['s_ipo']:.3f}")
