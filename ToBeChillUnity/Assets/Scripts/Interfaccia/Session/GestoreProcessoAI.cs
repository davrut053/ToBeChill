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
    /// a fine sessione con "STOP" su stdin (come verifica_efficientnet.py), liberando la webcam.
    /// Se il processo non risponde entro il tempo previsto viene terminato.
    /// </summary>
    public class GestoreProcessoAI : MonoBehaviour, IProcessoAI
    {
        [Header("Editor (sviluppo)")]
        [Tooltip("Vuoto = .venv\\Scripts\\python.exe nella radice del repository se esiste, altrimenti 'python' dal PATH.")]
        [SerializeField] private string pythonEditor = "";
        [Tooltip("Script del blocco 1, relativo alla radice del repository.")]
        [SerializeField] private string scriptEditor = "test_efficientnet.py";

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

        /// <summary>
        /// Spiegazione per l'utente dell'ultima chiusura inattesa, ricavata dall'errore stampato da Python
        /// (modello mancante, librerie mancanti...). Null se il processo non ha indicato una causa nota.
        /// </summary>
        public string MotivoUltimaChiusura { get; private set; }

        private volatile string ultimoErrore;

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
            ultimoErrore = null;
            MotivoUltimaChiusura = null;
            var nuovo = new Process { StartInfo = info, EnableRaisingEvents = true };
            processo = nuovo;
            processo.OutputDataReceived += (_, e) =>
            {
                if (mostraOutputPython && !string.IsNullOrEmpty(e.Data)) Debug.Log($"[AI] {e.Data}");
            };
            processo.ErrorDataReceived += (_, e) =>
            {
                if (string.IsNullOrEmpty(e.Data)) return;
                Debug.LogWarning($"[AI] {e.Data}");
                if (MotivoNoto(e.Data) != null) ultimoErrore = e.Data;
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

            // Lanciato da Unity, Python gira nascosto in background e Windows tende a dargli meno CPU,
            // mentre l'editor in Play ne consuma molta: senza questo l'analisi può scendere sotto i 10 Hz
            // e i pacchetti superano i 500 ms ammessi dal blocco 2.
            try { processo.PriorityClass = ProcessPriorityClass.AboveNormal; }
            catch (Exception e) { Debug.LogWarning($"[ProcessoAI] Priorità non modificata: {e.Message}"); }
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

        /// <summary>Traduce i messaggi d'errore noti del blocco 1 in un testo comprensibile.</summary>
        private static string MotivoNoto(string riga)
        {
            if (string.IsNullOrEmpty(riga)) return null;
            if ((riga.Contains("Modello") && riga.Contains("mancante")) || riga.Contains("Impossibile caricare"))
                return "Mancano i file del modello di riconoscimento: scaricali seguendo le istruzioni del modulo AI.";
            if (riga.Contains("No module named") || riga.Contains("ModuleNotFoundError"))
                return "Mancano alcune librerie Python: installa requirements.txt nell'ambiente .venv del progetto.";
            if (riga.Contains("Errore UDP"))
                return "Il modulo di analisi non riesce a inviare i dati: forse un altro programma usa la porta 5055.";
            return null;
        }

        private void Update()
        {
            // L'evento Exited arriva su un altro thread: lo inoltriamo sul thread principale.
            if (!terminatoInBackground || processo == null) return;
            terminatoInBackground = false;

            bool atteso = arrestoRichiesto;
            int codice = codiceUscita;
            if (!atteso) Debug.LogWarning($"[ProcessoAI] Il processo si è chiuso da solo (codice {codice}).");
            MotivoUltimaChiusura = atteso ? null : MotivoNoto(ultimoErrore);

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

        /// <summary>
        /// Cerca un Python vero, senza affidarsi al comando "python": su Windows può essere il collegamento
        /// al Microsoft Store (WindowsApps\python.exe), e Unity aperto dall'Hub può avere un PATH vecchio.
        /// Ordine: .venv del repository, Python install manager, installer di python.org, launcher "py".
        /// </summary>
        private static string TrovaPython(string radice)
        {
            string venv = Path.Combine(radice, ".venv", "Scripts", "python.exe");
            if (File.Exists(venv)) return venv;

            string locale = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Python install manager (Python 3.14+): %LOCALAPPDATA%\Python\pythoncore-3.xx-64\python.exe
            string piu = TrovaPiuRecente(Path.Combine(locale, "Python"), "pythoncore-*");
            if (piu != null) return piu;

            // Installer classico di python.org: %LOCALAPPDATA%\Programs\Python\Python3xx\python.exe
            string classico = TrovaPiuRecente(Path.Combine(locale, "Programs", "Python"), "Python3*");
            if (classico != null) return classico;

            // Launcher "py" (installato in Windows dall'installer ufficiale)
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string launcher = Path.Combine(windows, "py.exe");
            if (File.Exists(launcher)) return launcher;

            Debug.LogWarning("[ProcessoAI] Nessun Python trovato nei percorsi abituali: provo il comando 'python'. " +
                             "Se fallisce, indica il percorso nel campo Python Editor.");
            return "python";
        }

        /// <summary>python.exe nella sottocartella più recente (ordine alfabetico inverso) che rispetta il filtro.</summary>
        private static string TrovaPiuRecente(string cartella, string filtro)
        {
            if (!Directory.Exists(cartella)) return null;
            string[] candidate = Directory.GetDirectories(cartella, filtro);
            Array.Sort(candidate, StringComparer.OrdinalIgnoreCase);
            Array.Reverse(candidate);
            foreach (string c in candidate)
            {
                string exe = Path.Combine(c, "python.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }

        private int SafeExitCode()
        {
            try { return processo.HasExited ? processo.ExitCode : -1; } catch { return -1; }
        }
    }
}
