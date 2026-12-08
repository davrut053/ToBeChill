using System.Collections;
using UnityEngine;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Dissolvenza morbida ogni volta che il pannello viene mostrato.
    /// Lenta di proposito: niente comparse brusche in un'app pensata per ridurre lo stress.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DissolvenzaPannello : MonoBehaviour
    {
        [SerializeField, Range(0f, 2f)] private float durata = 0.4f;
        [SerializeField] private float spostamentoIniziale = 16f;

        private CanvasGroup gruppo;
        private RectTransform rect;
        private Vector2 posizioneBase;

        private void Awake()
        {
            gruppo = GetComponent<CanvasGroup>();
            rect = transform as RectTransform;
            if (rect != null) posizioneBase = rect.anchoredPosition;
        }

        private void OnEnable()
        {
            StopAllCoroutines();
            StartCoroutine(Mostra());
        }

        private IEnumerator Mostra()
        {
            if (durata <= 0f)
            {
                gruppo.alpha = 1f;
                yield break;
            }

            for (float t = 0f; t < durata; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / durata);
                gruppo.alpha = k;
                if (rect != null) rect.anchoredPosition = posizioneBase + Vector2.down * spostamentoIniziale * (1f - k);
                yield return null;
            }

            gruppo.alpha = 1f;
            if (rect != null) rect.anchoredPosition = posizioneBase;
        }
    }
}
