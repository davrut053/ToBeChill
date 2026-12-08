using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace ToBeChill.Interfaccia.Persistence
{
    /// <summary>
    /// Risposte del feedback di fine sessione, salvate in feedback.csv accanto al registro.
    /// Tutte le risposte sono facoltative: un campo vuoto significa "non risposto".
    /// </summary>
    public static class ArchivioFeedback
    {
        public const string NomeFile = "feedback.csv";

        private const string Intestazione =
            "sessione,utente,tempo_utc,umore,umore_testo,webcam_usata,utilita_automatismi,commento";

        public static string PercorsoFile => Path.Combine(Application.persistentDataPath, NomeFile);

        /// <param name="umore">Da -2 (molto peggio) a +2 (molto meglio) rispetto a inizio sessione; null = non risposto.</param>
        /// <param name="utilitaAutomatismi">"si", "in_parte", "no", "non_notati"; null = non risposto o webcam non usata.</param>
        public static void Salva(string idSessione, string utente, int? umore, bool webcamUsata,
            string utilitaAutomatismi, string commento)
        {
            string riga = string.Join(",",
                Csv.Campo(idSessione),
                Csv.Campo(utente),
                DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                umore.HasValue ? umore.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                Csv.Campo(TestoUmore(umore)),
                webcamUsata ? "si" : "no",
                Csv.Campo(utilitaAutomatismi),
                Csv.Campo(commento?.Trim()));

            try
            {
                Csv.AggiungiRiga(PercorsoFile, Intestazione, riga);
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[Feedback] Impossibile scrivere {PercorsoFile}: {e.Message}");
            }
        }

        public static string TestoUmore(int? umore)
        {
            switch (umore)
            {
                case -2: return "molto peggio";
                case -1: return "peggio";
                case 0: return "come prima";
                case 1: return "meglio";
                case 2: return "molto meglio";
                default: return null;
            }
        }
    }
}
