using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Aspetto di un Toggle: colori diversi per acceso/spento e, se presente, un pomello che scorre
    /// (interruttore). Controlla lo stato ogni frame, così funziona anche con SetIsOnWithoutNotify.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class ToggleAspettoUI : MonoBehaviour
    {
        [Serializable]
        public class Colorazione
        {
            public Graphic grafica;
            public Color acceso = Color.white;
            public Color spento = Color.white;
        }

        [SerializeField] private List<Colorazione> colori = new List<Colorazione>();
        [SerializeField] private RectTransform pomello;
        [SerializeField] private float pomelloXSpento = 18f;
        [SerializeField] private float pomelloXAcceso = 46f;
        [SerializeField, Range(0f, 1f)] private float durata = 0.18f;

        private Toggle toggle;
        private float valore;          // 0 = spento, 1 = acceso
        private bool inizializzato;

        private void Awake() => toggle = GetComponent<Toggle>();

        private void OnEnable()
        {
            valore = toggle.isOn ? 1f : 0f;
            Applica(valore);
            inizializzato = true;
        }

        private void Update()
        {
            if (!inizializzato) return;
            float obiettivo = toggle.isOn ? 1f : 0f;
            if (Mathf.Approximately(valore, obiettivo)) return;

            valore = durata <= 0f ? obiettivo : Mathf.MoveTowards(valore, obiettivo, Time.unscaledDeltaTime / durata);
            Applica(Mathf.SmoothStep(0f, 1f, valore));
        }

        private void Applica(float k)
        {
            foreach (var c in colori)
                if (c.grafica != null) c.grafica.color = Color.Lerp(c.spento, c.acceso, k);

            if (pomello != null)
                pomello.anchoredPosition = new Vector2(Mathf.Lerp(pomelloXSpento, pomelloXAcceso, k), pomello.anchoredPosition.y);
        }
    }
}
