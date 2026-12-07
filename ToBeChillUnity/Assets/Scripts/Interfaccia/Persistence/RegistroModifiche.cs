using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.Persistence
{
    /// <summary>
    /// Registro delle modifiche applicate all'ambiente (piano: "Il blocco 3 registra momento UTC, scena,
    /// parametro, valori, origine, motivo, esito e V/A/S").
    /// Riceve ModificaApplicata dall'ambiente (iscritto da SessioneUtente) e aggiunge una riga a un file CSV
    /// sul PC. Registra l'effetto reale, anche quando una transizione viene interrotta (esito "interrotta").
    /// </summary>
    public class RegistroModifiche : MonoBehaviour, IEventiAmbiente
    {
        [SerializeField] private SessioneUtente sessione;
        [SerializeField] private string nomeFile = "registro_modifiche.csv";

        private const string Intestazione =
            "sessione,utente,tempo_utc,tempo_unix_ms,scena,parametro,prima,dopo,origine,motivo,esito," +
            "valence,arousal,altered_state_score";

        public string PercorsoFile => Path.Combine(Application.persistentDataPath, nomeFile);

        /// <summary>Righe scritte in questa esecuzione (utile per il pannello di prova e i test).</summary>
        public int RigheScritte { get; private set; }

        // ---------- IEventiAmbiente ----------

        public void StatoAmbiente(Scena scena, IReadOnlyDictionary<Parametro, double> parametri)
        {
            // Non serve al registro: conta solo ciò che è cambiato davvero.
        }

        public void ModificaApplicata(long tempoUnixMs, Scena scena, Parametro parametro, double prima, double dopo,
            Origine origine, string motivo, Esito esito, PacchettoAI indicatori)
        {
            if (sessione == null || !sessione.Attiva) return; // fuori sessione non si registra nulla

            string riga = string.Join(",",
                Campo(sessione.IdSessione),
                Campo(sessione.Profilo?.nomeUtente),
                DateTimeOffset.FromUnixTimeMilliseconds(tempoUnixMs).UtcDateTime.ToString("o", CultureInfo.InvariantCulture),
                tempoUnixMs.ToString(CultureInfo.InvariantCulture),
                scena.ToString(),
                parametro.ToString(),
                Numero(prima),
                Numero(dopo),
                origine.ToString(),
                Campo(motivo),
                esito.ToString(),
                // Per un intervento manuale senza segnale gli indicatori sono null (contratto)
                Numero(indicatori?.valence),
                Numero(indicatori?.arousal),
                Numero(indicatori?.altered_state_score));

            try
            {
                bool nuovo = !File.Exists(PercorsoFile);
                using (var w = new StreamWriter(PercorsoFile, append: true, new UTF8Encoding(false)))
                {
                    if (nuovo) w.WriteLine(Intestazione);
                    w.WriteLine(riga);
                }
                RigheScritte++;
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[Registro] Impossibile scrivere {PercorsoFile}: {e.Message}");
            }
        }

        // ---------------------------------------------------------------------

        /// <summary>Numeri con il punto decimale, indipendentemente dalla lingua di Windows.</summary>
        private static string Numero(double? valore) =>
            valore.HasValue ? valore.Value.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty;

        /// <summary>Testo sicuro per CSV: tra virgolette se contiene virgole, virgolette o a capo.</summary>
        private static string Campo(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return string.Empty;
            bool speciale = testo.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            return speciale ? "\"" + testo.Replace("\"", "\"\"") + "\"" : testo;
        }
    }
}
