# ToBeChill · Correzioni ad alta priorità

Riferimento alla sezione «Priorità alta» di *ToBeChill · Punti da decidere con il gruppo*, pagine 1–2. La tabella usa gli stessi numeri del PDF.

| Punto | Blocchi | Modifica | File principali |
| --- | --- | --- | --- |
| 1 · Identificativi degli stimoli | 3, 4, 2 | Il questionario offre dieci esclusioni individuali nelle sezioni **Suoni** ed **Elementi in movimento**. Il profilo usa gli ID riconosciuti da Ambienti e Decisioni li inoltra prima dell'ingresso in stanza. | `CatalogoStimoli.cs`, `QuestionarioPanelUI.cs`, `LocalProfileStore.cs` |
| 2 · Uscita dalla stanza | 3, 2, 4 | Il ritorno al menu e la chiusura della sessione usano `EsciScena()`. Decisioni azzera lo stato della stanza e Ambienti scarica la scena additiva, anche se la richiesta arriva durante il caricamento. Il menu torna a essere la scena attiva quando viene scaricata la stanza attiva. | `Contratti.cs`, `UIManager.cs`, `SessioneUtente.cs`, `DecisionUnityAdapter.cs`, `DecisionController.cs`, `ControllerAmbiente.cs`, `StanzaPanelUI.cs`, `AmbienteFittizio.cs` |
| 3 · Cambio di consenso nella stanza | 2, 3, 4 | Alla riapertura del ricevitore, la sessione chiede di nuovo la stanza corrente o in caricamento. Se è già aperta, Ambienti invia `StatoAmbiente` con i quattro valori correnti e i cursori possono continuare a usarli. La stessa procedura si applica al ritorno alla modalità manuale dopo l'arresto inatteso di Python. | `SessioneUtente.cs`, `DecisionController.cs`, `DecisionUnityAdapter.cs`, `ControllerAmbiente.cs`, `MotoreAmbiente.cs`, `AmbienteFittizio.cs` |
| 4 · Sottoscrizioni agli eventi | 2, 3, 4 | `ISottoscrizioniAmbiente` rende tipizzati `Registra` e `Rimuovi`. La sessione iscrive Decisioni, il pannello stanza e il registro una volta ciascuno, poi li rimuove quando viene distrutta. Il gestore effettivo e quello di prova implementano lo stesso contratto. | `Contratti.cs`, `SessioneUtente.cs`, `ControllerAmbiente.cs`, `AmbienteFittizio.cs` |
| 5 · Copia unica dei contratti | Tutti | La fonte ufficiale è `ToBeChillUnity/Assets/Scripts/Contracts/Contratti.cs`, con il proprio `.meta` e l'assembly esistente. `TestsDecisioni.csproj` compila quella copia. La cartella `contracts` della radice conserva la documentazione, il simulatore e i casi JSON. | `Contratti.cs`, `TestsDecisioni.csproj`, `contracts/LEGGIMI.md`, `Decisioni/README.md` |

Per il punto 1, all'apertura di un profilo esistente `audio_secondario` diventa l'esclusione dei sei suoni del catalogo, `animazioni_rapide` quella dei quattro elementi in movimento e `luci_intense` quella di lucciole e stelle cadenti. Gli ID già validi sono conservati. La conversione vale anche per i profili riaperti direttamente dal login.

Per provare i punti 1–4 dalla stessa scena, `InterfacciaSandbox.unity` collega `SessioneUtente` e `DecisionUnityAdapter` allo stesso `ControllerAmbiente` reale. La camera del menu disegna lo sfondo prima della camera della stanza. L'ascoltatore audio attivo è quello della stanza. La scelta della scena iniziale della build (punto 17 del PDF) resta fuori da questo intervento.

## Verifiche eseguite

- **107 controlli del Blocco 2 superati**. Caso ufficiale (19), test funzionali (26), validazione dei pacchetti (55) e prova UDP con il simulatore (7). I tre nuovi controlli funzionali coprono uscita durante il caricamento, evento tardivo e reingresso.
- **31 verifiche mirate superate con .NET e componenti Unity simulati**. Questionario e profili (10), caricamento e scaricamento di Ambienti (10), ciclo di sessione e sottoscrizioni (11).
- Verifica statica del collegamento a `ControllerAmbiente` nella scena, delle quattro stanze abilitate nelle impostazioni di build e dell'unicità di `Contratti.cs`.
- **Play Mode di Unity e webcam fisica da verificare**. Le verifiche .NET hanno usato sostituti delle API Unity e, per il ciclo di consenso, un processo AI fittizio.

## Come ripetere le prove in Unity

1. Aprire `ToBeChillUnity` in Unity Hub e avviare `Assets/Scripts/Interfaccia/InterfacciaSandbox.unity` con **Play**.
2. Nel questionario disattivare uno stimolo presente nella stanza scelta, per esempio gli uccelli in Foresta. Salvare, entrare nella stanza e verificare l'esclusione. Tornare al menu e verificare che la scena additiva scompaia dalla Hierarchy e che l'audio si fermi.
3. Per la prova con webcam, preparare l'ambiente Python del progetto, dare il consenso e attendere **Segnale attivo**. Entrare in una stanza, cambiare un cursore e verificare che, all'interruzione del processo AI della sessione, la stanza mantenga il valore e il cursore continui a funzionare in manuale. L'interruttore manuale della webcam è nel menu. L'attivazione e la revoca a stanza aperta sono state provate chiamando `SessioneUtente.CambiaConsenso` nel test .NET.
