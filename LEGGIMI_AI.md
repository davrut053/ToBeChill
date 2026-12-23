# ToBeChill · Modulo 1 · EfficientNet-B0 MTL

Nel branch AnalisiAI-2 il modulo usa YuNet e EfficientNet-B0 MTL. I pesi EfficientNet si scaricano una sola volta con scarica_modello_ai.py, che ne verifica lo SHA-256. I test sono indipendenti da Unity. Usa Python 3.12 a 64 bit.

## Installazione su Windows con PowerShell

Apri la radice della repository in VS Code e usa un terminale nella sua radice.

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt -r requirements_efficientnet.txt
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

Il valore diagnostico s_ipo = max(0,-V) × max(0,-A) resta locale. Il Modulo 2 potrà ricostruirlo con gli stessi V e A senza nuovi campi JSON. Nessun suggerimento automatico per la tristezza viene introdotto in questa fase.

- python -m unittest -v test_contratto_v12 verifica dominio, soglie, persistenza, versione e casi JSON.
- python verifica_immagini.py usa i PNG presenti nella cartella locale emozioni (facoltativa).
- python contracts/v12/simula.py ricevi avvia un ricevitore UDP sulla porta 5055. Avvia test_efficientnet.py in un altro terminale.
- contracts/v12/casi.json contiene esempi per il nuovo contratto. Le azioni C# sono attese future.

La versione 1.1 e i suoi test restano disponibili separatamente per il ricevitore attuale. Prima di collegare la 1.2 a Unity aggiornare PacketValidator.cs (versione e formula), DecisionEngine.cs (soglie), test C# e GestoreProcessoAI.cs (scriptEditor e impostazioni serializzate). Non usare il validatore 1.1 per la nuova pipeline.

## Origine dei pesi

- [YuNet di OpenCV Zoo](https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet)
- [EfficientNet di EmotiEffLib](https://github.com/sb-ai-lab/EmotiEffLib/tree/main/models/affectnet_emotions/onnx)
