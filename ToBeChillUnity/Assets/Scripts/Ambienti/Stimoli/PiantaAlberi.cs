using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace ToBeChill.Stimoli
{
    /// <summary>
    /// Strumento per l'Editor: sparge alberi, cespugli e rocce in un anello attorno a questo
    /// oggetto, lasciando libera una radura centrale. Nell'Inspector: tre puntini ⋮ del
    /// componente → "Genera" oppure "Cancella generati". Stesso seme = stessa foresta.
    /// </summary>
    [AddComponentMenu("ToBeChill/Pianta Alberi")]
    public sealed class PiantaAlberi : MonoBehaviour
    {
        [System.Serializable]
        public struct Gruppo
        {
            public string nome;
            public GameObject[] prefab;
            [Min(0)] public int quantita;
            [Tooltip("x = scala minima, y = scala massima")]
            public Vector2 scala;
            [Range(0f, 1f)] public float probabilitaOndeggia;
        }

        public Gruppo[] gruppi =
        {
            new Gruppo { nome = "Alberi",   prefab = new GameObject[0], quantita = 40, scala = new Vector2(0.8f, 1.3f), probabilitaOndeggia = 0.4f },
            new Gruppo { nome = "Cespugli", prefab = new GameObject[0], quantita = 25, scala = new Vector2(0.7f, 1.2f), probabilitaOndeggia = 0.3f },
            new Gruppo { nome = "Rocce",    prefab = new GameObject[0], quantita = 10, scala = new Vector2(0.6f, 1.4f), probabilitaOndeggia = 0f },
        };

        [Tooltip("Raggio della radura libera al centro (la telecamera è a 8 m dal centro)")]
        [Min(0f)] public float raggioRadura = 10f;
        [Min(1f)] public float raggioEsterno = 40f;
        [Tooltip("Distanza minima tra due oggetti")]
        [Min(0f)] public float distanzaMinima = 2.5f;
        [Tooltip("Cambia il numero per ottenere una disposizione diversa")]
        public int seme = 20;
        [Tooltip("Appoggia ogni oggetto sul terreno sottostante (serve un collider, il Plane ce l'ha)")]
        public bool appoggiaAlTerreno = true;

#if UNITY_EDITOR
        [ContextMenu("Genera")]
        void Genera()
        {
            Cancella();
            Physics.SyncTransforms();
            var rnd = new System.Random(seme);
            var occupate = new List<Vector3>();
            float minDist2 = distanzaMinima * distanzaMinima;

            foreach (var g in gruppi)
            {
                if (g.prefab == null || g.prefab.Length == 0 || g.quantita == 0) continue;

                var contenitore = new GameObject(string.IsNullOrEmpty(g.nome) ? "Gruppo" : g.nome);
                Undo.RegisterCreatedObjectUndo(contenitore, "Genera foresta");
                contenitore.transform.SetParent(transform, false);

                int piazzati = 0, tentativi = 0;
                while (piazzati < g.quantita && tentativi < g.quantita * 60)
                {
                    tentativi++;
                    float angolo = (float)(rnd.NextDouble() * Mathf.PI * 2.0);
                    float r = Mathf.Sqrt(Mathf.Lerp(raggioRadura * raggioRadura,
                                                    raggioEsterno * raggioEsterno, (float)rnd.NextDouble()));
                    var locale = new Vector3(Mathf.Cos(angolo) * r, 0f, Mathf.Sin(angolo) * r);

                    bool vicino = false;
                    foreach (var p in occupate)
                        if ((p - locale).sqrMagnitude < minDist2) { vicino = true; break; }
                    if (vicino) continue;

                    var prefab = g.prefab[rnd.Next(g.prefab.Length)];
                    if (!prefab) continue;

                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, contenitore.transform);
                    Undo.RegisterCreatedObjectUndo(go, "Genera foresta");

                    var pos = transform.TransformPoint(locale);
                    if (appoggiaAlTerreno) pos.y = AltezzaTerreno(pos, transform.position.y);
                    go.transform.position = pos;
                    go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                    float s = Mathf.Lerp(g.scala.x, g.scala.y, (float)rnd.NextDouble());
                    go.transform.localScale = prefab.transform.localScale * s;

                    if (rnd.NextDouble() < g.probabilitaOndeggia)
                    {
                        var o = go.AddComponent<Ondeggia>();
                        o.ampiezzaGradi = Mathf.Lerp(1f, 2f, (float)rnd.NextDouble());
                        o.frequenzaHz = Mathf.Lerp(0.15f, 0.3f, (float)rnd.NextDouble());
                    }

                    occupate.Add(locale);
                    piazzati++;
                }

                if (piazzati < g.quantita)
                    Debug.LogWarning($"[PiantaAlberi] {g.nome}: piazzati {piazzati} su {g.quantita}. " +
                                     "Aumenta il raggio esterno o riduci la distanza minima.", this);
            }
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        [ContextMenu("Cancella generati")]
        void Cancella()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
        }

        // Il punto più alto sotto pos, ignorando gli oggetti generati da questo componente.
        float AltezzaTerreno(Vector3 pos, float predefinita)
        {
            float migliore = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(pos + Vector3.up * 200f, Vector3.down, 400f))
                if (!hit.transform.IsChildOf(transform) && hit.point.y > migliore) migliore = hit.point.y;
            return float.IsNegativeInfinity(migliore) ? predefinita : migliore;
        }
#endif

        // Mostra radura (giallo) e limite esterno (verde) quando l'oggetto è selezionato.
        void OnDrawGizmosSelected()
        {
            Cerchio(raggioRadura, Color.yellow);
            Cerchio(raggioEsterno, Color.green);
        }

        void Cerchio(float raggio, Color colore)
        {
            Gizmos.color = colore;
            const int lati = 64;
            Vector3 precedente = transform.TransformPoint(new Vector3(raggio, 0f, 0f));
            for (int i = 1; i <= lati; i++)
            {
                float a = i * Mathf.PI * 2f / lati;
                Vector3 p = transform.TransformPoint(new Vector3(Mathf.Cos(a) * raggio, 0f, Mathf.Sin(a) * raggio));
                Gizmos.DrawLine(precedente, p);
                precedente = p;
            }
        }
    }
}
