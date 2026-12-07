using System.Globalization;
using System.IO;
using System.Text;

namespace ToBeChill.Interfaccia.Persistence
{
    /// <summary>
    /// Piccole utilità per i file CSV del blocco 3 (registro delle modifiche, feedback).
    /// Numeri sempre con il punto decimale e testi protetti da virgolette quando serve,
    /// così i file si leggono allo stesso modo su ogni PC.
    /// </summary>
    public static class Csv
    {
        /// <summary>Aggiunge una riga al file; se il file non esiste scrive prima l'intestazione.</summary>
        public static void AggiungiRiga(string percorso, string intestazione, string riga)
        {
            bool nuovo = !File.Exists(percorso);
            using (var w = new StreamWriter(percorso, true, new UTF8Encoding(false)))
            {
                if (nuovo) w.WriteLine(intestazione);
                w.WriteLine(riga);
            }
        }

        /// <summary>Numero con il punto decimale; vuoto se assente.</summary>
        public static string Numero(double? valore) =>
            valore.HasValue ? valore.Value.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty;

        /// <summary>Testo sicuro: tra virgolette se contiene virgole, virgolette o a capo.</summary>
        public static string Campo(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return string.Empty;
            bool speciale = testo.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            return speciale ? "\"" + testo.Replace("\"", "\"\"") + "\"" : testo;
        }
    }
}
