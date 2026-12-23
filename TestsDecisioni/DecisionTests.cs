using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;

namespace ToBeChill.Tests
{
    public static class DecisionTests
    {
        private static int errori;

        // Simulazione dei Blocchi 3 e 4
        private class Mock : INotificheUI, IAmbiente
        {
            public int Proposte;
            public int Ritiri;
            public int Ingressi;
            public int Uscite;
            public int Sospensioni;
            public int Profili;
            public int Regolazioni;

            public long UltimoId;
            public Profilo? UltimoProfilo;
            public Segnale UltimoStato;
            public double UltimoValore;
            public string[] UltimeEsclusioni;

            public void StatoSegnale(
                Segnale stato, string causa)
            {
                UltimoStato = stato;
            }

            public void Proposta(
                long id, Scena scena, string motivo)
            {
                Proposte++;
                UltimoId = id;
            }

            public void RitiraProposta(long id)
            {
                Ritiri++;
            }

            public void Esclusioni(string[] stimoli)
            {
                UltimeEsclusioni = stimoli;
            }

            public void EntraScena(Scena scena)
            {
                Ingressi++;
            }

            public void EsciScena() => Uscite++;

            public void ApplicaProfilo(
                Scena scena,
                Profilo profilo,
                double durataSec,
                PacchettoAI indicatori)
            {
                Profili++;
                UltimoProfilo = profilo;
            }

            public void RegolaParametro(
                Scena scena,
                Parametro parametro,
                double valore)
            {
                Regolazioni++;
                UltimoValore = valore;
            }

            public void SospendiAutomatico()
            {
                Sospensioni++;
            }
        }

        // Ambiente di prova indipendente
        private class Scenario
        {
            public readonly Mock mock;
            public readonly DecisionController controller;

            private long sequenza = 0;
            private long tempo = 0;

            private const long BaseUtc = 1800000000000L;

            public Scenario(bool consenso = true)
            {
                mock = new Mock();

                controller =
                    new DecisionController(mock, mock);

                controller.IniziaSessione(consenso, 0);
            }

            // Generazione di pacchetti sintetici
            public void Invia(
                double v,
                double a,
                int numeroCampioni = 1)
            {
                for (int i = 0; i < numeroCampioni; i++)
                {
                    long timestamp = BaseUtc + tempo;

                    PacchettoAI p = new PacchettoAI
                    {
                        schema_version = "1.1",
                        sequence_id = ++sequenza,

                        capture_timestamp_unix_ms =
                            timestamp,

                        sent_timestamp_unix_ms =
                            timestamp,

                        tracking_valid = true,
                        metrics_valid = true,
                        quality_flag = "ok",

                        valence = v,
                        arousal = a,

                        altered_state_score =
                            2 * Math.Max(0, -v) *
                                Math.Max(0, a),

                        dominant_expression =
                            v < 0 ? "anger" : "neutral",

                        max_model_probability = 0.90
                    };

                    string json =
                        JsonConvert.SerializeObject(p);

                    controller.Ricevi(
                        Encoding.UTF8.GetBytes(json),
                        timestamp,
                        tempo);

                    tempo += 100;
                }
            }

            // Segnale alto persistente per 1 secondo
            public void Alto()
            {
                Invia(-0.7, 0.7, 11);
            }

            // Simulazione della stanza caricata
            public void ScenaPronta(Scena scena)
            {
                controller.StatoAmbiente(
                    scena,
                    new Dictionary<Parametro, double>
                    {
                        { Parametro.luminosita, 1.0 },
                        { Parametro.saturazione, 1.0 },
                        { Parametro.volume_secondario, 1.0 },
                        { Parametro.velocita_animazioni, 1.0 }
                    });
            }
        }

        public static int Run()
        {
            errori = 0;

            Console.WriteLine(
                "=== TEST FUNZIONALI BLOCCO 2 ===");

            TestPreferenze();
            TestIgnora();
            TestDisattivazione();
            TestAdattamento();
            TestSenzaConsenso();
            TestUscitaScena();
            TestPropostaStessaScena();

            Console.WriteLine();
            Console.WriteLine("==============================");

            if (errori == 0)
                Console.WriteLine(
                    "TEST FUNZIONALI SUPERATI");
            else
                Console.WriteLine(
                    $"TEST FALLITI: {errori} errori");

            return errori == 0 ? 0 : 1;
        }

