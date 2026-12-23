using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;

namespace ToBeChill.Tests
{
    public static class PacketValidatorTests
    {
        private static int errori;

        private const long BaseUtc = 1800000000000L;

        private static JObject modello;

        // ==========================================
        // AVVIO DEI TEST
        // ==========================================

        public static int Run()
        {
            errori = 0;

            Console.WriteLine(
                "=== TEST VALIDAZIONE PACCHETTI ===");

            // Caricamento del pacchetto ufficiale
            string percorso = Path.Combine(
                AppContext.BaseDirectory,
                "casi.json");

            JObject documento = JObject.Parse(
                File.ReadAllText(percorso));

            modello = (JObject)
                documento["blocco1"]["atteso"];

            TestStruttura();
            TestIndicatori();
            TestSequenza();
            TestTimestamp();
            TestSegnaleInvalido();
            TestWatchdog();
            TestSintassiStretta();
            TestCoda();
            TestRiavvio();
            TestPersistenzaAcquisizione();

            Console.WriteLine();
            Console.WriteLine("==============================");

            if (errori == 0)
                Console.WriteLine(
                    "TEST VALIDAZIONE SUPERATI");
            else
                Console.WriteLine(
                    $"TEST FALLITI: {errori} errori");

            return errori == 0 ? 0 : 1;
        }

        // ==========================================
        // GENERAZIONE DEI PACCHETTI
        // ==========================================

        private static JObject Pacchetto(
            long sequenza = 1,
            long tempo = BaseUtc)
        {
            JObject p = (JObject)modello.DeepClone();

            p["sequence_id"] = sequenza;
            p["capture_timestamp_unix_ms"] = tempo;
            p["sent_timestamp_unix_ms"] = tempo;

            return p;
        }

        private static byte[] Converti(JObject p)
        {
            return Encoding.UTF8.GetBytes(
                p.ToString(Formatting.None));
        }

        private static bool Valida(
            JObject p,
            long ricezione = BaseUtc)
        {
            PacketValidator validator =
                new PacketValidator();

            return validator.TryValidate(
                Converti(p),
                ricezione,
                out _,
                out _);
        }

        // ==========================================
        // TEST 1 - STRUTTURA DEL JSON
        // ==========================================

        private static void TestStruttura()
        {
            Console.WriteLine("\n--- STRUTTURA JSON ---");

            Verifica(
                Valida(Pacchetto()),
                "Pacchetto corretto accettato");

            JObject p = Pacchetto();

            p["schema_version"] = "1.1";
            Verifica(!Valida(p), "Schema 1.1 scartato");

            p = Pacchetto();
            p["altered_state_score"] = 0.98;
            Verifica(!Valida(p), "Formula precedente scartata con schema 1.2");

            p = Pacchetto();
            p["schema_version"] = "2.0";

            Verifica(
                !Valida(p),
                "Versione errata scartata");

            p = Pacchetto();
            p.Remove("valence");

            Verifica(
                !Valida(p),
                "Campo obbligatorio mancante scartato");

            p = Pacchetto();
            p["valence"] = "-0.7";

            Verifica(
                !Valida(p),
                "Numero trasmesso come stringa scartato");

            p = Pacchetto();
            p["tracking_valid"] = "true";

            Verifica(
                !Valida(p),
                "Booleano trasmesso come stringa scartato");

            PacketValidator validator =
                new PacketValidator();

            bool risultato = validator.TryValidate(
                Encoding.UTF8.GetBytes("{"),
                BaseUtc,
                out _,
                out _);

            Verifica(
                !risultato,
                "JSON malformato scartato");
        }

        // ==========================================
        // TEST 2 - INDICATORI AI
        // ==========================================

