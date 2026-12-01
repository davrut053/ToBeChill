using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>
    /// Ogni tanto fa passare una stella cadente lenta e tenue nel cielo davanti all'utente.
    /// Mettilo su un oggetto vuoto con SorgenteStimolo id "stelle_cadenti".
    /// Intervalli e durata seguono lo slider velocita_animazioni tramite TempoStimoli.
    /// </summary>
    [AddComponentMenu("ToBeChill/Stelle Cadenti")]
    public sealed class StelleCadenti : MonoBehaviour
    {
        [Tooltip("Materiale della scia (consigliato: URP/Unlit bianco-azzurro)")]
        public Material materialeScia;
        [Tooltip("Secondi tra una stella e l'altra (minimo, massimo)")]
        public Vector2 intervallo = new Vector2(10f, 22f);
        [Tooltip("Durata del passaggio in secondi")]
        [Min(0.2f)] public float durata = 1.6f;
        [Tooltip("Lunghezza del tragitto in metri")]
        [Min(1f)] public float lunghezza = 35f;
        [Min(0.01f)] public float spessore = 0.25f;
        [Tooltip("Distanza dal centro e altezza del cielo dove compaiono")]
        public float distanza = 90f;
        public Vector2 altezza = new Vector2(35f, 60f);

        float attesa;
        Transform stella;
        TrailRenderer scia;
        Vector3 da, a;
        float progresso = -1f;

        void Start()
        {
            if (!materialeScia) Debug.LogWarning("[StelleCadenti] Nessun materiale assegnato", this);
            var go = new GameObject("StellaCadente");
            go.transform.SetParent(transform, false);
            stella = go.transform;
            scia = go.AddComponent<TrailRenderer>();
            scia.sharedMaterial = materialeScia;
            scia.time = 0.6f;
            scia.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            scia.widthMultiplier = spessore;
            scia.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }
            };
            scia.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scia.emitting = false;
            NuovaAttesa();
        }

        void NuovaAttesa() => attesa = Random.Range(intervallo.x, intervallo.y);

        void Update()
        {
            float dt = TempoStimoli.Delta;
            if (progresso < 0f)
            {
                attesa -= dt;
                if (attesa <= 0f) Parti();
                return;
            }
            progresso += dt / durata;
            stella.position = Vector3.Lerp(da, a, Mathf.SmoothStep(0f, 1f, Mathf.Min(progresso, 1f)));
            if (progresso >= 1f)
            {
                scia.emitting = false;
                progresso = -1f;
                NuovaAttesa();
            }
        }

        void Parti()
        {
            // Compare davanti all'utente (Z positivo), in un arco di circa 100 gradi.
            float ang = Random.Range(-50f, 50f) * Mathf.Deg2Rad;
            var centro = transform.position + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * distanza;
            centro.y = transform.position.y + Random.Range(altezza.x, altezza.y);
            var dir = new Vector3(Random.value < 0.5f ? -1f : 1f, -0.45f, Random.Range(-0.3f, 0.3f)).normalized;
            da = centro - dir * lunghezza * 0.5f;
            a = centro + dir * lunghezza * 0.5f;
            scia.emitting = false;
            stella.position = da;
            scia.Clear();
            scia.emitting = true;
            progresso = 0f;
        }
    }
}
