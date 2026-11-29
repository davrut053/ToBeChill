using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToBeChill.Ambienti.Prove
{
    /// <summary>
    /// Misura gli FPS (obiettivo 60) e salva un CSV per la relazione:
    /// %USERPROFILE%\AppData\LocalLow\[Company]\[Prodotto]\fps_*.csv
    /// Riepilogo finale (medio, minimo, 1% low) stampato alla chiusura.
    /// </summary>
    public sealed class MisuratoreFPS : MonoBehaviour
    {
        [SerializeField] float finestraSec = 1f;
        [SerializeField] bool mostraAVideo = true;
        [SerializeField] bool salvaCsv = true;

        readonly List<float> tempiFrameMs = new List<float>();
        StreamWriter csv;
        float accumulo, maxDtFinestra, fpsCorrente, inizio;
        int frame;

        void Start()
        {
            inizio = Time.realtimeSinceStartup;
            if (!salvaCsv) return;
            string percorso = Path.Combine(Application.persistentDataPath, $"fps_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            csv = new StreamWriter(percorso);
            csv.WriteLine("tempo_s,scena,fps_medio,frame_peggiore_ms");
            Debug.Log("[FPS] CSV: " + percorso);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            accumulo += dt;
            frame++;
            if (dt > maxDtFinestra) maxDtFinestra = dt;
            if (tempiFrameMs.Count < 200000) tempiFrameMs.Add(dt * 1000f);

            if (accumulo < finestraSec) return;
            fpsCorrente = frame / accumulo;
            csv?.WriteLine(FormattableString.Invariant(
                $"{Time.realtimeSinceStartup - inizio:0.0},{SceneManager.GetActiveScene().name},{fpsCorrente:0.0},{maxDtFinestra * 1000f:0.0}"));
            accumulo = 0f; frame = 0; maxDtFinestra = 0f;
        }

        void OnGUI()
        {
            if (!mostraAVideo) return;
            GUI.Label(new Rect(Screen.width - 130, 10, 120, 24), $"FPS {fpsCorrente:0}");
        }

        void OnDestroy()
        {
            if (tempiFrameMs.Count > 0)
            {
                var ordinati = new List<float>(tempiFrameMs);
                ordinati.Sort();
                double somma = 0; foreach (var t in ordinati) somma += t;
                float medio = (float)(1000.0 / (somma / ordinati.Count));
                float peggiore = 1000f / ordinati[ordinati.Count - 1];
                float low1 = 1000f / ordinati[Mathf.Clamp((int)(ordinati.Count * 0.99f), 0, ordinati.Count - 1)];
                string riepilogo = $"FPS medio {medio:0.0} · minimo {peggiore:0.0} · 1% low {low1:0.0} · frame {ordinati.Count}";
                Debug.Log("[FPS] " + riepilogo);
                csv?.WriteLine("# " + riepilogo);
            }
            csv?.Dispose();
            csv = null;
        }
    }
}