        private static void TestIndicatori()
        {
            Console.WriteLine("\n--- INDICATORI AI ---");

            JObject p = Pacchetto();
            p["valence"] = -1.5;

            Verifica(
                !Valida(p),
                "Valence fuori intervallo scartata");

            p = Pacchetto();
            p["arousal"] = 1.5;

            Verifica(
                !Valida(p),
                "Arousal fuori intervallo scartato");

            p = Pacchetto();
            p["altered_state_score"] = 1.5;

            Verifica(
                !Valida(p),
                "Altered State Score fuori intervallo");

            p = Pacchetto();
            p["max_model_probability"] = 1.2;

            Verifica(
                !Valida(p),
                "Probabilita' fuori intervallo");

            p = Pacchetto();
            p["altered_state_score"] = 0.30;

            Verifica(
                !Valida(p),
                "Formula di S non rispettata");

            p = Pacchetto();
            p["dominant_expression"] = "sconosciuta";

            Verifica(
                !Valida(p),
                "Classe emotiva non riconosciuta");

            p = Pacchetto();
            p["metrics_valid"] = false;

            Verifica(
                !Valida(p),
                "Flag e indicatori incoerenti");

            p = Pacchetto();

            p["valence"] = 0.0;
            p["arousal"] = 0.0;
            p["altered_state_score"] = 0.0;
            p["dominant_expression"] = "neutral";

            Verifica(
                Valida(p),
                "Volto neutro correttamente accettato");
        }

        // ==========================================
        // TEST 3 - NUMERO DI SEQUENZA
        // ==========================================

        private static void TestSequenza()
        {
            Console.WriteLine("\n--- SEQUENZA ---");

            PacketValidator validator =
                new PacketValidator();

            bool primo = validator.TryValidate(
                Converti(Pacchetto(1)),
                BaseUtc,
                out _,
                out _);

            Verifica(
                primo,
                "Primo pacchetto accettato");

            bool duplicato = validator.TryValidate(
                Converti(Pacchetto(1)),
                BaseUtc,
                out _,
                out _);

            Verifica(
                !duplicato,
                "Pacchetto duplicato scartato");

            bool successivo = validator.TryValidate(
                Converti(Pacchetto(3)),
                BaseUtc,
                out _,
                out _);

            Verifica(
                successivo,
                "Sequenza crescente accettata");

            bool precedente = validator.TryValidate(
                Converti(Pacchetto(2)),
                BaseUtc,
                out _,
                out _);

            Verifica(
                !precedente,
                "Pacchetto fuori ordine scartato");

            validator.Reset();

            bool nuovaSessione = validator.TryValidate(
                Converti(Pacchetto(1)),
                BaseUtc,
                out _,
                out _);

            Verifica(
                nuovaSessione,
                "Sequenza azzerata nella nuova sessione");
        }

        // ==========================================
        // TEST 4 - FRESCHEZZA DEI DATI
        // ==========================================

        private static void TestTimestamp()
        {
            Console.WriteLine("\n--- TIMESTAMP ---");

            Verifica(
                Valida(Pacchetto(), BaseUtc + 500),
                "Pacchetto di 500 ms accettato");

            Verifica(
                !Valida(Pacchetto(), BaseUtc + 501),
                "Pacchetto di 501 ms scartato");

            JObject p = Pacchetto(1, BaseUtc + 100);

            Verifica(
                !Valida(p, BaseUtc),
                "Timestamp futuro scartato");

            p = Pacchetto();

            p["capture_timestamp_unix_ms"] =
                BaseUtc + 100;

            Verifica(
                !Valida(p, BaseUtc + 100),
                "Acquisizione successiva all'invio scartata");
        }

        // ==========================================
        // TEST 5 - SEGNALE INVALIDO
        // ==========================================

