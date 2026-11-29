using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>Oscillazione morbida per rami, erba, lanterne, bambù. Non serve un Animator.</summary>
    public sealed class Ondeggia : MonoBehaviour
    {
        public Vector3 asse = Vector3.forward;
        [Min(0f)] public float ampiezzaGradi = 3f;
        [Min(0f)] public float frequenzaHz = 0.25f;
        [Tooltip("Sfasamento casuale per non far muovere tutto all'unisono")]
        public bool faseCasuale = true;

        Quaternion rotazioneBase;
        float fase;

        void Awake()
        {
            rotazioneBase = transform.localRotation;
            if (faseCasuale) fase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            fase += TempoStimoli.Delta * frequenzaHz * Mathf.PI * 2f;
            float angolo = Mathf.Sin(fase) * ampiezzaGradi;
            transform.localRotation = rotazioneBase * Quaternion.AngleAxis(angolo, asse.normalized);
        }
    }
}
