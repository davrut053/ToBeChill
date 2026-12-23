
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

            // Informazioni sulle proposte
            public Scena? UltimaScenaProposta;
            public Scena? UltimaScenaIngresso;
            public string UltimoMotivo;
            public long UltimoIdRitirato;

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
                UltimaScenaProposta = scena;
                UltimoMotivo = motivo;
            }

            public void RitiraProposta(long id)
            {
                Ritiri++;
                UltimoIdRitirato = id;
            }

            public void Esclusioni(string[] stimoli)
            {
                UltimeEsclusioni = stimoli;
            }

            public void EntraScena(Scena scena)
            {
                Ingressi++;
                UltimaScenaIngresso = scena;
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
                int numeroCampioni = 1,
                string espressione = null,
                bool attesoAccettato = true)
            {
                for (int i = 0; i < numeroCampioni; i++)
                {
                    long timestamp = BaseUtc + tempo;

                    PacchettoAI p = new PacchettoAI
                    {
                        schema_version = "1.2",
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
                            Math.Max(0, -v) *
                                Math.Max(0, a),

                        dominant_expression =
                            espressione ??
                            (v < 0
                                ? (a < 0 ? "sadness" : "anger")
                                : "neutral"),

                        max_model_probability = 0.90
                    };

                    string json =
                        JsonConvert.SerializeObject(p);

                    bool ricevuto = controller.Ricevi(
                        Encoding.UTF8.GetBytes(json),
                        timestamp,
                        tempo);

                    if (ricevuto != attesoAccettato)
                    {
                        Verifica(
                            false,
                            "Esito inatteso ricezione pacchetto");
                    }

                    tempo += 100;
                }
            }

            // Iperattivazione negativa persistente
            public void Alto()
            {
                Invia(-0.7, 0.7, 11, "anger");
            }

            // Ipoattivazione negativa persistente
            // S = 0; Sipo = 0.35
            public void IpoAlto()
            {
                Invia(-0.7, -0.5, 11, "sadness");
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

            // Test originali
            TestPreferenze();
            TestIgnora();
            TestDisattivazione();
            TestAdattamento();
            TestSenzaConsenso();
            TestUscitaScena();
            TestPropostaStessaScena();

            // Nuovi test
            TestTristezzaPersistente();
            TestEsclusionePrato();
            TestCambioFascia();
            TestIpoattivazioneSenzaProfilo();
            TestClassificazioneEmozioni();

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

        // ==========================================
        // TEST 1: PREFERENZE ED ESCLUSIONI
        // ==========================================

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
        // ==========================================
        // TEST 2: GESTIONE DI IGNORA
        // ==========================================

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

        // ==========================================
        // TEST 3: DISATTIVAZIONE SUGGERIMENTI
        // ==========================================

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

            // Verifica anche per l'ipoattivazione
            s.IpoAlto();

            Verifica(
                s.mock.Proposte == 1,
                "Nessun suggerimento di ipoattivazione "
                + "dopo la disattivazione");

            s.controller.FineSessione();
        }

        // ==========================================
        // TEST 4: ADATTAMENTI E PRIORITA' MANUALE
        // ==========================================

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

            // Fascia moderata: S = 0.20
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

        // ==========================================
        // TEST 5: FUNZIONAMENTO SENZA WEBCAM
        // ==========================================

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

            // I pacchetti devono essere rifiutati
            s.Invia(-0.7, 0.7, 11, "anger", false);
            s.Invia(-0.7, -0.5, 11, "sadness", false);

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

        // ==========================================
        // TEST 6: TRISTEZZA PERSISTENTE
        // ==========================================

        private static void TestTristezzaPersistente()
        {
            Console.WriteLine(
                "\n--- TRISTEZZA PERSISTENTE ---");

            Scenario s = new Scenario();

            // Dieci campioni da 0 a 900 ms
            s.Invia(-0.7, -0.5, 10, "sadness");

            Verifica(
                s.mock.Proposte == 0,
                "Nessuna proposta prima di 1000 ms");

            // Undicesimo campione a 1000 ms
            s.Invia(-0.7, -0.5, 1, "sadness");

            Verifica(
                s.mock.Proposte == 1,
                "Proposta generata dopo 1000 ms");

            Verifica(
                s.mock.UltimaScenaProposta ==
                    Scena.prato_alba,
                "Tristezza persistente: prato all'alba");

            Verifica(
                s.mock.UltimoMotivo ==
                    "ipoalta_persistente",
                "Motivazione corretta della proposta");

            Verifica(
                s.mock.Ingressi == 0,
                "Nessun ingresso senza accettazione");

            long id = s.mock.UltimoId;

            // La tristezza continua
            s.IpoAlto();

            Verifica(
                s.mock.Proposte == 1,
                "Nessuna proposta duplicata");

            // Accettazione della proposta
            s.controller.Accetta(id);

            Verifica(
                s.mock.Ingressi == 1 &&
                s.mock.UltimaScenaIngresso ==
                    Scena.prato_alba,
                "Ingresso corretto nel prato all'alba");

            Verifica(
                s.mock.Ritiri == 1 &&
                s.mock.UltimoIdRitirato == id,
                "Proposta ritirata dopo l'accettazione");

            // Lo stesso ID non e' riutilizzabile
            s.controller.Accetta(id);

            Verifica(
                s.mock.Ingressi == 1,
                "Proposta gia' accettata non riutilizzabile");

            s.controller.FineSessione();

            // Verifica del comando Ignora
            Scenario ignorato = new Scenario();

            ignorato.IpoAlto();

            long idIgnorato = ignorato.mock.UltimoId;

            ignorato.controller.Ignora(idIgnorato);
            ignorato.controller.Accetta(idIgnorato);

            ignorato.IpoAlto();

            Verifica(
                ignorato.mock.Proposte == 1 &&
                ignorato.mock.Ritiri == 1 &&
                ignorato.mock.Ingressi == 0,
                "Proposta del prato ignorata e non ripetuta");

            ignorato.controller.FineSessione();
        }

        // ==========================================
        // TEST 7: ESCLUSIONE PRATO ALL'ALBA
        // ==========================================

        private static void TestEsclusionePrato()
        {
            Console.WriteLine(
                "\n--- ESCLUSIONE PRATO ALL'ALBA ---");

            Scenario s = new Scenario();

            s.controller.Preferenze(
                new[] { Scena.prato_alba },
                new string[0]);

            s.IpoAlto();

            Verifica(
                s.mock.Proposte == 0,
                "Prato escluso: nessuna proposta");

            s.controller.EntraManualmente(
                Scena.prato_alba);

            Verifica(
                s.mock.Ingressi == 0,
                "Ingresso nella scena esclusa impedito");

            // L'esclusione del prato non impedisce
            // di suggerire la foresta
            s.Alto();

            Verifica(
                s.mock.Proposte == 1 &&
                s.mock.UltimaScenaProposta ==
                    Scena.foresta,
                "Foresta ancora suggeribile");

            long idForesta = s.mock.UltimoId;

            s.controller.Accetta(idForesta);

            Verifica(
                s.mock.Ingressi == 1 &&
                s.mock.UltimaScenaIngresso ==
                    Scena.foresta,
                "Accettazione della foresta funzionante");

            s.controller.FineSessione();

            // Modifica delle preferenze
            // durante una proposta attiva
            Scenario s2 = new Scenario();

            s2.IpoAlto();

            long id = s2.mock.UltimoId;

            s2.controller.Preferenze(
                new[] { Scena.foresta },
                new string[0]);

            Verifica(
                s2.mock.Ritiri == 0,
                "Esclusione foresta: proposta prato mantenuta");

            s2.controller.Preferenze(
                new[] { Scena.prato_alba },
                new string[0]);

            Verifica(
                s2.mock.Ritiri == 1 &&
                s2.mock.UltimoIdRitirato == id,
                "Proposta del prato ritirata dopo esclusione");

            s2.controller.Accetta(id);

            Verifica(
                s2.mock.Ingressi == 0,
                "Proposta esclusa non piu' accettabile");

            s2.controller.FineSessione();
        }

        // ==========================================
        // TEST 8: CAMBIO FASCIA EMOTIVA
        // ==========================================

        private static void TestCambioFascia()
        {
            Console.WriteLine(
                "\n--- CAMBIO FASCIA EMOTIVA ---");

            Scenario s = new Scenario();

            // Iperattivazione negativa
            s.Alto();

            Verifica(
                s.mock.Proposte == 1 &&
                s.mock.UltimaScenaProposta ==
                    Scena.foresta,
                "Prima proposta: foresta");

            long idForesta = s.mock.UltimoId;

            // Passaggio immediato alla tristezza
            s.Invia(-0.7, -0.5, 1, "sadness");

            Verifica(
                s.mock.Ritiri == 1 &&
                s.mock.UltimoIdRitirato == idForesta,
                "Proposta foresta ritirata al cambio fascia");

            s.controller.Accetta(idForesta);

            Verifica(
                s.mock.Ingressi == 0,
                "Vecchia proposta non piu' accettabile");

            // Altri nove campioni: 900 ms
            s.Invia(-0.7, -0.5, 9, "sadness");

            Verifica(
                s.mock.Proposte == 1,
                "Nuova fascia non ancora persistente");

            // Raggiungimento di 1000 ms
            s.Invia(-0.7, -0.5, 1, "sadness");

            Verifica(
                s.mock.Proposte == 2 &&
                s.mock.UltimaScenaProposta ==
                    Scena.prato_alba &&
                s.mock.UltimoId != idForesta,
                "Nuova proposta: prato all'alba");

            long idPrato = s.mock.UltimoId;

            // Passaggio inverso: tristezza -> rabbia
            s.Invia(-0.7, 0.7, 1, "anger");

            Verifica(
                s.mock.Ritiri == 2 &&
                s.mock.UltimoIdRitirato == idPrato,
                "Proposta prato ritirata al cambio fascia");

            s.controller.Accetta(idPrato);

            Verifica(
                s.mock.Ingressi == 0,
                "Vecchia proposta del prato non accettabile");

            s.Invia(-0.7, 0.7, 9, "anger");

            Verifica(
                s.mock.Proposte == 2,
                "Attesa della nuova persistenza");

            s.Invia(-0.7, 0.7, 1, "anger");

            Verifica(
                s.mock.Proposte == 3 &&
                s.mock.UltimaScenaProposta ==
                    Scena.foresta &&
                s.mock.UltimoMotivo ==
                    "alta_persistente",
                "Nuova proposta foresta dopo persistenza");

            // Ritorno alla neutralita'
            s.Invia(0, 0, 1, "neutral");

            Verifica(
                s.mock.Ritiri == 3,
                "Proposta ritirata al ritorno alla neutralita'");

            s.controller.FineSessione();

            // Verifica della perdita del segnale
            Scenario perso = new Scenario();

            perso.IpoAlto();

            long idPerso = perso.mock.UltimoId;

            // Ultimo campione a 1000 ms
            // Timeout superato a 1501 ms
            perso.controller.Aggiorna(1501);

            Verifica(
                perso.mock.UltimoStato == Segnale.perso &&
                perso.mock.Ritiri == 1 &&
                perso.mock.UltimoIdRitirato == idPerso,
                "Proposta del prato ritirata a segnale perso");

            perso.controller.Accetta(idPerso);

            Verifica(
                perso.mock.Ingressi == 0,
                "Proposta non accettabile dopo perdita segnale");

            perso.controller.FineSessione();
        }

        // ==========================================
        // TEST 9: IPOATTIVAZIONE SENZA PROFILO
        // ==========================================

        private static void TestIpoattivazioneSenzaProfilo()
        {
            Console.WriteLine(
                "\n--- IPOATTIVAZIONE SENZA PROFILO ---");

            Scenario s = new Scenario();

            s.controller.EntraManualmente(
                Scena.giardino_zen);

            s.ScenaPronta(Scena.giardino_zen);

            s.controller.Adattamento(true);

            s.IpoAlto();

            Verifica(
                s.mock.Proposte == 1 &&
                s.mock.UltimaScenaProposta ==
                    Scena.prato_alba,
                "Suggerimento correttivo generato");

            Verifica(
                s.mock.Profili == 0,
                "Nessun profilo attivante automatico");

            Verifica(
                s.mock.Ingressi == 1,
                "Nessun cambio automatico della stanza");

            s.controller.Accetta(s.mock.UltimoId);

            s.ScenaPronta(Scena.prato_alba);

            Verifica(
                s.mock.Ingressi == 2 &&
                s.mock.UltimaScenaIngresso ==
                    Scena.prato_alba,
                "Cambio stanza soltanto dopo accettazione");

            Verifica(
                s.mock.Profili == 0,
                "Nessun nuovo profilo dopo ingresso nel prato");

            s.controller.FineSessione();
        }

        // ==========================================
        // TEST 10: CLASSIFICAZIONE EMOZIONI
        // ==========================================

        private static void TestClassificazioneEmozioni()
        {
            Console.WriteLine(
                "\n--- CLASSIFICAZIONE EMOZIONI ---");

            VerificaEmozione(
                "Rabbia",
                "anger",
                -0.7,
                0.7,
                Fascia.Alta,
                Scena.foresta);

            VerificaEmozione(
                "Paura",
                "fear",
                -0.65,
                0.75,
                Fascia.Alta,
                Scena.foresta);

            VerificaEmozione(
                "Tristezza",
                "sadness",
                -0.7,
                -0.5,
                Fascia.IpoAlta,
                Scena.prato_alba);

            VerificaEmozione(
                "Felicita'",
                "happiness",
                0.8,
                0.6,
                Fascia.Bassa,
                null);

            VerificaEmozione(
                "Neutrale",
                "neutral",
                0,
                0,
                Fascia.Bassa,
                null);

            VerificaEmozione("S sotto la soglia moderata", "anger", -1, 0.12499, Fascia.Bassa, null);
            VerificaEmozione("S sulla soglia moderata", "anger", -1, 0.125, Fascia.Moderata, null);
            VerificaEmozione("S sotto la soglia alta", "anger", -1, 0.27499, Fascia.Moderata, null);
            VerificaEmozione("S sulla soglia alta", "anger", -1, 0.275, Fascia.Alta, Scena.foresta);

            // Sipo = 0.195: sotto soglia
            VerificaEmozione(
                "Ipoattivazione sotto soglia",
                "sadness",
                -0.5,
                -0.39,
                Fascia.Bassa,
                null);

            // Sipo = 0.20: sulla soglia
            VerificaEmozione(
                "Ipoattivazione sulla soglia",
                "sadness",
                -0.5,
                -0.4,
                Fascia.IpoAlta,
                Scena.prato_alba);

            // Sipo = 0.205: sopra soglia
            VerificaEmozione(
                "Ipoattivazione sopra soglia",
                "sadness",
                -0.5,
                -0.41,
                Fascia.IpoAlta,
                Scena.prato_alba);
        }

        private static void VerificaEmozione(
            string nome,
            string espressione,
            double v,
            double a,
            Fascia fasciaAttesa,
            Scena? scenaAttesa)
        {
            DecisionEngine engine = new DecisionEngine();

            PacchettoAI p = new PacchettoAI
            {
                tracking_valid = true,
                metrics_valid = true,
                quality_flag = "ok",

                valence = v,
                arousal = a,

                altered_state_score =
                    Math.Max(0, -v) *
                        Math.Max(0, a),

                dominant_expression = espressione,
                max_model_probability = 1.0
            };

            Fascia fascia = engine.Classifica(p);

            Verifica(
                fascia == fasciaAttesa,
                nome + ": classificazione corretta");

            Verifica(
                engine.SelezionaProposta(fascia) ==
                    scenaAttesa,
                nome + ": suggerimento corretto");

            // Verifica del controller dopo un secondo
            // di campioni sintetici
            Scenario s = new Scenario();

            s.Invia(v, a, 11, espressione);

            if (scenaAttesa.HasValue)
            {
                Verifica(
                    s.mock.Proposte == 1 &&
                    s.mock.UltimaScenaProposta ==
                        scenaAttesa,
                    nome + ": proposta dopo persistenza");
            }
            else
            {
                Verifica(
                    s.mock.Proposte == 0,
                    nome + ": nessuna proposta");
            }

            s.controller.FineSessione();
        }

        // ==========================================
        // FUNZIONE DI VERIFICA
        // ==========================================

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