        private static void TestSegnaleInvalido()
        {
            Console.WriteLine(
                "\n--- SEGNALE INVALIDO ---");

            JObject p = Pacchetto();

            p["tracking_valid"] = false;
            p["metrics_valid"] = false;
            p["quality_flag"] = "face_missing";

            p["valence"] = JValue.CreateNull();
            p["arousal"] = JValue.CreateNull();
            p["altered_state_score"] = JValue.CreateNull();
            p["dominant_expression"] = JValue.CreateNull();
            p["max_model_probability"] = JValue.CreateNull();

            Verifica(
                Valida(p),
                "Volto assente: pacchetto accettato");

            JObject assente = (JObject)p.DeepClone();

            p["valence"] = -0.7;

            Verifica(
                !Valida(p),
                "Volto assente con indicatori non null");

            p = (JObject)assente.DeepClone();

            p["quality_flag"] = "frame_unavailable";

            p["capture_timestamp_unix_ms"] =
                JValue.CreateNull();

            Verifica(
                Valida(p),
                "Frame non disponibile accettato");

            Verifica(
                !Valida(p, BaseUtc + 501),
                "Segnalazione senza frame scaduta");

            p.Remove("capture_timestamp_unix_ms");

            Verifica(
                !Valida(p),
                "Campo null obbligatorio mancante");
        }

        // ==========================================
        // TEST 6 - WATCHDOG E FRAME RIPETUTI
        // ==========================================

        private static void TestWatchdog()
        {
            Console.WriteLine("\n--- WATCHDOG ---");

            MockUI ui = new MockUI();

            MockAmbiente ambiente = new MockAmbiente();

            DecisionController controller =
                new DecisionController(ui, ambiente);

            controller.IniziaSessione(true, 0);

            // Undici campioni distinti:
            // da 0 a 1000 ms
            for (int i = 0; i <= 10; i++)
            {
                long tempo = i * 100;

                controller.Ricevi(
                    Converti(
                        Pacchetto(i + 1, BaseUtc + tempo)),
                    BaseUtc + tempo,
                    tempo);
            }

            Verifica(
                ui.UltimoStato == Segnale.valido,
                "Segnale iniziale stabile");

            // Pacchetto malformato a 1400 ms
            JObject errato =
                Pacchetto(12, BaseUtc + 1400);

            errato.Remove("arousal");

            bool accettato = controller.Ricevi(
                Converti(errato),
                BaseUtc + 1400,
                1400);

            Verifica(
                !accettato,
                "Pacchetto incompleto rifiutato");

            // Nuovo datagramma, ma stesso frame
            // acquisito a 1000 ms
            JObject ripetuto =
                Pacchetto(13, BaseUtc + 1000);

            ripetuto["sent_timestamp_unix_ms"] =
                BaseUtc + 1450;

            controller.Ricevi(
                Converti(ripetuto),
                BaseUtc + 1450,
                1450);

            controller.Aggiorna(1500);

            Verifica(
                ui.UltimoStato == Segnale.valido,
                "Segnale ancora valido a 1500 ms");

            int sospensioni =
                ambiente.NumeroSospensioni;

            controller.Aggiorna(1501);

            Verifica(
                ui.UltimoStato == Segnale.perso,
                "Frame ripetuto non rinnova il timer");

            Verifica(
                ambiente.NumeroSospensioni > sospensioni,
                "Automatismi sospesi dopo la scadenza");

            controller.FineSessione();
        }

        // ==========================================
        // CONTROLLO DEI RISULTATI
        // ==========================================

        private static bool ValidaTesto(string json)
        {
            return new PacketValidator().TryValidate(
                Encoding.UTF8.GetBytes(json), BaseUtc,
                out _, out _);
        }

