using ToBeChill.Contracts;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Etichette mostrate all'utente. Gli identificatori condivisi (enum, cause, motivi)
    /// restano quelli dei contratti; qui c'è solo la traduzione per la GUI.
    /// </summary>
    public static class TestiUI
    {
        public static string NomeScena(Scena scena)
        {
            switch (scena)
            {
                case Scena.foresta: return "Foresta";
                case Scena.giardino_zen: return "Giardino zen";
                case Scena.cielo_stellato: return "Cielo stellato";
                case Scena.prato_alba: return "Prato all'alba";
                default: return scena.ToString();
            }
        }

        public static string NomeParametro(Parametro parametro)
        {
            switch (parametro)
            {
                case Parametro.luminosita: return "Luminosità";
                case Parametro.saturazione: return "Intensità dei colori";
                case Parametro.volume_secondario: return "Suoni di sottofondo";
                case Parametro.velocita_animazioni: return "Velocità dei movimenti";
                default: return parametro.ToString();
            }
        }

        public static string StatoSegnale(Segnale stato, string causa)
        {
            switch (stato)
            {
                case Segnale.disabilitato: return "Webcam spenta";
                case Segnale.attesa: return "In attesa della webcam...";
                case Segnale.recupero: return "Segnale in stabilizzazione";
                case Segnale.valido: return "Segnale attivo";
                case Segnale.perso: return "Segnale perso: " + CausaPerdita(causa);
                default: return stato.ToString();
            }
        }

        private static string CausaPerdita(string causa)
        {
            switch (causa)
            {
                case "face_missing": return "volto non inquadrato";
                case "multiple_faces": return "più volti inquadrati";
                case "low_quality": return "immagine poco chiara";
                case "invalid_metrics": return "dati non validi";
                case "frame_unavailable": return "webcam non disponibile";
                case "stale": return "fotogrammi non aggiornati";   // Python: nessun frame nuovo analizzato
                case "timeout": return "nessun dato valido ricevuto"; // Unity: niente di valido in 500 ms
                default: return "controlla la webcam";
            }
        }

        public static string MotivoProposta(string motivo)
        {
            switch (motivo)
            {
                case "alta_persistente":
                    return "Sembra un momento intenso. Un ambiente tranquillo può aiutarti a rallentare.";
                case "ipoalta_persistente":
                    return "Sembra un momento un po' giù di energia. Un ambiente luminoso e sereno può aiutarti a ripartire con calma.";
                default:
                    return "Potrebbe aiutarti a rilassarti.";
            }
        }
    }
}
