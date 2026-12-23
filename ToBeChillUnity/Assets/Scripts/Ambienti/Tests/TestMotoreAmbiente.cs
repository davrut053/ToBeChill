using System.Collections.Generic;
using NUnit.Framework;
using ToBeChill.Ambienti.Core;
using ToBeChill.Contracts;

namespace ToBeChill.Ambienti.Tests
{
    // Window > General > Test Runner > EditMode > Run All
    public sealed class TestMotoreAmbiente
    {
        const long T0 = 1800000000000;
        const double Tolleranza = 0.001;

        sealed class OrologioFinto : IOrologio
        {
            public long OraUnixMs { get; set; }
        }

        sealed class Modifica
        {
            public long Tempo; public Scena Scena; public Parametro Parametro;
            public double Prima, Dopo; public Origine Origine; public string Motivo;
            public Esito Esito; public PacchettoAI Indicatori;
        }

        sealed class RegistroFinto : IEventiAmbiente
        {
            public readonly List<Modifica> Modifiche = new List<Modifica>();
            public readonly List<Dictionary<Parametro, double>> Stati = new List<Dictionary<Parametro, double>>();

            public void StatoAmbiente(Scena scena, IReadOnlyDictionary<Parametro, double> parametri)
            {
                var copia = new Dictionary<Parametro, double>();
                foreach (var kv in parametri) copia[kv.Key] = kv.Value;
                Stati.Add(copia);
            }

            public void ModificaApplicata(long tempoUnixMs, Scena scena, Parametro parametro, double prima, double dopo,
                Origine origine, string motivo, Esito esito, PacchettoAI indicatori)
            {
                Modifiche.Add(new Modifica
                {
                    Tempo = tempoUnixMs, Scena = scena, Parametro = parametro, Prima = prima, Dopo = dopo,
                    Origine = origine, Motivo = motivo, Esito = esito, Indicatori = indicatori
                });
            }
        }

        OrologioFinto orologio;
        RegistroFinto registro;
        MotoreAmbiente motore;

        static Dictionary<Parametro, double> Valori(double l, double s, double v, double a) =>
            new Dictionary<Parametro, double>
            {
                [Parametro.luminosita] = l, [Parametro.saturazione] = s,
                [Parametro.volume_secondario] = v, [Parametro.velocita_animazioni] = a
            };

        // Pacchetto di casi.json (blocco4.a_0ms)
        static PacchettoAI PacchettoAlto() => new PacchettoAI
        {
            schema_version = "1.2", sequence_id = 1,
            capture_timestamp_unix_ms = T0, sent_timestamp_unix_ms = T0,
            tracking_valid = true, metrics_valid = true, quality_flag = "ok",
            valence = -0.7, arousal = 0.7, altered_state_score = 0.49,
            dominant_expression = "anger", max_model_probability = 1.0
        };

        [SetUp]
        public void Prepara()
        {
            orologio = new OrologioFinto { OraUnixMs = T0 };
            registro = new RegistroFinto();
            motore = new MotoreAmbiente(orologio);
            motore.Registra(registro);
            motore.CaricaStanza(new DefinizioneStanza
            {
                Scena = Scena.foresta,
                Iniziale = Valori(1, 1, 1, 1),
                Profili = new Dictionary<Profilo, Dictionary<Parametro, double>>
                {
                    [Profilo.minimo] = Valori(1, 1, 0.4, 1),     // profilo_minimo_di_test
                    [Profilo.moderato] = Valori(1, 1, 1, 1),     // identico all'iniziale
                }
            });
        }

        [Test]
        public void Caricamento_EmetteStatoConTuttiIParametri()
        {
            Assert.AreEqual(1, registro.Stati.Count);
            Assert.AreEqual(4, registro.Stati[0].Count);
            Assert.AreEqual(0, registro.Modifiche.Count);
        }

        [Test]
        public void CasiJson_Blocco4_SospensioneA3s_FermaIlVolumeA070()
        {
            var pacchetto = PacchettoAlto();
            Assert.IsTrue(motore.ApplicaProfilo(Scena.foresta, Profilo.minimo, 6, pacchetto));

            orologio.OraUnixMs = T0 + 3000;
            motore.SospendiAutomatico();

            Assert.AreEqual(1, registro.Modifiche.Count, "Un solo parametro è cambiato");
            var m = registro.Modifiche[0];
            Assert.AreEqual(T0 + 3000, m.Tempo);
            Assert.AreEqual(Scena.foresta, m.Scena);
            Assert.AreEqual(Parametro.volume_secondario, m.Parametro);
            Assert.AreEqual(1.0, m.Prima, Tolleranza);
            Assert.AreEqual(0.7, m.Dopo, Tolleranza);
            Assert.AreEqual(Origine.automatica, m.Origine);
            Assert.AreEqual("segnale_perso", m.Motivo);
            Assert.AreEqual(Esito.interrotta, m.Esito);
            Assert.IsNotNull(m.Indicatori);
            Assert.AreNotSame(pacchetto, m.Indicatori, "Va passata una copia");
            Assert.AreEqual(1L, m.Indicatori.sequence_id);
            Assert.AreEqual(0.49, m.Indicatori.altered_state_score.Value, Tolleranza);

            // volume_a_6000ms: il valore resta congelato
            orologio.OraUnixMs = T0 + 6000;
            motore.Aggiorna();
            Assert.AreEqual(0.7, motore.Valore(Parametro.volume_secondario), Tolleranza);
            Assert.AreEqual(1, registro.Modifiche.Count);
            Assert.IsFalse(motore.TransizioneInCorso);
        }