        private static void TestSintassiStretta()
        {
            Console.WriteLine("\n--- SINTASSI JSON STRETTA ---");

            string json = Pacchetto().ToString(Formatting.None);

            Verifica(ValidaTesto(" \t" + json + "\r\n"),
                "JSON con spazi standard accettato");

            Verifica(!ValidaTesto(json.Insert(1, "/* commento */")),
                "Commenti JSON rifiutati");

            Verifica(!ValidaTesto(json.Insert(json.Length - 1, ",")),
                "Virgola finale rifiutata");

            Verifica(!ValidaTesto(json.Replace("\"schema_version\"", "'schema_version'")),
                "Apici singoli rifiutati");

            Verifica(!ValidaTesto(json.Replace("\"sequence_id\":1", "\"sequence_id\":01")),
                "Zero iniziale non ammesso");

            Verifica(!ValidaTesto(json.Replace("\"sequence_id\":1", "\"sequence_id\":0x1")),
                "Numero esadecimale rifiutato");

            Verifica(!ValidaTesto(json.Replace("\"sequence_id\":1", "\"sequence_id\":+1")),
                "Segno positivo iniziale rifiutato");

            Verifica(!ValidaTesto(json.Replace("\"1.2\"", "\"1\\x2e2\"")),
                "Escape non standard rifiutato");

            Verifica(!ValidaTesto(json.Insert(1, "\"sequence_id\":1,")),
                "Campo duplicato rifiutato");

            Verifica(!ValidaTesto(json + "{}"),
                "Secondo oggetto JSON rifiutato");
        }

        private static CampioneRicevuto Campione(long id, long tempo, bool alto)
        {
            JObject p = Pacchetto(id, BaseUtc + tempo);
            p["valence"] = alto ? -0.7 : 0.0;
            p["arousal"] = alto ? 0.7 : 0.0;
            p["altered_state_score"] = alto ? 0.49 : 0.0;
            p["dominant_expression"] = alto ? "anger" : "neutral";

            return new CampioneRicevuto(
                p.ToObject<PacchettoAI>(), BaseUtc + tempo, tempo);
        }

        private static void TestCoda()
        {
            Console.WriteLine("\n--- CAMBI DI FASCIA IN CODA ---");

            var ui = new MockUI();
            var ambiente = new MockAmbiente();
            var controller = new DecisionController(ui, ambiente);

            using (var receiver = new UdpReceiver())
            {
                controller.IniziaSessione(true, 0);

                // Porta il segnale alla soglia di un secondo.
                for (int i = 0; i <= 10; i++)
                {
                    var c = Campione(i + 1, i * 100, true);
                    receiver.RegistraCampione(c);
                    receiver.TryTakeLatest(out var v, out _, out _);
                    controller.ElaboraPacchetto(v.Pacchetto, i * 100, 0);
                }

                Verifica(ui.NumeroProposte == 1,
                    "Prima proposta dopo 1000 ms");

                long id = ui.UltimoId;

                // Unity non aggiorna tra i due datagrammi:
                // la fascia bassa viene sovrascritta dall'alta.
                receiver.RegistraCampione(Campione(12, 1100, false));
                receiver.RegistraCampione(Campione(13, 1200, true));

                receiver.TryTakeLatest(out var valido, out var invalido,
                    out bool cambiata);

                Verifica(cambiata && invalido == null &&
                    valido != null && valido.Pacchetto.sequence_id == 13,
                    "La coda conserva l'ultimo frame e il cambio intermedio");

                if (cambiata)
                    controller.InterrompiPersistenzaFascia();

                controller.ElaboraPacchetto(valido.Pacchetto, 1200, 0);
                controller.Accetta(id);

                Verifica(ui.NumeroProposte == 1 && ambiente.NumeroIngressi == 0,
                    "Proposta precedente ritirata; nessuna decisione prematura");

                for (int i = 13; i <= 22; i++)
                {
                    receiver.RegistraCampione(Campione(i + 1, i * 100, true));
                    receiver.TryTakeLatest(out var v, out _, out bool cambio);
                    if (cambio)
                        controller.InterrompiPersistenzaFascia();
                    controller.ElaboraPacchetto(v.Pacchetto, i * 100, 0);

                    if (i == 21)
                        Verifica(ui.NumeroProposte == 1,
                            "Nessuna nuova proposta prima di 1000 ms");
                }

                Verifica(ui.NumeroProposte == 2 && ui.UltimoId != id,
                    "Nuovo episodio dopo una nuova persistenza");

                // Verifica che il latch di invalidita' sopravviva
                // all'arrivo di un nuovo pacchetto valido.
                var assente = Campione(24, 2300, true);
                assente.Pacchetto.tracking_valid = false;
                assente.Pacchetto.metrics_valid = false;
                assente.Pacchetto.quality_flag = "face_missing";
                assente.Pacchetto.valence = null;
                assente.Pacchetto.arousal = null;
                assente.Pacchetto.altered_state_score = null;
                assente.Pacchetto.dominant_expression = null;
                assente.Pacchetto.max_model_probability = null;

                receiver.RegistraCampione(assente);
                receiver.RegistraCampione(Campione(25, 2400, true));

                receiver.TryTakeLatest(out valido, out invalido, out cambiata);

                Verifica(invalido != null && valido != null,
                    "Invalidita' conservata insieme all'ultimo campione valido");

                controller.ElaboraPacchetto(invalido.Pacchetto, 2400, 100);
                controller.ElaboraPacchetto(valido.Pacchetto, 2400, 0);

                Verifica(ui.UltimoStato == Segnale.recupero &&
                    ui.NumeroProposte == 2,
                    "Dopo invalidita' occorre una nuova stabilizzazione");

                receiver.RegistraCampione(Campione(26, 2500, false));
                receiver.Stop();

                Verifica(!receiver.TryTakeLatest(out _, out _, out cambiata)
                    && !cambiata,
                    "Stop svuota coda e segnalazione cambi di fascia");

                controller.FineSessione();
            }
        }

