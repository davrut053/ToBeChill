using System;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    public sealed class SignalMonitor
    {
        private readonly long persistenzaMs;
        private readonly long timeoutMs;

        private readonly DecisionEngine engine =
            new DecisionEngine();

        private long scadenza;
        private long? inizioStabilita;
        private long? inizioFascia;
        private long? ultimoFrame;

        public Segnale Stato { get; private set; }
            = Segnale.disabilitato;

        public Fascia? FasciaCorrente { get; private set; }

        public Fascia? FasciaPersistente { get; private set; }

        // Notifica ogni cambiamento dello stato del segnale
        public event Action<Segnale, string> StatoCambiato;

        public SignalMonitor(
            long persistenzaMs = 1000,
            long timeoutMs = 500)
        {
            if (persistenzaMs <= 0 || timeoutMs <= 0)
                throw new ArgumentOutOfRangeException();

            this.persistenzaMs = persistenzaMs;
            this.timeoutMs = timeoutMs;
        }

        // Avvio del monitor dopo il consenso
        public void Avvia(long tempoMs)
        {
            AzzeraPersistenza();

            ultimoFrame = null;
            scadenza = tempoMs + timeoutMs;

            CambiaStato(Segnale.attesa, "attesa_dati");
        }

        // Elaborazione di un pacchetto gia' validato
        public bool Osserva(
            PacchettoAI pacchetto,
            long tempoMs,
            long etaFrameMs)
        {
            if (Stato == Segnale.disabilitato ||
                pacchetto == null)
                return false;

            // Verifica che il segnale precedente
            // non sia gia' scaduto
            Aggiorna(tempoMs);

            // Perdita del volto o metriche invalide
            if (!pacchetto.tracking_valid ||
                !pacchetto.metrics_valid)
            {
                if (pacchetto.capture_timestamp_unix_ms.HasValue &&
                    (!ultimoFrame.HasValue ||
                     pacchetto.capture_timestamp_unix_ms.Value >
                     ultimoFrame.Value))
                {
                    ultimoFrame =
                        pacchetto.capture_timestamp_unix_ms.Value;
                }

                PerdiSegnale(pacchetto.quality_flag);
                return false;
            }

            if (!pacchetto.capture_timestamp_unix_ms.HasValue)
                return false;

            if (etaFrameMs < 0 || etaFrameMs > timeoutMs)
                return false;

            long timestampFrame =
                pacchetto.capture_timestamp_unix_ms.Value;

            // I frame ripetuti o precedenti non
            // aggiornano il timer
            if (ultimoFrame.HasValue &&
                timestampFrame <= ultimoFrame.Value)
                return false;

            ultimoFrame = timestampFrame;

            // Considera anche l'eta' del frame alla ricezione
            scadenza = tempoMs + timeoutMs - etaFrameMs;

            Fascia nuovaFascia =
                engine.Classifica(pacchetto);

            if (nuovaFascia == Fascia.Invalida)
            {
                PerdiSegnale("invalid_metrics");
                return false;
            }

            // Inizio della finestra di stabilita'
            if (!inizioStabilita.HasValue)
                inizioStabilita = timestampFrame;

            // Una variazione di fascia azzera
            // soltanto la persistenza della fascia
            if (FasciaCorrente != nuovaFascia)
            {
                FasciaCorrente = nuovaFascia;
                inizioFascia = timestampFrame;
                FasciaPersistente = null;
            }

            bool segnaleStabile =
                timestampFrame - inizioStabilita.Value
                >= persistenzaMs;

            bool fasciaStabile =
                timestampFrame - inizioFascia.Value
                >= persistenzaMs;

            // Le due finestre temporali procedono
            // contemporaneamente
            FasciaPersistente =
                segnaleStabile && fasciaStabile
                ? (Fascia?)nuovaFascia
                : null;

            if (segnaleStabile)
                CambiaStato(Segnale.valido, "ok");
            else
                CambiaStato(Segnale.recupero, "stabilizzazione");

            return true;
        }

        // Interrompe solo la persistenza della fascia, non la
        // stabilita' del tracciamento di un segnale ancora valido.
        internal void InterrompiPersistenzaFascia()
        {
            inizioFascia = null;
            FasciaCorrente = null;
            FasciaPersistente = null;
        }

        // Watchdog: da richiamare continuamente,
        // anche quando non arrivano pacchetti UDP
        public void Aggiorna(long tempoMs)
        {
            if (Stato == Segnale.disabilitato ||
                Stato == Segnale.perso)
                return;

            if (tempoMs > scadenza)
                PerdiSegnale("timeout");
        }

        // Gestione della perdita del segnale
        private void PerdiSegnale(string causa)
        {
            AzzeraPersistenza();

            CambiaStato(Segnale.perso, causa);
        }

        private void AzzeraPersistenza()
        {
            inizioStabilita = null;
            inizioFascia = null;
            FasciaCorrente = null;
            FasciaPersistente = null;
        }

        private void CambiaStato(
            Segnale nuovoStato,
            string causa)
        {
            if (Stato == nuovoStato)
                return;

            Stato = nuovoStato;

            StatoCambiato?.Invoke(Stato, causa);
        }

        // Chiusura della sessione di ricezione
        public void Disabilita()
        {
            AzzeraPersistenza();

            ultimoFrame = null;
            scadenza = 0;

            CambiaStato(
                Segnale.disabilitato,
                "disabilitato");
        }
    }
}
