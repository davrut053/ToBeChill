using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Terzo passo dell'onboarding: consenso all'uso della webcam per la sessione.
    /// Le due scelte hanno lo stesso peso visivo; rifiutare non limita la navigazione manuale.
    /// </summary>
    public class ConsensoPanelUI : MonoBehaviour
    {
        [SerializeField] private Button btnConsenti;
        [SerializeField] private Button btnSenzaWebcam;
        [SerializeField] private Button btnIndietro;
        [SerializeField] private TMP_Text txtStato;

        [Header("Colori messaggi")]
        [SerializeField] private Color coloreMessaggio = new Color32(0x8C, 0x92, 0xC0, 0xFF);
        [SerializeField] private Color coloreErrore = new Color32(0xF5, 0xC2, 0x7A, 0xFF);

        public event Action OnConsensoDato;
        public event Action OnConsensoRifiutato;
        public event Action OnIndietro;

        private void Awake()
        {
            btnConsenti.onClick.AddListener(() => Scegli(OnConsensoDato, "Avvio della webcam in corso..."));
            btnSenzaWebcam.onClick.AddListener(() => Scegli(OnConsensoRifiutato, "Proseguirai senza webcam."));
            if (btnIndietro != null) btnIndietro.onClick.AddListener(() => OnIndietro?.Invoke());
        }

        private void OnDestroy()
        {
            btnConsenti.onClick.RemoveAllListeners();
            btnSenzaWebcam.onClick.RemoveAllListeners();
            if (btnIndietro != null) btnIndietro.onClick.RemoveAllListeners();
        }

        private void OnEnable()
        {
            ImpostaInterattivo(true);
            if (txtStato != null) txtStato.text = string.Empty;
        }

        /// <summary>Messaggio informativo; le scelte restano bloccate.</summary>
        public void MostraMessaggio(string testo)
        {
            if (txtStato == null) return;
            txtStato.text = testo;
            txtStato.color = coloreMessaggio;
        }

        /// <summary>Qualcosa non ha funzionato: messaggio e scelte di nuovo disponibili.</summary>
        public void MostraErrore(string testo)
        {
            ImpostaInterattivo(true);
            if (txtStato == null) return;
            txtStato.text = testo;
            txtStato.color = coloreErrore;
        }

        private void Scegli(Action evento, string messaggio)
        {
            ImpostaInterattivo(false); // evita doppi avvii con doppio clic
            MostraMessaggio(messaggio);
            evento?.Invoke();
        }

        private void ImpostaInterattivo(bool attivo)
        {
            btnConsenti.interactable = attivo;
            btnSenzaWebcam.interactable = attivo;
            if (btnIndietro != null) btnIndietro.interactable = attivo;
        }
    }
}
