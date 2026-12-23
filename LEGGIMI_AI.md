# ToBeChill · Modulo 1 · EfficientNet-B0 MTL

Nel branch AnalisiAI-2 il modulo usa YuNet e EfficientNet-B0 MTL. I pesi EfficientNet si scaricano una sola volta con scarica_modello_ai.py, che ne verifica lo SHA-256. I test sono indipendenti da Unity. Usa Python 3.12 a 64 bit.

## Installazione su Windows con PowerShell

Apri la radice della repository in VS Code e usa un terminale nella sua radice.

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe scarica_modello_ai.py
```

L'ultimo comando controlla i pesi EfficientNet e li scarica solo se mancano.

## Prove indipendenti

Esegui una prova per volta. Con l'ambiente virtuale attivo puoi usare direttamente python.

| Comando | Funzione |
|---|---|
| python test_webcam.py | Controlla la webcam e YuNet. Esci con Q. |
| python test_preprocessing_efficientnet.py | Controlla il ritaglio da 224 × 224. Esci con Q. |
| python test_efficientnet.py | Analisi in background e invio UDP locale su porta 5055 a 10 Hz. Stampa ogni secondo. Esci con Ctrl+C. |
| python verifica_efficientnet.py | Avvia automaticamente il processo AI e verifica ricezione, schema, latenza e STOP. Rimani inquadrato 30 secondi. |
| python prova_udp_ai.py | Verifica EMA e stati del protocollo senza webcam. |
| python prova_udp_ai.py "foto.png" | Aggiunge un test UDP con una foto locale di un volto frontale. |
| python benchmark_efficientnet.py | Misura i tempi sul primo frame valido. Puoi indicare il percorso di una foto come argomento. |

Il benchmark misura 100 iterazioni dopo 10 di riscaldamento. La pipeline include YuNet, preprocessing, inferenza ed EMA. Sono esclusi avvio, webcam e rete.

## UDP 1.2 e integrazione successiva

Dopo il clipping in [-1,1] e il filtro EMA (tau 0,35 s, scadenza 0,5 s), inviamo altered_state_score = max(0,-V) × max(0,A). Le soglie iniziali sono 0,125 e 0,275 incluse nella fascia superiore, con persistenza di 1 s. La trasformazione conserva le decisioni a parità di coordinate. Le prestazioni su persone reali richiedono ulteriori prove.

Il valore diagnostico s_ipo = max(0,-V) × max(0,-A) resta locale. Il Modulo 2 lo ricostruisce da V e A. Se raggiunge 0,20 per almeno un secondo può proporre il prato all’alba.

- python -m unittest -v test_contratto_v12 verifica dominio, soglie, persistenza, versione e casi JSON.
- python verifica_immagini.py usa i PNG presenti nella cartella locale emozioni (facoltativa).
- python contracts/v12/simula.py ricevi avvia un ricevitore UDP sulla porta 5055. Avvia test_efficientnet.py in un altro terminale.
- contracts/v12/casi.json contiene esempi per il nuovo contratto. I test C# leggono questi casi.

Unity Editor usa test_efficientnet.py dalla radice della repository. Completa prima la preparazione Python e avvia la scena InterfacciaSandbox senza altri processi sulla porta 5055. Gli strumenti 1.1 nella radice di contracts sono riservati alle prove storiche isolate.

Per una build Windows esegui da PowerShell ./crea_ai_windows.ps1 -CartellaBuild "C:\percorso\build" indicando la cartella contenente ToBeChill.exe. Il processo deve restare in modalità console per ricevere STOP. Il launcher nasconde la finestra. Verifica la build su Windows prima della distribuzione.

## Origine dei pesi

- [YuNet di OpenCV Zoo](https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet)
- [EfficientNet di EmotiEffLib](https://github.com/sb-ai-lab/EmotiEffLib/tree/main/models/affectnet_emotions/onnx)
