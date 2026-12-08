using System;
using System.Collections.Generic;
using ToBeChill.Contracts;

namespace ToBeChill.Ambienti.Core
{
    // Orologio iniettabile: in gioco usa l'ora di sistema, nei test un orologio finto.
    public interface IOrologio
    {
        long OraUnixMs { get; }
    }

    public sealed class OrologioSistema : IOrologio
    {
        public long OraUnixMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    // Valori [0,1] di una stanza: configurazione iniziale e profili moderato/minimo.
    public sealed class DefinizioneStanza
    {
        public Scena Scena;
        public Dictionary<Parametro, double> Iniziale = new Dictionary<Parametro, double>();
        public Dictionary<Profilo, Dictionary<Parametro, double>> Profili =
            new Dictionary<Profilo, Dictionary<Parametro, double>>();
    }

    // Identificatori stabili usati nel campo "motivo" di ModificaApplicata.
    public static class Motivi
    {
        public const string SegnalePerso      = "segnale_perso";
        public const string InterventoManuale = "intervento_manuale";
        public const string NuovoProfilo      = "nuovo_profilo";
        public const string CambioScena       = "cambio_scena";
        public const string Slider            = "slider";
        public static string DiProfilo(Profilo p) => "profilo_" + p;
    }

    /// <summary>
    /// Logica del blocco 4 senza UnityEngine: valori correnti, transizioni lineari,
    /// interruzioni, regolazioni manuali ed eventi verso i blocchi 2 e 3.
    /// Il ControllerAmbiente (MonoBehaviour) lo chiama sul thread principale.
    /// </summary>
    public sealed class MotoreAmbiente
    {
        public const double DurataMinSec = 5.0;
        public const double DurataMaxSec = 10.0;
        const double Epsilon = 1e-9;

        static readonly Parametro[] TuttiParametri = (Parametro[])Enum.GetValues(typeof(Parametro));

        sealed class Transizione
        {
            public long InizioMs;
            public long DurataMs;
            public long UltimoMs;
            public Profilo Profilo;
            public Dictionary<Parametro, double> Da;
            public Dictionary<Parametro, double> A;
            public PacchettoAI Indicatori;
            public long FineMs => InizioMs + DurataMs;
        }

        readonly IOrologio orologio;
        readonly List<IEventiAmbiente> ascoltatori = new List<IEventiAmbiente>();
        readonly Dictionary<Parametro, double> correnti = new Dictionary<Parametro, double>();
        DefinizioneStanza stanza;
        Transizione transizione;

        /// <summary>Chiamato ogni volta che un valore [0,1] cambia: lo strato visivo lo applica.</summary>
        public event Action<Parametro, double> ValoreCambiato;

        /// <summary>Messaggi diagnostici per comandi rifiutati (Unity li stampa con Debug.LogWarning).</summary>
        public event Action<string> Avviso;

        public MotoreAmbiente(IOrologio orologio)
        {
            this.orologio = orologio ?? throw new ArgumentNullException(nameof(orologio));
        }

        public bool StanzaCaricata => stanza != null;
        public Scena? ScenaCorrente => stanza == null ? (Scena?)null : stanza.Scena;
        public bool TransizioneInCorso => transizione != null;

        public double Valore(Parametro p) => correnti.TryGetValue(p, out var v) ? v : double.NaN;

        public Dictionary<Parametro, double> CopiaValori()
        {
            var copia = new Dictionary<Parametro, double>();
            foreach (var kv in correnti) copia[kv.Key] = kv.Value;
            return copia;
        }

        public void Registra(IEventiAmbiente ascoltatore)
        {
            if (ascoltatore != null && !ascoltatori.Contains(ascoltatore)) ascoltatori.Add(ascoltatore);
        }

        public void Rimuovi(IEventiAmbiente ascoltatore) => ascoltatori.Remove(ascoltatore);

        // ------------------------------------------------------------------ scene

        public void CaricaStanza(DefinizioneStanza def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            foreach (var p in TuttiParametri)
                if (!def.Iniziale.TryGetValue(p, out var v) || !ValoreValido(v))
                    throw new ArgumentException($"Valore iniziale mancante o fuori da [0,1] per {p} in {def.Scena}");

            InterrompiSeAttiva(Motivi.CambioScena, emettiStato: false);
            stanza = def;
            correnti.Clear();
            foreach (var p in TuttiParametri)
            {
                correnti[p] = def.Iniziale[p];
                ValoreCambiato?.Invoke(p, correnti[p]);
            }
            EmettiStato();
        }

        public void ScaricaStanza()
        {
            InterrompiSeAttiva(Motivi.CambioScena, emettiStato: false);
            stanza = null;
            correnti.Clear();
        }

        // ------------------------------------------------------------- comandi 2 -> 4

        public bool ApplicaProfilo(Scena scena, Profilo profilo, double durataSec, PacchettoAI indicatori)
        {
            if (!ControllaScena(scena, nameof(ApplicaProfilo))) return false;
            if (double.IsNaN(durataSec) || durataSec < DurataMinSec || durataSec > DurataMaxSec)
            {
                Avvisa($"ApplicaProfilo rifiutato: durata {durataSec} s fuori da [{DurataMinSec}, {DurataMaxSec}]");
                return false;
            }
            if (!stanza.Profili.TryGetValue(profilo, out var obiettivo) || obiettivo == null)
            {
                Avvisa($"ApplicaProfilo rifiutato: profilo {profilo} non definito per {scena}");
                return false;
            }

            long ora = orologio.OraUnixMs;
            InterrompiSeAttiva(Motivi.NuovoProfilo, emettiStato: false);

            var da = CopiaValori();
            var a = new Dictionary<Parametro, double>();
            foreach (var p in TuttiParametri)
                a[p] = obiettivo.TryGetValue(p, out var v) && ValoreValido(v) ? v : da[p];

            transizione = new Transizione
            {
                InizioMs = ora,
                UltimoMs = ora,
                DurataMs = (long)Math.Round(durataSec * 1000.0),
                Profilo = profilo,
                Da = da,
                A = a,
                Indicatori = Copia(indicatori)
            };
            return true;
        }

