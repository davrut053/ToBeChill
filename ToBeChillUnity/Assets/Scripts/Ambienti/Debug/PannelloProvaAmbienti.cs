using System;
using System.Collections.Generic;
using System.Linq;
using ToBeChill.Contracts;
using UnityEngine;

namespace ToBeChill.Ambienti.Prove
{
    /// <summary>
    /// Pannello di prova del blocco 4 (IMGUI, solo sviluppo). Fa le veci del blocco 2:
    /// entra nelle stanze, applica profili, sospende, regola i parametri e mostra
    /// gli eventi ModificaApplicata / StatoAmbiente. F1 mostra/nasconde.
    /// </summary>
    public sealed class PannelloProvaAmbienti : MonoBehaviour, IEventiAmbiente
    {
        [SerializeField] ControllerAmbiente controller;
        [SerializeField, Range(5f, 10f)] float durataSec = 6f;
        [SerializeField] bool visibile = true;
        [SerializeField] KeyCode tastoMostra = KeyCode.F1;

        static readonly Parametro[] Parametri = (Parametro[])Enum.GetValues(typeof(Parametro));
        static readonly Scena[] Scene = (Scena[])Enum.GetValues(typeof(Scena));

        readonly List<string> registro = new List<string>();
        readonly float[] slider = { 1f, 1f, 1f, 1f };
        Dictionary<Parametro, double> ultimoStato = new Dictionary<Parametro, double>();
        string esclusiTesto = "";
        Vector2 scroll;

        void Start()
        {
            if (!controller) controller = FindAnyObjectByType<ControllerAmbiente>();
            if (!controller) { Debug.LogError("[Prova] Nessun ControllerAmbiente in scena", this); enabled = false; return; }
            controller.Registra(this);
        }

        void OnDestroy()
        {
            if (controller) controller.Rimuovi(this);
        }

        // ------------------------------------------------------- IEventiAmbiente

        public void StatoAmbiente(Scena scena, IReadOnlyDictionary<Parametro, double> parametri)
        {
            ultimoStato = parametri.ToDictionary(kv => kv.Key, kv => kv.Value);
            for (int i = 0; i < Parametri.Length; i++)
                if (ultimoStato.TryGetValue(Parametri[i], out var v)) slider[i] = (float)v;
            Aggiungi($"Stato {scena}: " + string.Join("  ", ultimoStato.Select(kv => $"{kv.Key}={kv.Value:0.000}")));
        }

        public void ModificaApplicata(long tempoUnixMs, Scena scena, Parametro parametro, double prima, double dopo,
            Origine origine, string motivo, Esito esito, PacchettoAI indicatori)
        {
            var ora = DateTimeOffset.FromUnixTimeMilliseconds(tempoUnixMs).ToLocalTime();
            string vas = indicatori == null ? "V/A/S null"
                : $"V={indicatori.valence:0.00} A={indicatori.arousal:0.00} S={indicatori.altered_state_score:0.00}";
            Aggiungi($"{ora:HH:mm:ss.fff} {scena}.{parametro} {prima:0.000}→{dopo:0.000} {origine} {motivo} {esito} ({vas})");
        }

        void Aggiungi(string riga)
        {
            Debug.Log("[Prova] " + riga);
            registro.Insert(0, riga);
            if (registro.Count > 30) registro.RemoveAt(registro.Count - 1);
        }

        // ------------------------------------------------------------------ GUI

        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == tastoMostra) { visibile = !visibile; e.Use(); }
            if (!visibile || !controller) return;

            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20), GUI.skin.box);
            GUILayout.Label($"<b>Prova ambienti</b>  scena: {controller.ScenaCorrente?.ToString() ?? "-"}" +
                            $"  caricamento: {controller.InCaricamento}  transizione: {controller.Motore.TransizioneInCorso}",
                            new GUIStyle(GUI.skin.label) { richText = true });

            GUILayout.BeginHorizontal();
            foreach (var s in Scene)
                if (GUILayout.Button(s.ToString())) controller.EntraScena(s);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Durata {durataSec:0.0} s", GUILayout.Width(90));
            durataSec = GUILayout.HorizontalSlider(durataSec, 5f, 10f, GUILayout.Width(120));
            if (GUILayout.Button("Profilo moderato")) InviaProfilo(Profilo.moderato, 0.40);
            if (GUILayout.Button("Profilo minimo")) InviaProfilo(Profilo.minimo, 0.98);
            if (GUILayout.Button("Sospendi")) controller.SospendiAutomatico();
            GUILayout.EndHorizontal();

            for (int i = 0; i < Parametri.Length; i++)
            {
                GUILayout.BeginHorizontal();
                double reale = controller.Motore.Valore(Parametri[i]);
                GUILayout.Label($"{Parametri[i]} ({reale:0.000})", GUILayout.Width(200));
                slider[i] = GUILayout.HorizontalSlider(slider[i], 0f, 1f, GUILayout.Width(200));
                GUILayout.Label(slider[i].ToString("0.00"), GUILayout.Width(40));
                if (GUILayout.Button("Applica") && controller.ScenaCorrente.HasValue)
                    controller.RegolaParametro(controller.ScenaCorrente.Value, Parametri[i], Math.Round(slider[i], 2));
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Sensibilità visuale ({GuardaIntorno.SensibilitaUtente:0.00})", GUILayout.Width(200));
            float sens = GUILayout.HorizontalSlider(GuardaIntorno.SensibilitaUtente,
                GuardaIntorno.SensibilitaMin, GuardaIntorno.SensibilitaMax, GUILayout.Width(200));
            if (!Mathf.Approximately(sens, GuardaIntorno.SensibilitaUtente)) GuardaIntorno.ImpostaSensibilita(sens);
            if (GUILayout.Button("Normale")) GuardaIntorno.ImpostaSensibilita(1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Esclusi (virgole):", GUILayout.Width(110));
            esclusiTesto = GUILayout.TextField(esclusiTesto, GUILayout.Width(300));
            if (GUILayout.Button("Invia"))
                controller.Esclusioni(esclusiTesto.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
            GUILayout.EndHorizontal();
            GUILayout.Label("Catalogo: " + string.Join(", ", CatalogoStimoli.Tutti));

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var r in registro) GUILayout.Label(r);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void InviaProfilo(Profilo profilo, double s)
        {
            if (!controller.ScenaCorrente.HasValue) return;
            // Pacchetto sintetico come in casi.json (V=-0.7, A=0.7 per il minimo).
            long ora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            double a = Math.Sqrt(s / 2.0);
            var p = new PacchettoAI
            {
                schema_version = "1.1", sequence_id = 1,
                capture_timestamp_unix_ms = ora, sent_timestamp_unix_ms = ora,
                tracking_valid = true, metrics_valid = true, quality_flag = "ok",
                valence = -a, arousal = a, altered_state_score = s,
                dominant_expression = "anger", max_model_probability = 1.0
            };
            controller.ApplicaProfilo(controller.ScenaCorrente.Value, profilo, durataSec, p);
        }
    }
}