        [Test]
        public void Transizione_Completata_RaggiungeIlProfilo()
        {
            motore.ApplicaProfilo(Scena.foresta, Profilo.minimo, 6, PacchettoAlto());
            orologio.OraUnixMs = T0 + 1500;
            motore.Aggiorna();
            Assert.AreEqual(0.85, motore.Valore(Parametro.volume_secondario), Tolleranza);
            Assert.AreEqual(0, registro.Modifiche.Count, "Nessun evento a metà transizione");

            orologio.OraUnixMs = T0 + 6100;
            motore.Aggiorna();
            Assert.AreEqual(0.4, motore.Valore(Parametro.volume_secondario), Tolleranza);
            Assert.AreEqual(1, registro.Modifiche.Count);
            Assert.AreEqual(Esito.completata, registro.Modifiche[0].Esito);
            Assert.AreEqual("profilo_minimo", registro.Modifiche[0].Motivo);
            Assert.AreEqual(T0 + 6000, registro.Modifiche[0].Tempo);
        }

        [Test]
        public void ProfiloIdentico_NessunaModifica()
        {
            motore.ApplicaProfilo(Scena.foresta, Profilo.moderato, 5, PacchettoAlto());
            orologio.OraUnixMs = T0 + 5000;
            motore.Aggiorna();
            Assert.AreEqual(0, registro.Modifiche.Count);
        }

        [Test]
        public void Manuale_PrevaleSullaTransizione()
        {
            motore.ApplicaProfilo(Scena.foresta, Profilo.minimo, 6, PacchettoAlto());
            orologio.OraUnixMs = T0 + 2000;
            Assert.IsTrue(motore.RegolaParametro(Scena.foresta, Parametro.luminosita, 0.6));

            Assert.AreEqual(2, registro.Modifiche.Count);
            var interrotta = registro.Modifiche[0];
            Assert.AreEqual(Parametro.volume_secondario, interrotta.Parametro);
            Assert.AreEqual(0.8, interrotta.Dopo, Tolleranza);
            Assert.AreEqual(Esito.interrotta, interrotta.Esito);
            Assert.AreEqual("intervento_manuale", interrotta.Motivo);

            // Come blocco3.input_registro di casi.json
            var manuale = registro.Modifiche[1];
            Assert.AreEqual(Parametro.luminosita, manuale.Parametro);
            Assert.AreEqual(1.0, manuale.Prima, Tolleranza);
            Assert.AreEqual(0.6, manuale.Dopo, Tolleranza);
            Assert.AreEqual(Origine.manuale, manuale.Origine);
            Assert.AreEqual("slider", manuale.Motivo);
            Assert.AreEqual(Esito.completata, manuale.Esito);
            Assert.IsNull(manuale.Indicatori);
            Assert.IsFalse(motore.TransizioneInCorso);
        }

        [Test]
        public void Manuale_StessoValore_NessunEvento()
        {
            motore.RegolaParametro(Scena.foresta, Parametro.luminosita, 1.0);
            Assert.AreEqual(0, registro.Modifiche.Count);
        }

        [TestCase(4.9)]
        [TestCase(10.1)]
        [TestCase(double.NaN)]
        public void DurataFuoriIntervallo_Rifiutata(double durata)
        {
            Assert.IsFalse(motore.ApplicaProfilo(Scena.foresta, Profilo.minimo, durata, PacchettoAlto()));
            Assert.IsFalse(motore.TransizioneInCorso);
        }

        [Test]
        public void ScenaDiversa_Rifiutata()
        {
            Assert.IsFalse(motore.ApplicaProfilo(Scena.giardino_zen, Profilo.minimo, 6, PacchettoAlto()));
            Assert.IsFalse(motore.RegolaParametro(Scena.giardino_zen, Parametro.luminosita, 0.5));
        }

        [TestCase(-0.1)]
        [TestCase(1.1)]
        [TestCase(double.PositiveInfinity)]
        public void ValoreManualeNonValido_Rifiutato(double valore)
        {
            Assert.IsFalse(motore.RegolaParametro(Scena.foresta, Parametro.luminosita, valore));
        }

        [Test]
        public void Sospendi_SenzaTransizione_NonFaNulla()
        {
            int stati = registro.Stati.Count;
            motore.SospendiAutomatico();
            Assert.AreEqual(0, registro.Modifiche.Count);
            Assert.AreEqual(stati, registro.Stati.Count);
        }
    }
}
