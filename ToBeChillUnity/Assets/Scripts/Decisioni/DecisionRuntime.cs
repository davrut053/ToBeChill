
using System;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    public sealed class DecisionRuntime : IDisposable
    {
        private readonly UdpReceiver receiver =
            new UdpReceiver();

        private readonly DecisionController controller;

        private bool sessioneAttiva;

        // Accesso al controller per i Blocchi 3 e 4
        public DecisionController Controller => controller;

        public string UltimoErrore => receiver.LastError;

        public DecisionRuntime(
            INotificheUI ui,
            IAmbiente ambiente)
        {
            controller =
                new DecisionController(ui, ambiente);
        }

        // Avvio della sessione
        public void IniziaSessione(
            bool consenso,
            int porta = 5055)
        {
            if (sessioneAttiva)
                return;

            controller.IniziaSessione(
                consenso,
                receiver.TempoMs);

            try
            {
                // Il listener parte soltanto con il consenso
                if (consenso)
                {
                    receiver.Start(porta);
                }

                sessioneAttiva = true;
            }
            catch
            {
                receiver.Stop();
                controller.FineSessione();
                throw;
            }
        }

        // Aggiornamento continuo sul thread principale
        public void Aggiorna()
        {
            if (!sessioneAttiva)
                return;

            long tempoCorrente = receiver.TempoMs;

            // Watchdog anche in assenza di pacchetti
            controller.Aggiorna(tempoCorrente);

            if (!receiver.TryTakeLatest(
                out CampioneRicevuto valido,
                out CampioneRicevuto invalido,
                out bool fasciaCambiata))
            {
                return;
            }

            tempoCorrente = receiver.TempoMs;

            // Prima vengono gestite le invalidita'
            if (invalido != null)
            {
                Elabora(invalido, tempoCorrente);
            }

            // Un cambio di fascia puo' essere avvenuto anche in un
            // campione che non e' piu' presente nella coda.
            if (fasciaCambiata)
                controller.InterrompiPersistenzaFascia();

            // Successivamente il campione valido piu' recente
            if (valido != null)
            {
                Elabora(valido, tempoCorrente);
            }
        }

        private void Elabora(
            CampioneRicevuto campione,
            long tempoCorrente)
        {
            PacchettoAI pacchetto = campione.Pacchetto;

            long timestampRiferimento =
                pacchetto.capture_timestamp_unix_ms ??
                pacchetto.sent_timestamp_unix_ms;

            // Tempo trascorso tra acquisizione e ricezione
            long latenzaRicezione =
                campione.TimestampRicezione -
                timestampRiferimento;

            // Tempo trascorso nella coda
            long ritardoCoda = Math.Max(
                0,
                tempoCorrente - campione.TempoMonotono);

            long etaTotale =
                latenzaRicezione + ritardoCoda;

            // Scarta i campioni validi ormai scaduti
            if (pacchetto.metrics_valid &&
                etaTotale > 500)
            {
                return;
            }

            // Il pacchetto e' gia' stato validato dal receiver
            controller.ElaboraPacchetto(
                pacchetto,
                tempoCorrente,
                etaTotale);
        }

        // Chiusura della sessione
        public void FineSessione()
        {
            if (!sessioneAttiva)
                return;

            sessioneAttiva = false;

            receiver.Stop();
            controller.FineSessione();
        }

        public void Dispose()
        {
            FineSessione();
        }
    }
}
