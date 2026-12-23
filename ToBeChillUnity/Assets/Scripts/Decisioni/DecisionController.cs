
using System;
using System.Collections.Generic;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    public sealed class DecisionController :
        IAzioniSessione, IEventiAmbiente
    {
        // Componenti interni del Blocco 2
        private readonly PacketValidator validator =
            new PacketValidator();

        private readonly SignalMonitor monitor =
            new SignalMonitor();

        private readonly DecisionEngine engine =
            new DecisionEngine();

        // Collegamenti con i Blocchi 3 e 4
        private readonly INotificheUI ui;
        private readonly IAmbiente ambiente;

        // Preferenze dell'utente
        private readonly HashSet<Scena> sceneEscluse =
            new HashSet<Scena>();

        private string[] stimoliEsclusi =
            new string[0];

        // Stato della sessione
        private bool sessioneAttiva;
        private bool suggerimentiAbilitati = true;
        private bool adattamentoAbilitato = false;

        // Gestione delle proposte
        private long prossimoIdProposta = 1;
        private long? propostaAttiva;
        private Scena? scenaPropostaAttiva;
        private bool propostaGiaEmessa;

        // Stato dell'ambiente
        private Scena? scenaCorrente;
        private Scena? scenaInCaricamento;
        private Profilo? ultimoProfilo;

        private readonly Dictionary<Parametro, double>
            parametriCorrenti =
                new Dictionary<Parametro, double>();

        public Scena? ScenaDaRipristinare => scenaInCaricamento ?? scenaCorrente;

        // Ultimo pacchetto AI utilizzabile
        private PacchettoAI ultimoPacchetto;

        private const double DurataTransizione = 6.0;

        // Costruttore
        public DecisionController(
            INotificheUI ui,
            IAmbiente ambiente)
        {
            this.ui = ui ??
                throw new ArgumentNullException(nameof(ui));

            this.ambiente = ambiente ??
                throw new ArgumentNullException(nameof(ambiente));

            monitor.StatoCambiato += GestisciStatoSegnale;
        }

        // ==========================================
        // 1. GESTIONE DELLA SESSIONE
        // ==========================================

        public void IniziaSessione(
            bool consenso,
            long tempoMs)
        {
            if (sessioneAttiva)
                throw new InvalidOperationException(
                    "Sessione gia' attiva");

            validator.Reset();

            sessioneAttiva = true;
            suggerimentiAbilitati = true;
            adattamentoAbilitato = false;

            prossimoIdProposta = 1;
            propostaAttiva = null;
            scenaPropostaAttiva = null;
            propostaGiaEmessa = false;

            ultimoPacchetto = null;
            ultimoProfilo = null;

            scenaCorrente = null;
            scenaInCaricamento = null;
            parametriCorrenti.Clear();

            if (consenso)
            {
                monitor.Avvia(tempoMs);
            }
            else
            {
                monitor.Disabilita();

                ui.StatoSegnale(
                    Segnale.disabilitato,
                    "disabilitato");
            }
        }

        public void FineSessione()
        {
            if (!sessioneAttiva)
                return;

            sessioneAttiva = false;
            adattamentoAbilitato = false;

            RitiraPropostaAttiva();

            ambiente.SospendiAutomatico();

            monitor.Disabilita();
            validator.Reset();

            ultimoPacchetto = null;
            ultimoProfilo = null;
            propostaGiaEmessa = false;

            scenaCorrente = null;
            scenaInCaricamento = null;

            parametriCorrenti.Clear();
            sceneEscluse.Clear();

            stimoliEsclusi = new string[0];
        }

        // ==========================================
        // 2. RICEZIONE E VALIDAZIONE DEI DATI
        // ==========================================

        public bool Ricevi(
            byte[] data,
            long timestampRicezione,
            long tempoMs,
            long ritardoCodaMs = 0)
        {
            if (!sessioneAttiva ||
                monitor.Stato == Segnale.disabilitato)
                return false;

            // Controllo del watchdog
            monitor.Aggiorna(tempoMs);

            // Validazione del pacchetto ricevuto
            if (!validator.TryValidate(
                data,
                timestampRicezione,
                out PacchettoAI pacchetto,
                out string causa))
            {
                return false;
            }

            long timestampRiferimento =
                pacchetto.capture_timestamp_unix_ms ??
                pacchetto.sent_timestamp_unix_ms;

            long etaFrameMs =
                timestampRicezione -
                timestampRiferimento +
                Math.Max(0, ritardoCodaMs);

            ElaboraPacchetto(
                pacchetto,
                tempoMs,
                etaFrameMs);

            return true;
        }

        // Elaborazione di un pacchetto gia' validato
        public void ElaboraPacchetto(
            PacchettoAI pacchetto,
            long tempoMs,
            long etaFrameMs)
        {
            if (!sessioneAttiva ||
                monitor.Stato == Segnale.disabilitato)
                return;

            Fascia? fasciaPrecedente =
                monitor.FasciaCorrente;

            if (!monitor.Osserva(
                pacchetto,
                tempoMs,
                etaFrameMs))
            {
                return;
            }

            ultimoPacchetto = CopiaPacchetto(pacchetto);

            // Una variazione di fascia conclude
            // l'episodio precedente e permette
            // una nuova valutazione delle decisioni
            if (monitor.FasciaCorrente != fasciaPrecedente)
            {
                ultimoProfilo = null;
                propostaGiaEmessa = false;

                RitiraPropostaAttiva();
            }

            // Soltanto le fasce Alta e IpoAlta
            // possono generare suggerimenti
            if (monitor.FasciaCorrente != Fascia.Alta &&
                monitor.FasciaCorrente != Fascia.IpoAlta)
            {
                propostaGiaEmessa = false;

                RitiraPropostaAttiva();
            }

            ValutaDecisioni();
        }

        // Un campione intermedio sovrascritto ha cambiato fascia.
        internal void InterrompiPersistenzaFascia()
        {
            if (!sessioneAttiva ||
                monitor.Stato == Segnale.disabilitato)
                return;

            monitor.InterrompiPersistenzaFascia();
            ultimoProfilo = null;
            propostaGiaEmessa = false;
            RitiraPropostaAttiva();
        }

        // Da richiamare continuamente, anche
        // quando non arrivano pacchetti
        public void Aggiorna(long tempoMs)
        {
            if (sessioneAttiva)
                monitor.Aggiorna(tempoMs);
        }

        // ==========================================
        // 3. GESTIONE DELLO STATO DEL SEGNALE
        // ==========================================

        private void GestisciStatoSegnale(
            Segnale stato,
            string causa)
        {
            if (stato == Segnale.perso)
            {
                ultimoPacchetto = null;
                ultimoProfilo = null;

                propostaGiaEmessa = false;

                RitiraPropostaAttiva();

                ambiente.SospendiAutomatico();
            }

            // Notifica al Blocco 3
            ui.StatoSegnale(stato, causa);
        }

        // ==========================================
        // 4. LOGICA DECISIONALE
        // ==========================================

        private void ValutaDecisioni()
        {
            if (!sessioneAttiva ||
                monitor.Stato != Segnale.valido ||
                !monitor.FasciaPersistente.HasValue ||
                ultimoPacchetto == null)
            {
                return;
            }

            Fascia fascia =
                monitor.FasciaPersistente.Value;

            // Verifica della possibilita' di
            // proporre una stanza
            Scena? proposta =
                engine.SelezionaProposta(fascia);

            // Non si propone la stanza in cui l'utente
            // si trova gia' o che sta caricando: la
            // proposta resta possibile dopo l'uscita
            if (suggerimentiAbilitati &&
                !propostaGiaEmessa &&
                proposta.HasValue &&
                !sceneEscluse.Contains(proposta.Value) &&
                ScenaDaRipristinare != proposta.Value)
            {
                long id = prossimoIdProposta++;

                propostaAttiva = id;
                scenaPropostaAttiva = proposta.Value;
                propostaGiaEmessa = true;

                // Motivazione distinta in base
                // alla fascia emotiva persistente
                string motivo = fascia == Fascia.IpoAlta
                    ? "ipoalta_persistente"
                    : "alta_persistente";

                ui.Proposta(
                    id,
                    proposta.Value,
                    motivo);
            }

            // Verifica della possibilita' di
            // modificare gli stimoli ambientali
            ApplicaProfiloAutomatico();
        }

        private void ApplicaProfiloAutomatico()
        {
            if (!sessioneAttiva ||
                !adattamentoAbilitato ||
                monitor.Stato != Segnale.valido ||
                !monitor.FasciaPersistente.HasValue ||
                !scenaCorrente.HasValue ||
                scenaInCaricamento.HasValue ||
                ultimoPacchetto == null)
            {
                return;
            }

            if (sceneEscluse.Contains(scenaCorrente.Value))
                return;

            Profilo? profilo =
                engine.SelezionaProfilo(
                    monitor.FasciaPersistente.Value);

            if (!profilo.HasValue)
                return;

            // Evita di inviare continuamente
            // lo stesso comando
            if (ultimoProfilo == profilo)
                return;

            ultimoProfilo = profilo;

            ambiente.ApplicaProfilo(
                scenaCorrente.Value,
                profilo.Value,
                DurataTransizione,
                CopiaPacchetto(ultimoPacchetto));
        }

        // ==========================================
        // 5. PREFERENZE DELL'UTENTE
        // ==========================================

        public void Preferenze(
            Scena[] sceneEscluse,
            string[] stimoliEsclusi)
        {
            this.sceneEscluse.Clear();

            if (sceneEscluse != null)
            {
                foreach (Scena scena in sceneEscluse)
                {
                    this.sceneEscluse.Add(scena);
                }
            }

            this.stimoliEsclusi =
                stimoliEsclusi == null
                ? new string[0]
                : (string[])stimoliEsclusi.Clone();

            // Inoltro delle esclusioni al Blocco 4
            ambiente.Esclusioni(
                (string[])this.stimoliEsclusi.Clone());

            // La scena proposta potrebbe non essere
            // piu' compatibile con le preferenze
            if (scenaPropostaAttiva.HasValue &&
                this.sceneEscluse.Contains(
                    scenaPropostaAttiva.Value))
            {
                RitiraPropostaAttiva();
            }

            if (scenaCorrente.HasValue &&
                this.sceneEscluse.Contains(scenaCorrente.Value))
            {
                ultimoProfilo = null;
                ambiente.SospendiAutomatico();
            }
        }

        // ==========================================
        // 6. GESTIONE DELLE PROPOSTE
        // ==========================================

        public void Accetta(long idProposta)
        {
            if (!sessioneAttiva ||
                propostaAttiva != idProposta ||
                !scenaPropostaAttiva.HasValue ||
                sceneEscluse.Contains(
                    scenaPropostaAttiva.Value))
            {
                return;
            }

            // Memorizza la destinazione prima
            // di ritirare la proposta
            Scena destinazione =
                scenaPropostaAttiva.Value;

            RitiraPropostaAttiva();

            // Ingresso nella scena effettivamente
            // proposta e accettata dall'utente
            RichiediIngresso(destinazione);
        }

        public void Ignora(long idProposta)
        {
            if (propostaAttiva != idProposta)
                return;

            RitiraPropostaAttiva();
        }

        public void DisattivaSuggerimenti()
        {
            suggerimentiAbilitati = false;

            RitiraPropostaAttiva();
        }

        private void RitiraPropostaAttiva()
        {
            if (!propostaAttiva.HasValue)
            {
                scenaPropostaAttiva = null;
                return;
            }

            long id = propostaAttiva.Value;

            propostaAttiva = null;
            scenaPropostaAttiva = null;

            ui.RitiraProposta(id);
        }

        // ==========================================
        // 7. ADATTAMENTI AUTOMATICI
        // ==========================================

        public void Adattamento(bool abilitato)
        {
            if (!sessioneAttiva ||
                adattamentoAbilitato == abilitato)
            {
                return;
            }

            adattamentoAbilitato = abilitato;

            ultimoProfilo = null;

            if (!abilitato)
            {
                ambiente.SospendiAutomatico();
                return;
            }

            ApplicaProfiloAutomatico();
        }

        // ==========================================
        // 8. COMANDI MANUALI
        // ==========================================

        public void EntraManualmente(Scena scena)
        {
            if (!sessioneAttiva ||
                !Enum.IsDefined(typeof(Scena), scena) ||
                sceneEscluse.Contains(scena))
            {
                return;
            }

            adattamentoAbilitato = false;

            RitiraPropostaAttiva();

            RichiediIngresso(scena);
        }

        public void EsciScena()
        {
            if (!sessioneAttiva || !ScenaDaRipristinare.HasValue)
                return;

            adattamentoAbilitato = false;
            scenaCorrente = null;
            scenaInCaricamento = null;
            ultimoProfilo = null;
            parametriCorrenti.Clear();

            RitiraPropostaAttiva();
            ambiente.EsciScena();
        }

        private void RichiediIngresso(Scena scena)
        {
            ambiente.SospendiAutomatico();

            scenaCorrente = null;
            scenaInCaricamento = scena;

            parametriCorrenti.Clear();

            ultimoProfilo = null;

            ambiente.Esclusioni(
                (string[])stimoliEsclusi.Clone());

            // Comando di ingresso al Blocco 4
            ambiente.EntraScena(scena);
        }

        public void RegolaManualmente(
            Scena scena,
            Parametro parametro,
            double valore)
        {
            if (!sessioneAttiva ||
                scenaCorrente != scena ||
                scenaInCaricamento.HasValue ||
                !Enum.IsDefined(typeof(Parametro), parametro))
            {
                return;
            }

            if (double.IsNaN(valore) ||
                double.IsInfinity(valore) ||
                valore < 0 ||
                valore > 1)
            {
                return;
            }

            // Il comando manuale ha precedenza
            adattamentoAbilitato = false;

            ultimoProfilo = null;

            ambiente.SospendiAutomatico();

            ambiente.RegolaParametro(
                scena,
                parametro,
                valore);
        }

        // ==========================================
        // 9. COMUNICAZIONI DAL BLOCCO 4
        // ==========================================

        public void StatoAmbiente(
            Scena scena,
            IReadOnlyDictionary<Parametro, double> parametri)
        {
            if (!sessioneAttiva ||
                parametri == null ||
                !Enum.IsDefined(typeof(Scena), scena))
            {
                return;
            }

            if (ScenaDaRipristinare != scena)
            {
                return;
            }

            // Controllo dei quattro parametri condivisi
            foreach (Parametro p in
                Enum.GetValues(typeof(Parametro)))
            {
                if (!parametri.TryGetValue(p, out double v) ||
                    double.IsNaN(v) ||
                    double.IsInfinity(v) ||
                    v < 0 || v > 1)
                {
                    return;
                }
            }

            bool nuovaScena =
                scenaCorrente != scena ||
                scenaInCaricamento.HasValue;

            scenaCorrente = scena;
            scenaInCaricamento = null;

            parametriCorrenti.Clear();

            foreach (var elemento in parametri)
            {
                parametriCorrenti[elemento.Key] =
                    elemento.Value;
            }

            // Soltanto adesso la scena e' pronta
            // per ricevere i comandi automatici
            if (nuovaScena)
            {
                ultimoProfilo = null;

                ApplicaProfiloAutomatico();
            }
        }

        public void ModificaApplicata(
            long tempoUnixMs,
            Scena scena,
            Parametro parametro,
            double prima,
            double dopo,
            Origine origine,
            string motivo,
            Esito esito,
            PacchettoAI indicatori)
        {
            if (!sessioneAttiva ||
                scenaCorrente != scena)
                return;

            if (Enum.IsDefined(typeof(Parametro), parametro) &&
                !double.IsNaN(dopo) &&
                !double.IsInfinity(dopo) &&
                dopo >= 0 && dopo <= 1)
            {
                parametriCorrenti[parametro] = dopo;
            }

            // Il salvataggio nel registro
            // e' responsabilita' del Blocco 3
        }

        // ==========================================
        // 10. COPIA DEGLI INDICATORI AI
        // ==========================================

        private static PacchettoAI CopiaPacchetto(
            PacchettoAI p)
        {
            if (p == null)
                return null;

            return new PacchettoAI
            {
                schema_version = p.schema_version,
                sequence_id = p.sequence_id,

                capture_timestamp_unix_ms =
                    p.capture_timestamp_unix_ms,

                sent_timestamp_unix_ms =
                    p.sent_timestamp_unix_ms,

                tracking_valid = p.tracking_valid,
                metrics_valid = p.metrics_valid,

                quality_flag = p.quality_flag,

                dominant_expression =
                    p.dominant_expression,

                valence = p.valence,
                arousal = p.arousal,

                altered_state_score =
                    p.altered_state_score,

                max_model_probability =
                    p.max_model_probability
            };
        }
    }
}
