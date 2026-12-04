using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using ToBeChill.Contracts;
using Debug = UnityEngine.Debug;

namespace ToBeChill.Interfaccia.Session
{
    /// <summary>
    /// Implementazione reale di IProcessoAI (contratto 3 -> 1).
    /// Avvia il processo Python del blocco 1 solo dopo il consenso espresso nella GUI e lo arresta
    /// a fine sessione con "STOP" su stdin (come verifica_blocco1.py), liberando la webcam.
    /// Se il processo non risponde entro il tempo previsto viene terminato.
    /// </summary>
    public class GestoreProcessoAI : MonoBehaviour, IProcessoAI
    {
        [Header("Editor (sviluppo)")]
        [Tooltip("Vuoto = .venv\\Scripts\\python.exe nella radice del repository se esiste, altrimenti 'python' dal PATH.")]
        [SerializeField] private string pythonEditor = "";
        [Tooltip("Script del blocco 1, relativo alla radice del repository.")]
        [SerializeField] private string scriptEditor = "test_ferplus.py";

        [Header("Build Windows (release)")]
        [Tooltip("Eseguibile AI impacchettato dal blocco 1, relativo alla cartella di ToBeChill.exe.")]
        [SerializeField] private string eseguibileBuild = "ai/ToBeChillAI.exe";

        [Header("Comportamento")]
        [SerializeField, Range(1f, 10f)] private float attesaArrestoSec = 4f;
        [Tooltip("Mostra in Console anche l'output normale di Python (1 riga al secondo).")]
        [SerializeField] private bool mostraOutputPython = false;

        /// <summary>Sul thread principale. atteso = true se l'arresto è stato chiesto da ArrestaAI.</summary>
        public event Action<int, bool> OnProcessoTerminato;

        public bool InEsecuzione => processo != null && !processo.HasExited;

        private Process processo;
        private bool arrestoRichiesto;
        private volatile bool terminatoInBackground;
        private int codiceUscita;

        public void AvviaAI(string host, int porta)
        {
            if (InEsecuzione)
            {
                Debug.LogWarning("[ProcessoAI] Già in esecuzione: richiesta di avvio ignorata.");
                return;
            }

            var info = CreaInfoAvvio(host, porta);
            Debug.Log($"[ProcessoAI] Avvio: {info.FileName} {info.Arguments}");

            arrestoRichiesto = false;
            terminatoInBackground = false;
            var nuovo = new Process { StartInfo = info, EnableRaisingEvents = true };
            processo = nuovo;
            processo.OutputDataReceived += (_, e) =>
            {
                if (mostraOutputPython && !string.IsNullOrEmpty(e.Data)) Debug.Log($"[AI] {e.Data}");
            };
            processo.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) Debug.LogWarning($"[AI] {e.Data}");
            };
            processo.Exited += (_, __) =>
            {
                try { codiceUscita = nuovo.ExitCode; } catch { codiceUscita = -1; }
                terminatoInBackground = true;
            };

            try
            {
                processo.Start(); // lancia un'eccezione se l'eseguibile non esiste
            }
            catch
            {
                processo.Dispose();
                processo = null;
                throw;
            }
            processo.BeginOutputReadLine();
            processo.BeginErrorReadLine();
        }

        public void ArrestaAI()
        {
            if (processo == null) return;
            arrestoRichiesto = true;

            try
            {
                if (!processo.HasExited)
                {
                    try
                    {
                        processo.StandardInput.WriteLine("STOP");
                        processo.StandardInput.Flush();
                    }
                    catch (Exception e) when (e is IOException || e is InvalidOperationException)
                    {
                        // stdin già chiuso: si passa alla terminazione forzata
                    }

                    if (!processo.WaitForExit((int)(attesaArrestoSec * 1000f)))
                    {
                        Debug.LogWarning("[ProcessoAI] Nessuna risposta a STOP: termino il processo.");
                        processo.Kill();
                        processo.WaitForExit(2000);
                    }
                }
                Debug.Log($"[ProcessoAI] Arrestato (codice {SafeExitCode()}). Webcam liberata.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ProcessoAI] Errore durante l'arresto: {e.Message}");
            }
            finally
            {
                processo.Dispose();
                processo = null;
                terminatoInBackground = false;
            }
        }

        private void Update()
        {
            // L'evento Exited arriva su un altro thread: lo inoltriamo sul thread principale.
            if (!terminatoInBackground || processo == null) return;
            terminatoInBackground = false;

            bool atteso = arrestoRichiesto;
            int codice = codiceUscita;
            if (!atteso) Debug.LogWarning($"[ProcessoAI] Il processo si è chiuso da solo (codice {codice}).");

            processo.Dispose();
            processo = null;
            OnProcessoTerminato?.Invoke(codice, atteso);
        }

        private void OnApplicationQuit() => ArrestaAI();
        private void OnDestroy() => ArrestaAI();

        // ---------------------------------------------------------------------

        private ProcessStartInfo CreaInfoAvvio(string host, int porta)
        {
            string argomentiAI = $"--unity --host {host} --port {porta}";
            ProcessStartInfo info;

#if UNITY_EDITOR
            string radice = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string python = string.IsNullOrWhiteSpace(pythonEditor) ? TrovaPython(radice) : pythonEditor;
            string script = Path.Combine(radice, scriptEditor);
            if (!File.Exists(script)) throw new FileNotFoundException($"Script AI non trovato: {script}");
            info = new ProcessStartInfo(python, $"\"{script}\" {argomentiAI}") { WorkingDirectory = radice };
#else
            string cartellaApp = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string eseguibile = Path.Combine(cartellaApp, eseguibileBuild);
            if (!File.Exists(eseguibile)) throw new FileNotFoundException($"Eseguibile AI non trovato: {eseguibile}");
            info = new ProcessStartInfo(eseguibile, argomentiAI) { WorkingDirectory = Path.GetDirectoryName(eseguibile) };
#endif
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardInput = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            info.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            return info;
        }

        private static string TrovaPython(string radice)
        {
            string venv = Path.Combine(radice, ".venv", "Scripts", "python.exe");
            return File.Exists(venv) ? venv : "python";
        }

        private int SafeExitCode()
        {
            try { return processo.HasExited ? processo.ExitCode : -1; } catch { return -1; }
        }
    }
}
