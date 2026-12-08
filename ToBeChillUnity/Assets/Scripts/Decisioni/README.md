# ToBeChill — Blocco 2: Ricezione e decisioni

## Obiettivo

Il Blocco 2 riceve via UDP gli indicatori elaborati dal modulo AI (Blocco 1), verifica la conformità dei pacchetti, monitora la validità del segnale e gestisce suggerimenti e adattamenti degli ambienti nel rispetto delle preferenze dell'utente. Comunica con l'interfaccia utente (Blocco 3) e con gli ambienti (Blocco 4) tramite i contratti C# condivisi.

## Struttura

| File (in `ToBeChillUnity/Assets/Scripts/Decisioni/`) | Responsabilità |
|---|---|
| `UdpReceiver.cs` | Ricezione UDP in background; conserva l’ultimo campione, le invalidità e i cambi intermedi di fascia. |
| `PacketValidator.cs` | Validazione del JSON, dei campi, della sequenza e dei timestamp. |
| `JsonSintassi.cs` | Verifica della sintassi JSON stretta prima della deserializzazione. |
| `SignalMonitor.cs` | Stati del segnale, persistenza e watchdog. |
| `DecisionEngine.cs` | Classificazione degli indicatori e scelta del profilo/proposta. |
| `DecisionController.cs` | Preferenze, proposte, comandi manuali e coordinamento con UI e ambienti. |
| `DecisionRuntime.cs` | Avvio, aggiornamento e chiusura della sessione di ricezione. |
| `Unity/DecisionUnityAdapter.cs` | Adattatore MonoBehaviour per l'integrazione con Unity. |

## Protocollo e regole condivise

- UDP IPv4 su `127.0.0.1:5055`, un oggetto JSON UTF-8 per datagramma, schema `1.1`, frequenza nominale 10 Hz.
- Freschezza massima 500 ms; pacchetti scartati e acquisizioni ripetute non rinnovano la freschezza.
- Stabilizzazione del segnale e persistenza della fascia: 1000 ms, senza doppia attesa.
- Fascia alta: S >= 0.55, V < 0 e A > 0; proposta della foresta se ammessa e profilo `minimo` se l'adattamento è abilitato e la scena pronta.
- Fascia moderata: 0.25 <= S < 0.55; profilo `moderato` alle medesime condizioni. Fascia bassa: nessun nuovo profilo.
- Una proposta per episodio alto; perdita del segnale: ritiro delle proposte e sospensione degli automatismi.
- Nessun cambio automatico di stanza senza accettazione. I comandi manuali hanno priorità; la ripresa degli adattamenti richiede riabilitazione esplicita.
- Durata di transizione scelta nell'implementazione: 6 secondi (intervallo contrattuale 5–10 secondi).

Riferimenti al protocollo in `contracts/LEGGIMI.md` e `contracts/casi.json`. Le firme C# sono in [Contratti.cs](../Contracts/Contratti.cs).

## Test indipendenti da Unity

Prerequisiti: .NET SDK 10 e Python 3 (per il simulatore). Eseguire i comandi dalla radice della repository. Il progetto di test usa Newtonsoft.Json 13.0.3.

```powershell
dotnet run --project TestsDecisioni/TestsDecisioni.csproj
dotnet run --project TestsDecisioni/TestsDecisioni.csproj -- funzionali
dotnet run --project TestsDecisioni/TestsDecisioni.csproj -- pacchetti
```

Per il test UDP, avviare nel primo terminale:

```powershell
dotnet run --project TestsDecisioni/TestsDecisioni.csproj -- udp
```

Quando il listener è pronto, avviare nel secondo terminale:

```powershell
python contracts/simula.py invia
```

Per il test della latenza ripetere la procedura usando `-- latenza` al posto di `-- udp`. Non eseguire simultaneamente due listener sulla porta 5055.

## Risultati confermati (3 dicembre 2026)

| Prova | Esito |
|---|---|
| Caso ufficiale del Blocco 2 (`casi.json`) | Superato (19 controlli) |
| Comunicazione UDP con il simulatore Python | Superato |
| Latenza con il simulatore Python | Superato |
| Test funzionali aggiuntivi | Superato (23 controlli) |
| Test di validazione e regressione | Superato (55 controlli) |
| Compilazione e integrazione in Unity | Da verificare |

I cinque test sono stati ripetuti dopo le correzioni finali e risultano superati secondo il riscontro dell’esecutore. I 97 controlli individuali comprendono 22 nuovi controlli su sintassi JSON, coda, riavvio e persistenza basata sulle acquisizioni. Il limite di attesa del test UDP è stato esteso a 180 secondi per consentire l’avvio manuale del simulatore.

### Misurazione della latenza — prima campagna con simulatore

| Indicatore | Risultato |
|---|---:|
| Pacchetti attesi/ricevuti/misurabili | 53/53/53 |
| Mancanti / duplicati / non misurabili | 0/0/0 |
| Minima | 0 ms |
| Media | 0,13 ms |
| Massima | 2 ms |
| 95° percentile | 1 ms |
| Entro 500 ms | 53/53 (100%) |

Il requisito del 95% è soddisfatto in questa prova locale. Il test è stato ripetuto dopo le correzioni con esito positivo; le statistiche dettagliate della seconda esecuzione non sono riportate. La risoluzione dei timestamp è di 1 ms; 0 ms non implica ritardo fisicamente nullo. La prova non include acquisizione webcam, inferenza AI reale o aggiornamento grafico Unity.

## Integrazione in Unity (da collaudare)

1. Usare i contratti C# già presenti in `Assets/Scripts/Contracts/`. Anche i test .NET compilano quella copia.
2. Verificare che il Package Manager risolva `com.unity.nuget.newtonsoft-json`; la versione proposta, se assente, è 3.2.1. Lasciare a Unity l'aggiornamento di `packages-lock.json`.
3. Aggiungere `DecisionUnityAdapter` a un GameObject che rimanga attivo durante la sessione e i cambi di stanza.
4. Collegare le implementazioni di `INotificheUI` (Blocco 3) e `IAmbiente` (Blocco 4) tramite Inspector o `Configura(ui, ambiente)`.
5. Il Blocco 3 apre la sessione mediante `IniziaSessione(consenso, 5055)` e, solo in presenza di consenso, avvia il processo Python dopo l'apertura del listener. A chiusura, arresta il produttore e chiama `FineSessione()`.
6. Il Blocco 3 usa `IAzioniSessione` per preferenze e azioni dell'utente; il Blocco 4 restituisce `StatoAmbiente` e `ModificaApplicata` tramite `IEventiAmbiente`. Il Blocco 3 riceve inoltre gli eventi necessari al registro delle modifiche. Tutti gli scambi interni Unity devono avvenire sul thread principale.

## Verifiche ancora aperte

- Verificare che il branch consegnato contenga le correzioni finali e i test aggiornati.
- Compilare e collaudare l'adattatore in Unity con i Blocchi 3 e 4.
- Ripetere la misurazione di latenza con il produttore AI reale.

Nota: il contratto richiede sia S in [0,1] sia S = 2 max(0,-V) max(0,A); per alcuni valori ammessi di V e A la formula supera 1. L'eventuale limitazione o altra convenzione deve essere concordata con il Blocco 1, non introdotta unilateralmente.
