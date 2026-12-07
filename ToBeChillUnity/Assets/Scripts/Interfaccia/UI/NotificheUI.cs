using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Implementazione di INotificheUI (contratto 2 -> 3). Il blocco 2 la chiama sul thread principale.
    /// Mostra l'indicatore del segnale (sempre visibile durante la sessione) e la proposta di stanza
    /// con Accetta / Ignora / Disattiva suggerimenti.
    /// </summary>
    public class NotificheUI : MonoBehaviour, INotificheUI
    {
        [SerializeField] private SessioneUtente sessione;

        [Header("Indicatore del segnale")]
        [SerializeField] private CanvasGroup indicatore;
        [SerializeField] private Image pallino;
        [SerializeField] private TMP_Text txtSegnale;

        [Header("Proposta")]
        [SerializeField] private GameObject proposta;
        [SerializeField] private TMP_Text txtPropostaTitolo;
        [SerializeField] private TMP_Text txtPropostaMotivo;
        [SerializeField] private Button btnAccetta;
        [SerializeField] private Button btnIgnora;
        [SerializeField] private Button btnDisattiva;

        [Header("Colori")]
        [SerializeField] private Color coloreSpento = new Color32(0x8C, 0x92, 0xC0, 0xFF);
        [SerializeField] private Color coloreAttesa = new Color32(0x9C, 0x74, 0xEF, 0xFF);
        [SerializeField] private Color coloreValido = new Color32(0x4D, 0xED, 0xE5, 0xFF);
        [SerializeField] private Color colorePerso = new Color32(0xF5, 0xC2, 0x7A, 0xFF);

        /// <summary>Proposta accettata: il blocco 2 ha chiesto l'ingresso nella stanza.</summary>
        public event Action<Scena> OnPropostaAccettata;

        public Segnale StatoCorrente { get; private set; } = Segnale.disabilitato;

        private long? idProposta;
        private Scena scenaProposta;

        private void Awake()
        {
            btnAccetta.onClick.AddListener(Accetta);
            btnIgnora.onClick.AddListener(Ignora);
            btnDisattiva.onClick.AddListener(DisattivaSuggerimenti);
            Nascondi();
        }

        private void OnDestroy()
        {
            btnAccetta.onClick.RemoveAllListeners();
            btnIgnora.onClick.RemoveAllListeners();
            btnDisattiva.onClick.RemoveAllListeners();
        }

        // ---------- INotificheUI ----------

        public void StatoSegnale(Segnale stato, string causa)
        {
            StatoCorrente = stato;
            indicatore.alpha = 1f;
            txtSegnale.text = TestiUI.StatoSegnale(stato, causa);
            pallino.color = ColorePer(stato);
        }

        public void Proposta(long id, Scena scena, string motivo)
        {
            idProposta = id;
            scenaProposta = scena;
            txtPropostaTitolo.text = $"Ti suggeriamo: {TestiUI.NomeScena(scena)}";
            txtPropostaMotivo.text = TestiUI.MotivoProposta(motivo);
            proposta.SetActive(true);
        }

        public void RitiraProposta(long id)
        {
            if (idProposta != id) return;
            ChiudiProposta();
        }

        // ---------- Uso interno ----------

        /// <summary>Fine sessione: nasconde indicatore e proposta.</summary>
        public void Nascondi()
        {
            if (indicatore != null) indicatore.alpha = 0f;
            ChiudiProposta();
            StatoCorrente = Segnale.disabilitato;
        }

        private void Accetta()
        {
            if (!idProposta.HasValue) return;
            long id = idProposta.Value;
            Scena scena = scenaProposta;
            ChiudiProposta();
            sessione.Azioni.Accetta(id);
            OnPropostaAccettata?.Invoke(scena);
        }

        private void Ignora()
        {
            if (!idProposta.HasValue) return;
            long id = idProposta.Value;
            ChiudiProposta();
            sessione.Azioni.Ignora(id);
        }

        private void DisattivaSuggerimenti()
        {
            ChiudiProposta();
            sessione.Azioni.DisattivaSuggerimenti();
        }

        private void ChiudiProposta()
        {
            idProposta = null;
            if (proposta != null) proposta.SetActive(false);
        }

        private Color ColorePer(Segnale stato)
        {
            switch (stato)
            {
                case Segnale.valido: return coloreValido;
                case Segnale.attesa:
                case Segnale.recupero: return coloreAttesa;
                case Segnale.perso: return colorePerso;
                default: return coloreSpento;
            }
        }
    }
}
