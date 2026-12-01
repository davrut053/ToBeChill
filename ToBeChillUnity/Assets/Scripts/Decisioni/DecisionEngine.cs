
using System;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    // Possibili risultati della valutazione
    public enum Fascia
    {
        Invalida,
        Bassa,
        Moderata,
        Alta,
        NonAzionabile
    }

    public class DecisionEngine
    {
        // Soglie decisionali
        private const double SogliaModerata = 0.25;
        private const double SogliaAlta = 0.55;

        // Classificazione del pacchetto AI
        public Fascia Classifica(PacchettoAI pacchetto)
        {
            // 1. Controllo della disponibilità dei dati
            if (pacchetto == null ||
                !pacchetto.tracking_valid ||
                !pacchetto.metrics_valid ||
                !pacchetto.valence.HasValue ||
                !pacchetto.arousal.HasValue ||
                !pacchetto.altered_state_score.HasValue)
            {
                return Fascia.Invalida;
            }

            // 2. Estrazione degli indicatori
            double V = pacchetto.valence.Value;
            double A = pacchetto.arousal.Value;
            double S = pacchetto.altered_state_score.Value;

            // 3. Fascia bassa
            if (S < SogliaModerata)
            {
                return Fascia.Bassa;
            }

            // 4. Fascia moderata
            if (S < SogliaAlta)
            {
                return Fascia.Moderata;
            }

            // 5. Fascia alta
            if (S >= SogliaAlta && V < 0 && A > 0)
            {
                return Fascia.Alta;
            }

            return Fascia.NonAzionabile;
        }

        // Individuazione del profilo ambientale
        public Profilo? SelezionaProfilo(Fascia fascia)
        {
            switch (fascia)
            {
                case Fascia.Alta:
                    return Profilo.minimo;

                case Fascia.Moderata:
                    return Profilo.moderato;

                default:
                    return null;
            }
        }

        // Individuazione della stanza da suggerire
        public Scena? SelezionaProposta(Fascia fascia)
        {
            if (fascia == Fascia.Alta)
            {
                return Scena.foresta;
            }

            return null;
        }
    }
}
