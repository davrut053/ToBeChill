using UnityEngine;
using UnityEngine.UI;

namespace ToBeChill.Interfaccia.UI
{
    [RequireComponent(typeof(RawImage))]
    public class ProceduralBgTexture : MonoBehaviour
    {
        [SerializeField] private Color centroColore = new Color(0.11f, 0.16f, 0.23f, 1f); // #1C293B
        [SerializeField] private Color bordoColore = new Color(0.05f, 0.07f, 0.10f, 1f);  // #0D121A
        [SerializeField, Range(0f, 0.08f)] private float intensitaGrana = 0.025f;

        private Texture2D tex;

        private void Awake()
        {
            var rawImage = GetComponent<RawImage>();
            rawImage.raycastTarget = false;

            const int w = 320;
            const int h = 180;
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.85f);
                    float grad = Mathf.SmoothStep(0f, 1f, dist);

                    Color baseCol = Color.Lerp(centroColore, bordoColore, grad);
                    float noise = (Mathf.PerlinNoise(x * 0.35f, y * 0.35f) - 0.5f) * intensitaGrana;

                    pixels[y * w + x] = new Color(
                        Mathf.Clamp01(baseCol.r + noise),
                        Mathf.Clamp01(baseCol.g + noise),
                        Mathf.Clamp01(baseCol.b + noise),
                        1f
                    );
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            rawImage.texture = tex;
        }

        private void OnDestroy()
        {
            if (tex != null) Destroy(tex);
        }
    }
}