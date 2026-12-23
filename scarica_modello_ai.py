"""Installa solo il modello alternativo. Non sovrascrive pesi diversi."""
import hashlib
from pathlib import Path
from urllib.request import urlopen

nome = "enet_b0_8_va_mtl.onnx"
url = "https://raw.githubusercontent.com/sb-ai-lab/EmotiEffLib/main/models/affectnet_emotions/onnx/" + nome
sha = "c43e056ad388d4a8dc911832b8291435b2af537f967e5870ebd731574ec7e812"
dest = Path(__file__).resolve().parent / "models" / nome
dest.parent.mkdir(exist_ok=True)
if dest.exists():
    dati = dest.read_bytes()
else:
    with urlopen(url, timeout=90) as risposta:
        dati = risposta.read()
if hashlib.sha256(dati).hexdigest() != sha:
    raise SystemExit("SHA-256 diverso dalla versione testata. Verifica il file e la fonte.")
if not dest.exists():
    with dest.open("xb") as file:
        file.write(dati)
print("Modello verificato:", dest)