        /// <summary>Regolazione manuale: immediata, prevale su una transizione automatica.</summary>
        public bool RegolaParametro(Scena scena, Parametro parametro, double valore)
        {
            if (!ControllaScena(scena, nameof(RegolaParametro))) return false;
            if (!ValoreValido(valore))
            {
                Avvisa($"RegolaParametro rifiutato: {valore} non è un numero finito in [0,1]");
                return false;
            }

            long ora = orologio.OraUnixMs;
            InterrompiSeAttiva(Motivi.InterventoManuale, emettiStato: false);

            double prima = correnti[parametro];
            if (Math.Abs(valore - prima) > Epsilon)
            {
                Imposta(parametro, valore);
                var s = stanza.Scena;
                Notifica(l => l.ModificaApplicata(ora, s, parametro, prima, valore,
                    Origine.manuale, Motivi.Slider, Esito.completata, null));
            }
            EmettiStato();
            return true;
        }

        public void SospendiAutomatico() => SospendiAutomatico(Motivi.SegnalePerso);

        /// <summary>Congela i valori raggiunti a metà transizione. Senza transizione non fa nulla.</summary>
        public void SospendiAutomatico(string motivo)
        {
            InterrompiSeAttiva(motivo ?? Motivi.SegnalePerso, emettiStato: true);
        }

        /// <summary>Da chiamare a ogni frame: avanza la transizione e la chiude alla fine.</summary>
        public void Aggiorna()
        {
            if (transizione == null) return;
            long ora = orologio.OraUnixMs;
            AggiornaValori(ora);
            if (ora >= transizione.FineMs)
                Chiudi(Esito.completata, Motivi.DiProfilo(transizione.Profilo), emettiStato: true);
        }

        // ---------------------------------------------------------------- interni

        void InterrompiSeAttiva(string motivo, bool emettiStato)
        {
            if (transizione == null) return;
            AggiornaValori(orologio.OraUnixMs);
            Chiudi(Esito.interrotta, motivo, emettiStato);
        }

        void AggiornaValori(long ora)
        {
            var t = transizione;
            double f = t.DurataMs <= 0 ? 1.0 : (ora - t.InizioMs) / (double)t.DurataMs;
            if (f < 0) f = 0;
            if (f > 1) f = 1;
            foreach (var p in TuttiParametri)
                Imposta(p, t.Da[p] + (t.A[p] - t.Da[p]) * f);
            t.UltimoMs = Math.Min(Math.Max(ora, t.InizioMs), t.FineMs);
        }

        // Un evento per ogni parametro effettivamente variato, nessuno per valori identici.
        void Chiudi(Esito esito, string motivo, bool emettiStato)
        {
            var t = transizione;
            transizione = null;
            var s = stanza.Scena;
            foreach (var p in TuttiParametri)
            {
                double prima = t.Da[p];
                double dopo = correnti[p];
                if (Math.Abs(dopo - prima) <= Epsilon) continue;
                Notifica(l => l.ModificaApplicata(t.UltimoMs, s, p, prima, dopo,
                    Origine.automatica, motivo, esito, Copia(t.Indicatori)));
            }
            if (emettiStato) EmettiStato();
        }

        void Imposta(Parametro p, double v)
        {
            if (correnti.TryGetValue(p, out var vecchio) && Math.Abs(vecchio - v) <= Epsilon) return;
            correnti[p] = v;
            ValoreCambiato?.Invoke(p, v);
        }

        public void EmettiStato()
        {
            if (stanza == null) return;
            var s = stanza.Scena;
            Notifica(l => l.StatoAmbiente(s, CopiaValori()));
        }

        bool ControllaScena(Scena scena, string comando)
        {
            if (stanza == null)
            {
                Avvisa($"{comando} rifiutato: nessuna stanza caricata (attendere StatoAmbiente)");
                return false;
            }
            if (stanza.Scena != scena)
            {
                Avvisa($"{comando} rifiutato: richiesto {scena}, caricata {stanza.Scena}");
                return false;
            }
            return true;
        }

        void Notifica(Action<IEventiAmbiente> azione)
        {
            foreach (var l in ascoltatori.ToArray())
            {
                try { azione(l); }
                catch (Exception e) { Avvisa($"Eccezione in un ascoltatore: {e}"); }
            }
        }

        void Avvisa(string messaggio) => Avviso?.Invoke(messaggio);

        static bool ValoreValido(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0.0 && v <= 1.0;

        public static PacchettoAI Copia(PacchettoAI p)
        {
            if (p == null) return null;
            return new PacchettoAI
            {
                schema_version = p.schema_version,
                sequence_id = p.sequence_id,
                capture_timestamp_unix_ms = p.capture_timestamp_unix_ms,
                sent_timestamp_unix_ms = p.sent_timestamp_unix_ms,
                tracking_valid = p.tracking_valid,
                metrics_valid = p.metrics_valid,
                quality_flag = p.quality_flag,
                dominant_expression = p.dominant_expression,
                valence = p.valence,
                arousal = p.arousal,
                altered_state_score = p.altered_state_score,
                max_model_probability = p.max_model_probability
            };
        }
    }
}
