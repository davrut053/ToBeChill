# ToBeChill · Modulo 1 · EfficientNet-B0 MTL

Il modulo usa YuNet e EfficientNet-B0 MTL. I pesi EfficientNet si scaricano una sola volta con scarica_modello_ai.py, che ne verifica lo SHA-256. Usa Python 3.12 a 64 bit.

## Installazione su Windows con PowerShell

Apri la radice della repository in VS Code e usa un terminale nella sua radice.

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe scarica_modello_ai.py
```

L'ultimo comando controlla i pesi EfficientNet e li scarica solo se mancano.

## UDP 1.2 e integrazione

Dopo il clipping in [-1,1] e il filtro EMA (tau 0,35 s, scadenza 0,5 s), inviamo altered_state_score = max(0,-V) × max(0,A). Le soglie iniziali sono 0,125 e 0,275 incluse nella fascia superiore, con persistenza di 1 s. La trasformazione conserva le decisioni a parità di coordinate. Le prestazioni su persone reali richiedono ulteriori prove.

Il valore diagnostico s_ipo = max(0,-V) × max(0,-A) resta locale. Il Modulo 2 lo ricostruisce da V e A. Se raggiunge 0,20 per almeno un secondo può proporre il prato all’alba.

Unity Editor usa test_efficientnet.py dalla radice della repository. Completa prima la preparazione Python e avvia la scena InterfacciaSandbox senza altri processi sulla porta 5055.

Per una build Windows esegui da PowerShell ./crea_ai_windows.ps1 -CartellaBuild "C:\percorso\build" indicando la cartella contenente ToBeChill.exe. Il processo deve restare in modalità console per ricevere STOP. Il launcher nasconde la finestra. Verifica la build su Windows prima della distribuzione.

## Origine dei pesi

- [YuNet di OpenCV Zoo](https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet)
- [EfficientNet di EmotiEffLib](https://github.com/sb-ai-lab/EmotiEffLib/tree/main/models/affectnet_emotions/onnx)
