using System;
using System.Collections.Generic;
using UnityEngine;
using ToBeChill.Contracts;

namespace ToBeChill.Interfaccia.Session
{
    /// <summary>
    /// Doppio di prova di IAmbiente, da usare finché il blocco 4 non è in main.
    /// Non carica scene: registra i comandi in Console e risponde come farebbe il controller degli
    /// ambienti (StatoAmbiente dopo il caricamento, transizione lineare dei profili, interruzione con
    /// SospendiAutomatico, un ModificaApplicata per ogni parametro effettivamente variato).
    /// All'integrazione si sostituisce con ControllerAmbiente del blocco 4 nel campo "Gestore Ambiente"
    /// di DecisionUnityAdapter e di SessioneUtente.
    /// </summary>
    public class AmbienteFittizio : MonoBehaviour, IAmbiente, ISottoscrizioniAmbiente
    {
        [SerializeField, Range(0f, 1f)] private float valoreIniziale = 0.7f;

        private static readonly Parametro[] Parametri =
            (Parametro[])Enum.GetValues(typeof(Parametro));

        private readonly Dictionary<Parametro, double> valori = new Dictionary<Parametro, double>();
        private readonly List<IEventiAmbiente> ascoltatori = new List<IEventiAmbiente>();

        private Scena? scenaCorrente;
        private Scena? scenaDaCaricare;

        // Transizione automatica in corso
        private bool inTransizione;
        private float tempoTransizione, durataTransizione;
        private Profilo profiloInCorso;
        private PacchettoAI indicatoriTransizione;
        private readonly Dictionary<Parametro, double> partenza = new Dictionary<Parametro, double>();
        private readonly Dictionary<Parametro, double> arrivo = new Dictionary<Parametro, double>();

        /// <summary>Stessa firma di ControllerAmbiente (blocco 4): i blocchi 2 e 3 si iscrivono qui.</summary>
        public void Registra(IEventiAmbiente ascoltatore)
        {
            if (ascoltatore != null && !ascoltatori.Contains(ascoltatore)) ascoltatori.Add(ascoltatore);
        }

        public void Rimuovi(IEventiAmbiente ascoltatore) => ascoltatori.Remove(ascoltatore);

        // ---------- IAmbiente ----------

        public void Esclusioni(string[] stimoliEsclusi) =>
            Debug.Log($"[AmbienteFittizio] Esclusioni: [{string.Join(", ", stimoliEsclusi ?? Array.Empty<string>())}]");

        public void EntraScena(Scena scena)
        {
            Debug.Log($"[AmbienteFittizio] EntraScena({scena})");
            if (scenaCorrente == scena)
            {
                InviaStato();
                return;
            }

            EsciScena();
            scenaDaCaricare = scena; // "caricamento" completato al prossimo frame
        }

        public void EsciScena()
        {
            if (inTransizione) ChiudiTransizione(Esito.interrotta, emettiStato: false);
            scenaCorrente = null;
            scenaDaCaricare = null;
            valori.Clear();
        }

        public void ApplicaProfilo(Scena scena, Profilo profilo, double durataSec, PacchettoAI indicatori)
        {
            if (scenaCorrente != scena) return;
            Debug.Log($"[AmbienteFittizio] ApplicaProfilo({scena}, {profilo}, {durataSec:F1}s)");

            double obiettivo = profilo == Profilo.minimo ? 0.2 : 0.45;
            partenza.Clear();
            arrivo.Clear();
            foreach (var p in Parametri)
            {
                partenza[p] = valori[p];
                arrivo[p] = Math.Min(valori[p], obiettivo); // un profilo riduce, non aumenta, gli stimoli
            }

            profiloInCorso = profilo;
            indicatoriTransizione = indicatori;
            durataTransizione = Mathf.Max(0.01f, (float)durataSec);
            tempoTransizione = 0f;
            inTransizione = true;
        }

        public void RegolaParametro(Scena scena, Parametro parametro, double valore)
        {
            if (scenaCorrente != scena) return;
            double prima = valori[parametro];
            valori[parametro] = valore;
            Debug.Log($"[AmbienteFittizio] RegolaParametro({scena}, {parametro}, {valore:F2})");

            if (Math.Abs(prima - valore) > 1e-9)
                Notifica(scena, parametro, prima, valore, Origine.manuale, "regolazione_manuale", Esito.completata, null);
            InviaStato();
        }

        public void SospendiAutomatico()
        {
            if (!inTransizione) return;
            Debug.Log("[AmbienteFittizio] SospendiAutomatico: valori congelati a metà transizione.");
            ChiudiTransizione(Esito.interrotta);
        }

        // ---------------------------------------------------------------------

        private void Update()
        {
            if (scenaDaCaricare.HasValue)
            {
                scenaCorrente = scenaDaCaricare;
                scenaDaCaricare = null;
                foreach (var p in Parametri) valori[p] = valoreIniziale;
                InviaStato();
            }

            if (!inTransizione) return;
            tempoTransizione += Time.deltaTime;
            float k = Mathf.Clamp01(tempoTransizione / durataTransizione);
            foreach (var p in Parametri) valori[p] = partenza[p] + (arrivo[p] - partenza[p]) * k;
            if (k >= 1f) ChiudiTransizione(Esito.completata);
        }

        private void ChiudiTransizione(Esito esito, bool emettiStato = true)
        {
            inTransizione = false;
            string motivo = "profilo_" + profiloInCorso;
            foreach (var p in Parametri)
                if (Math.Abs(partenza[p] - valori[p]) > 1e-9)
                    Notifica(scenaCorrente.Value, p, partenza[p], valori[p], Origine.automatica, motivo, esito, indicatoriTransizione);
            if (emettiStato) InviaStato();
        }

        private void Notifica(Scena scena, Parametro p, double prima, double dopo, Origine origine,
            string motivo, Esito esito, PacchettoAI indicatori)
        {
            long ora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            foreach (var a in ascoltatori.ToArray())
                a.ModificaApplicata(ora, scena, p, prima, dopo, origine, motivo, esito, indicatori);
        }

        private void InviaStato()
        {
            if (!scenaCorrente.HasValue) return;
            // Copia dei valori, mai riferimenti interni (contratto IEventiAmbiente)
            foreach (var a in ascoltatori.ToArray())
                a.StatoAmbiente(scenaCorrente.Value, new Dictionary<Parametro, double>(valori));
        }
    }
}
