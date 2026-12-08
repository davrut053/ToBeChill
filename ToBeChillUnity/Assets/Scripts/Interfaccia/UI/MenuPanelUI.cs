using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Persistence;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Menu principale della sessione: ingresso manuale nelle stanze (escluse quelle tolte nelle
    /// preferenze), webcam accesa/spenta, preferenze, tutorial, uscita.
    /// Le scelte sono eventi: la logica di sessione resta in UIManager / SessioneUtente.
    /// </summary>
    public class MenuPanelUI : MonoBehaviour
    {
        [Serializable]
        public class VoceStanza
        {
            public Scena scena;
            public Button pulsante;
            public CanvasGroup gruppo;
            public TMP_Text txtAzione;
        }

        [SerializeField] private TMP_Text txtSaluto;
        [SerializeField] private List<VoceStanza> stanze = new List<VoceStanza>();

        [Header("Webcam")]
        [SerializeField] private TMP_Text txtWebcamStato;
        [SerializeField] private Button btnWebcam;
        [SerializeField] private TMP_Text txtBtnWebcam;

        [Header("Azioni")]
        [SerializeField] private Button btnPreferenze;
        [SerializeField] private Button btnTutorial;
        [SerializeField] private Button btnEsci;
        [SerializeField] private TMP_Text txtMessaggio;

        [Header("Colori")]
        [SerializeField] private Color coloreMessaggio = new Color32(0x8C, 0x92, 0xC0, 0xFF);
        [SerializeField] private Color coloreErrore = new Color32(0xF5, 0xC2, 0x7A, 0xFF);

        public event Action<Scena> OnEntraStanza;
        public event Action<bool> OnCambiaWebcam;   // true = accendi
        public event Action OnModificaPreferenze;
        public event Action OnTutorial;
        public event Action OnEsci;

        private bool webcamAttiva;

        private void Awake()
        {
            foreach (var voce in stanze)
            {
                var scena = voce.scena;
                voce.pulsante.onClick.AddListener(() => OnEntraStanza?.Invoke(scena));
            }
            btnWebcam.onClick.AddListener(() => OnCambiaWebcam?.Invoke(!webcamAttiva));
            btnPreferenze.onClick.AddListener(() => OnModificaPreferenze?.Invoke());
            btnTutorial.onClick.AddListener(() => OnTutorial?.Invoke());
            btnEsci.onClick.AddListener(() => OnEsci?.Invoke());
        }

        private void OnDestroy()
        {
            foreach (var voce in stanze) voce.pulsante.onClick.RemoveAllListeners();
            btnWebcam.onClick.RemoveAllListeners();
            btnPreferenze.onClick.RemoveAllListeners();
            btnTutorial.onClick.RemoveAllListeners();
            btnEsci.onClick.RemoveAllListeners();
        }

        /// <summary>Aggiorna saluto, stanze disponibili e stato della webcam.</summary>
        public void Mostra(ProfiloUtente profilo, bool webcam)
        {
            txtSaluto.text = profilo != null ? $"Ciao, {profilo.nomeUtente}" : "Ciao";

            var escluse = new HashSet<Scena>(profilo?.sceneEscluse ?? Array.Empty<Scena>());
            foreach (var voce in stanze)
            {
                bool disponibile = !escluse.Contains(voce.scena);
                voce.pulsante.interactable = disponibile;
                if (voce.gruppo != null) voce.gruppo.alpha = disponibile ? 1f : 0.45f;
                if (voce.txtAzione != null) voce.txtAzione.text = disponibile ? "Entra" : "Esclusa nelle preferenze";
            }

            AggiornaWebcam(webcam);
            MostraMessaggio(string.Empty);
        }

        public void AggiornaWebcam(bool attiva)
        {
            webcamAttiva = attiva;
            txtWebcamStato.text = attiva
                ? "Webcam attiva: ricevi suggerimenti e adattamenti"
                : "Webcam spenta: scegli e regoli tu gli ambienti";
            txtBtnWebcam.text = attiva ? "Spegni webcam" : "Accendi webcam";
        }

        public void MostraMessaggio(string testo, bool errore = false)
        {
            if (txtMessaggio == null) return;
            txtMessaggio.text = testo;
            txtMessaggio.color = errore ? coloreErrore : coloreMessaggio;
        }
    }
}