        private static void TestRiavvio()
        {
            Console.WriteLine("\n--- NUOVA SESSIONE ---");

            var ui = new MockUI();
            var ambiente = new MockAmbiente();
            var controller = new DecisionController(ui, ambiente);

            controller.IniziaSessione(true, 0);
            controller.Preferenze(new[] { Scena.foresta }, new string[0]);
            controller.DisattivaSuggerimenti();

            for (int i = 0; i <= 10; i++)
                controller.Ricevi(Converti(Pacchetto(i + 1, BaseUtc + i * 100)),
                    BaseUtc + i * 100, i * 100);

            Verifica(ui.NumeroProposte == 0,
                "Sessione precedente senza suggerimenti");

            controller.FineSessione();
            controller.IniziaSessione(true, 2000);

            for (int i = 0; i <= 10; i++)
                controller.Ricevi(Converti(Pacchetto(i + 1, BaseUtc + 2000 + i * 100)),
                    BaseUtc + 2000 + i * 100, 2000 + i * 100);

            Verifica(ui.NumeroProposte == 1 && ui.UltimoId == 1,
                "Nuova sessione ripristina sequenza, proposte e preferenze");

            controller.FineSessione();
        }

        private static void TestPersistenzaAcquisizione()
        {
            Console.WriteLine("\n--- PERSISTENZA SU FRAME ACQUISITI ---");
            var ui = new MockUI();
            var controller = new DecisionController(ui, new MockAmbiente());
            controller.IniziaSessione(true, 0);

            for (int i = 0; i <= 10; i++)
            {
                var c = Campione(i + 1, i * 80, true);
                controller.ElaboraPacchetto(c.Pacchetto, i * 100, i * 20);
            }

            Verifica(ui.NumeroProposte == 0,
                "1000 ms di elaborazione non bastano con soli 800 ms di acquisizioni");

            controller.ElaboraPacchetto(Campione(12, 900, true).Pacchetto,
                1100, 200);
            controller.ElaboraPacchetto(Campione(13, 1000, true).Pacchetto,
                1200, 200);

            Verifica(ui.NumeroProposte == 1,
                "Proposta dopo 1000 ms di acquisizioni effettive");

            controller.FineSessione();
        }

        private static void Verifica(
            bool condizione,
            string descrizione)
        {
            if (!condizione)
                errori++;

            Console.ForegroundColor =
                condizione
                ? ConsoleColor.Green
                : ConsoleColor.Red;

            Console.WriteLine(
                (condizione ? "[PASS] " : "[FAIL] ") +
                descrizione);

            Console.ResetColor();
        }
    }
}
