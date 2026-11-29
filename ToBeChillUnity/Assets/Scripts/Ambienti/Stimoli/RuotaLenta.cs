using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>Rotazione continua lenta: volta celeste, nuvole, mulinello d'acqua.</summary>
    public sealed class RuotaLenta : MonoBehaviour
    {
        public Vector3 asse = Vector3.up;
        public float gradiAlSecondo = 0.5f;

        void Update()
        {
            transform.Rotate(asse.normalized, gradiAlSecondo * TempoStimoli.Delta, Space.Self);
        }
    }
}
