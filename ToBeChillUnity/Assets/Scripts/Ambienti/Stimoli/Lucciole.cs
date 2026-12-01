using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>
    /// Crea un gruppo di lucciole che vagano lentamente e pulsano.
    /// Mettilo su un oggetto vuoto (con SorgenteStimolo id "lucciole" per renderle escludibili).
    /// La velocità segue lo slider velocita_animazioni tramite TempoStimoli.
    /// </summary>
    [AddComponentMenu("ToBeChill/Lucciole")]
    public sealed class Lucciole : MonoBehaviour
    {
        [Tooltip("Materiale luminoso (consigliato: URP/Unlit giallo-verde)")]
        public Material materiale;
        [Range(1, 80)] public int numero = 30;
        [Tooltip("Dimensioni della zona in cui volano (metri)")]
        public Vector3 area = new Vector3(16f, 2.5f, 10f);
        [Min(0.01f)] public float dimensione = 0.06f;
        [Tooltip("Quanto velocemente vagano")]
        [Min(0f)] public float velocita = 0.08f;
        [Tooltip("Pulsazioni al secondo")]
        [Min(0f)] public float pulsazione = 0.35f;
        public int seme = 11;

        Transform[] lucciole;
        Vector3[] semi;
        float tempo;

        void Start()
        {
            if (!materiale) Debug.LogWarning("[Lucciole] Nessun materiale assegnato", this);
            var rnd = new System.Random(seme);
            lucciole = new Transform[numero];
            semi = new Vector3[numero];
            for (int i = 0; i < numero; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Lucciola_" + i;
                Destroy(go.GetComponent<Collider>());
                var r = go.GetComponent<MeshRenderer>();
                if (materiale) r.sharedMaterial = materiale;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.transform.SetParent(transform, false);
                lucciole[i] = go.transform;
                semi[i] = new Vector3((float)rnd.NextDouble() * 100f, (float)rnd.NextDouble() * 100f,
                                      (float)rnd.NextDouble() * 100f);
            }
            Aggiorna();
        }

        void Update()
        {
            tempo += TempoStimoli.Delta;
            Aggiorna();
        }

        void Aggiorna()
        {
            if (lucciole == null) return;
            for (int i = 0; i < lucciole.Length; i++)
            {
                var s = semi[i];
                float t = tempo * velocita;
                var p = new Vector3(
                    (Mathf.PerlinNoise(s.x + t, s.y) - 0.5f) * area.x,
                    Mathf.PerlinNoise(s.y + t, s.z) * area.y + 0.3f,
                    (Mathf.PerlinNoise(s.z + t, s.x) - 0.5f) * area.z);
                lucciole[i].localPosition = p;
                float luce = 0.5f + 0.5f * Mathf.Sin((tempo * pulsazione + s.x) * Mathf.PI * 2f);
                lucciole[i].localScale = Vector3.one * dimensione * Mathf.Lerp(0.2f, 1f, luce);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 1f, 0.4f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, area.y * 0.5f + 0.3f, 0f), area);
        }
    }
}
