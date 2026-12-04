using UnityEngine;
using ToBeChill.Contracts;

namespace ToBeChill.Interfaccia.Session
{
    /// <summary>
    /// Doppio di prova di IProcessoAI (piano: "simulare il consenso con un processo fittizio").
    /// Non usa la webcam: conta avvii e arresti per verificare il flusso della GUI.
    /// </summary>
    public class ProcessoAIFittizio : IProcessoAI
    {
        public int Avvii { get; private set; }
        public int Arresti { get; private set; }
        public bool Attivo { get; private set; }

        public void AvviaAI(string host, int porta)
        {
            Avvii++;
            Attivo = true;
            Debug.Log($"[ProcessoAIFittizio] AvviaAI({host}, {porta}) -> avvii: {Avvii}");
        }

        public void ArrestaAI()
        {
            if (!Attivo) return;
            Arresti++;
            Attivo = false;
            Debug.Log($"[ProcessoAIFittizio] ArrestaAI() -> arresti: {Arresti}");
        }
    }
}