        // TEST 1: preferenze ed esclusioni
        private static void TestPreferenze()
        {
            Console.WriteLine("\n--- PREFERENZE ---");

            Scenario s = new Scenario();

            s.controller.Preferenze(
                new[] { Scena.foresta },
                new[] { "uccelli" });

            s.Alto();

            Verifica(
                s.mock.Proposte == 0,
                "Foresta esclusa: nessuna proposta");

            Verifica(
                s.mock.UltimeEsclusioni.Length == 1 &&
                s.mock.UltimeEsclusioni[0] == "uccelli",
                "Stimoli esclusi comunicati al Blocco 4");

            s.controller.EntraManualmente(Scena.foresta);

            Verifica(
                s.mock.Ingressi == 0,
                "Ingresso nella scena esclusa impedito");

            s.controller.Preferenze(
                new Scena[0],
                new string[0]);

            s.controller.EntraManualmente(Scena.foresta);

            Verifica(
                s.mock.Ingressi == 1,
                "Nuove preferenze sostituiscono le precedenti");

            s.controller.FineSessione();
        }

        // TEST: nessuna proposta della stanza gia' aperta
        private static void TestPropostaStessaScena()
        {
            Console.WriteLine(
                "\n--- PROPOSTA DELLA STANZA GIA' APERTA ---");

            Scenario s = new Scenario();

            // L'utente sta caricando la Foresta
            s.controller.EntraManualmente(Scena.foresta);
            s.Alto();

            Verifica(
                s.mock.Proposte == 0,
                "Nessuna proposta della Foresta durante il suo caricamento");

            // L'utente e' nella Foresta
            s.ScenaPronta(Scena.foresta);
            s.Alto();

            Verifica(
                s.mock.Proposte == 0,
                "Nessuna proposta della Foresta con l'utente gia' nella Foresta");

            // Uscito dalla stanza, la proposta torna possibile
            s.controller.EsciScena();
            s.Alto();

            Verifica(
                s.mock.Proposte == 1,
                "Proposta emessa dopo l'uscita dalla Foresta");

            s.controller.FineSessione();

            // In un'altra stanza la Foresta resta proponibile
            Scenario s2 = new Scenario();

            s2.controller.EntraManualmente(Scena.giardino_zen);
            s2.ScenaPronta(Scena.giardino_zen);
            s2.Alto();

            Verifica(
                s2.mock.Proposte == 1,
                "Foresta proposta mentre l'utente e' nel Giardino zen");

            s2.controller.FineSessione();
        }

        // TEST 2: gestione di Ignora
        private static void TestIgnora()
        {
            Console.WriteLine("\n--- IGNORA ---");

            Scenario s = new Scenario();

            s.Alto();

            long id = s.mock.UltimoId;

            Verifica(
                s.mock.Proposte == 1,
                "Prima proposta generata");

            s.controller.Ignora(id);
            s.controller.Accetta(id);

            Verifica(
                s.mock.Ritiri == 1 &&
                s.mock.Ingressi == 0,
                "Proposta ignorata non piu' utilizzabile");

            s.Alto();

            Verifica(
                s.mock.Proposte == 1,
                "Nessuna nuova proposta nello stesso episodio");

            // Uscita dalla fascia alta
            s.Invia(0, 0);

            // Nuovo episodio alto
            s.Alto();

            Verifica(
                s.mock.Proposte == 2 &&
                s.mock.UltimoId != id,
                "Nuova proposta in un nuovo episodio");

            s.controller.FineSessione();
        }

        // TEST 3: disattivazione suggerimenti
        private static void TestDisattivazione()
        {
            Console.WriteLine(
                "\n--- DISATTIVAZIONE SUGGERIMENTI ---");

            Scenario s = new Scenario();

            s.Alto();

            long id = s.mock.UltimoId;

            s.controller.DisattivaSuggerimenti();

            s.controller.Accetta(id);

            Verifica(
                s.mock.Ritiri == 1 &&
                s.mock.Ingressi == 0,
                "Proposta ritirata e non piu' accettabile");

            s.Invia(0, 0);
            s.Alto();

            Verifica(
                s.mock.Proposte == 1,
                "Suggerimenti disabilitati per la sessione");

            s.controller.FineSessione();
        }

