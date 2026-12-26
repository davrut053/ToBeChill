using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ToBeChill.Contracts;

namespace ToBeChill.Interfaccia.Persistence
{
    [Serializable]
    public class ProfiloUtente
    {
        public string nomeUtente;
        public Scena[] sceneEscluse = new Scena[0];
        public string[] stimoliEsclusi = new string[0];

        // Ticks UTC dell'ultimo accesso (0 = mai registrato, es. profili creati prima di questo campo)
        public long ultimoAccessoTicks;

        // Velocità della visuale nelle stanze scelta da questo utente (1 = normale).
        // I profili salvati prima di questo campo partono da 1.
        public float sensibilitaVisuale = 1f;
    }

    [Serializable]
    internal class ArchivioProfili
    {
        public List<ProfiloUtente> profili = new List<ProfiloUtente>();
    }

    public static class LocalProfileStore
    {
        private static string PercorsoFile =>
            Path.Combine(Application.persistentDataPath, "profili_tobechill.json");

        public static ProfiloUtente CaricaOCrea(string nomeUtente, out bool nuovoCreato)
        {
            var archivio = CaricaArchivio();
            var profilo = Trova(archivio, nomeUtente);

            nuovoCreato = profilo == null;
            if (nuovoCreato)
            {
                profilo = new ProfiloUtente { nomeUtente = nomeUtente };
                archivio.profili.Add(profilo);
            }

            profilo.ultimoAccessoTicks = DateTime.UtcNow.Ticks;
            SalvaArchivio(archivio);
            return profilo;
        }

        public static bool Esiste(string nomeUtente)
        {
            if (string.IsNullOrWhiteSpace(nomeUtente)) return false;
            return Trova(CaricaArchivio(), nomeUtente.Trim()) != null;
        }

        /// <summary>Profili salvati, dal più recente al meno recente.</summary>
        public static List<ProfiloUtente> ElencaProfili()
        {
            var lista = new List<ProfiloUtente>(CaricaArchivio().profili);
            lista.Sort((a, b) => b.ultimoAccessoTicks.CompareTo(a.ultimoAccessoTicks));
            return lista;
        }

        public static void SalvaProfilo(ProfiloUtente profilo)
        {
            var archivio = CaricaArchivio();
            int indice = archivio.profili.FindIndex(
                p => string.Equals(p.nomeUtente, profilo.nomeUtente, StringComparison.OrdinalIgnoreCase));

            if (indice >= 0) archivio.profili[indice] = profilo;
            else archivio.profili.Add(profilo);

            SalvaArchivio(archivio);
        }

        private static ProfiloUtente Trova(ArchivioProfili archivio, string nomeUtente) =>
            archivio.profili.Find(
                p => string.Equals(p.nomeUtente, nomeUtente, StringComparison.OrdinalIgnoreCase));

        private static ArchivioProfili CaricaArchivio()
        {
            if (!File.Exists(PercorsoFile)) return new ArchivioProfili();
            string json = File.ReadAllText(PercorsoFile);
            var archivio = JsonUtility.FromJson<ArchivioProfili>(json) ?? new ArchivioProfili();
            foreach (var profilo in archivio.profili)
            {
                profilo.stimoliEsclusi = MigraEsclusioni(profilo.stimoliEsclusi);
                if (profilo.sensibilitaVisuale <= 0f) profilo.sensibilitaVisuale = 1f;
            }
            return archivio;
        }

        private static string[] MigraEsclusioni(string[] stimoliEsclusi)
        {
            var esclusi = new HashSet<string>(stimoliEsclusi ?? Array.Empty<string>());
            if (esclusi.Remove("audio_secondario")) esclusi.UnionWith(CatalogoStimoli.Suoni);
            if (esclusi.Remove("animazioni_rapide")) esclusi.UnionWith(CatalogoStimoli.Movimento);
            if (esclusi.Remove("luci_intense"))
            {
                esclusi.Add(CatalogoStimoli.Lucciole);
                esclusi.Add(CatalogoStimoli.StelleCadenti);
            }
            return Array.FindAll(CatalogoStimoli.Tutti, esclusi.Contains);
        }

        private static void SalvaArchivio(ArchivioProfili archivio)
        {
            string json = JsonUtility.ToJson(archivio, true);
            File.WriteAllText(PercorsoFile, json);
            Debug.Log($"[Persistence] Profili salvati in: {PercorsoFile}");
        }
    }
}