        // TEST 4: adattamenti e priorita' manuale
        private static void TestAdattamento()
        {
            Console.WriteLine(
                "\n--- ADATTAMENTI E COMANDI MANUALI ---");

            Scenario s = new Scenario();

            s.controller.EntraManualmente(
                Scena.foresta);

            s.controller.Adattamento(true);

            s.Alto();

            Verifica(
                s.mock.Profili == 0,
                "Nessun profilo durante il caricamento");

            s.ScenaPronta(Scena.foresta);

            Verifica(
                s.mock.Profili == 1 &&
                s.mock.UltimoProfilo == Profilo.minimo,
                "Profilo minimo dopo il caricamento");

            s.Alto();

            Verifica(
                s.mock.Profili == 1,
                "Profilo automatico non ripetuto");

            int sospensioni = s.mock.Sospensioni;

            s.controller.RegolaManualmente(
                Scena.foresta,
                Parametro.luminosita,
                0.60);

            Verifica(
                s.mock.Regolazioni == 1 &&
                Math.Abs(s.mock.UltimoValore - 0.60)
                    < 0.0001,
                "Luminosita' manuale impostata al 60%");

            Verifica(
                s.mock.Sospensioni > sospensioni,
                "Automatismi sospesi dal comando manuale");

            s.Alto();

            Verifica(
                s.mock.Profili == 1,
                "Nessun adattamento dopo comando manuale");

            s.controller.Adattamento(true);

            Verifica(
                s.mock.Profili == 2,
                "Ripresa dopo riabilitazione esplicita");

            // Fascia moderata: S = 0.40
            s.Invia(-0.5, 0.4, 11);

            Verifica(
                s.mock.Profili == 3 &&
                s.mock.UltimoProfilo == Profilo.moderato,
                "Applicazione del profilo moderato");

            // Fascia bassa: S = 0
            s.Invia(0, 0, 11);

            Verifica(
                s.mock.Profili == 3,
                "Fascia bassa: nessun nuovo profilo");

            s.controller.FineSessione();
        }

        // TEST 5: funzionamento senza webcam
        private static void TestSenzaConsenso()
        {
            Console.WriteLine(
                "\n--- MODALITA' SENZA WEBCAM ---");

            Scenario s = new Scenario(false);

            Verifica(
                s.mock.UltimoStato == Segnale.disabilitato,
                "Segnale disabilitato senza consenso");

            s.controller.EntraManualmente(
                Scena.giardino_zen);

            s.ScenaPronta(Scena.giardino_zen);

            s.controller.RegolaManualmente(
                Scena.giardino_zen,
                Parametro.luminosita,
                0.50);

            Verifica(
                s.mock.Ingressi == 1,
                "Ingresso manuale senza webcam");

            Verifica(
                s.mock.Regolazioni == 1,
                "Regolazioni manuali senza webcam");

            s.Alto();

            Verifica(
                s.mock.Proposte == 0 &&
                s.mock.Profili == 0,
                "Nessuna decisione automatica senza consenso");

            s.controller.FineSessione();
        }

        private static void TestUscitaScena()
        {
            Console.WriteLine("\n--- USCITA DALLA SCENA ---");
            var s = new Scenario(false);
            s.controller.EntraManualmente(Scena.foresta);
            s.controller.EsciScena();
            s.controller.EsciScena();

            Verifica(s.mock.Uscite == 1 && !s.controller.ScenaDaRipristinare.HasValue,
                "Uscita durante il caricamento: un solo comando ad Ambienti");

            s.ScenaPronta(Scena.foresta);
            s.controller.RegolaManualmente(Scena.foresta, Parametro.luminosita, 0.40);
            Verifica(s.mock.Regolazioni == 0,
                "Uno stato tardivo non riapre la scena chiusa");

            s.controller.EntraManualmente(Scena.foresta);
            s.ScenaPronta(Scena.foresta);
            s.controller.RegolaManualmente(Scena.foresta, Parametro.luminosita, 0.40);
            Verifica(s.mock.Regolazioni == 1,
                "Dopo un nuovo ingresso le regolazioni tornano disponibili");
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
