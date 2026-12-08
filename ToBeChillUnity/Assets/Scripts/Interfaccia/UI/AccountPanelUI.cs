using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ToBeChill.Interfaccia.Persistence;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Primo passo dell'onboarding. Due modalità:
    /// - nessun profilo salvato  -> "Prenditi un momento per te" + campo nome;
    /// - profili già presenti   -> "Bentornato" + elenco profili, con possibilità di crearne uno nuovo.
    /// </summary>
    public class AccountPanelUI : MonoBehaviour
    {
        [Header("Testi")]
        [SerializeField] private TMP_Text txtTitolo;
        [SerializeField] private TMP_Text txtSottotitolo;

        [Header("Nuovo profilo")]
        [SerializeField] private GameObject gruppoNuovoProfilo;
        [SerializeField] private TMP_InputField inputNomeUtente;
        [SerializeField] private Button btnAccedi;
        [SerializeField] private TMP_Text txtStato;
        [SerializeField] private Button btnTornaAiProfili;

        [Header("Profili salvati")]
        [SerializeField] private GameObject gruppoProfiliSalvati;
        [SerializeField] private RectTransform contenitoreProfili;
        [SerializeField] private ProfiloVoceUI modelloProfilo;
        [SerializeField] private Button btnNuovoProfilo;
        [SerializeField, Min(1)] private int maxProfiliMostrati = 3;

        [Header("Altro")]
        [SerializeField] private Button btnComeFunziona;

        [Header("Colori messaggi")]
        [SerializeField] private Color coloreMessaggioNeutro = new Color32(0x8C, 0x92, 0xC0, 0xFF);
        [SerializeField] private Color coloreMessaggioPositivo = new Color32(0x4D, 0xED, 0xE5, 0xFF);

        /// <summary>Profilo scelto o creato: UIManager passa al questionario.</summary>
        public event Action<ProfiloUtente> OnAccountPronto;

        /// <summary>L'utente ha chiesto "Come funziona?": UIManager aprirà il video tutorial.</summary>
        public event Action OnRichiestaTutorial;

        private readonly List<ProfiloVoceUI> vociCreate = new List<ProfiloVoceUI>();
        private TMP_Text etichettaAccedi;

        private void Awake()
        {
            btnAccedi.onClick.AddListener(GestisciAccesso);
            inputNomeUtente.onValueChanged.AddListener(AggiornaStatoCampo);
            inputNomeUtente.onSubmit.AddListener(_ => GestisciAccesso());

            if (btnNuovoProfilo != null) btnNuovoProfilo.onClick.AddListener(() => MostraNuovoProfilo(true));
            if (btnTornaAiProfili != null) btnTornaAiProfili.onClick.AddListener(MostraProfiliSalvati);
            if (btnComeFunziona != null) btnComeFunziona.onClick.AddListener(() => OnRichiestaTutorial?.Invoke());

            etichettaAccedi = btnAccedi.GetComponentInChildren<TMP_Text>(true);
            if (modelloProfilo != null) modelloProfilo.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            btnAccedi.onClick.RemoveAllListeners();
            inputNomeUtente.onValueChanged.RemoveAllListeners();
            inputNomeUtente.onSubmit.RemoveAllListeners();
            if (btnNuovoProfilo != null) btnNuovoProfilo.onClick.RemoveAllListeners();
            if (btnTornaAiProfili != null) btnTornaAiProfili.onClick.RemoveAllListeners();
            if (btnComeFunziona != null) btnComeFunziona.onClick.RemoveAllListeners();
        }

        private void OnEnable()
        {
            if (LocalProfileStore.ElencaProfili().Count > 0) MostraProfiliSalvati();
            else MostraNuovoProfilo(false);
        }

        // ---------- Modalità ----------

        private void MostraProfiliSalvati()
        {
            var profili = LocalProfileStore.ElencaProfili();
            if (profili.Count == 0 || gruppoProfiliSalvati == null)
            {
                MostraNuovoProfilo(false);
                return;
            }

            txtTitolo.text = "Bentornato";
            txtSottotitolo.text = "Scegli il tuo profilo per riprendere da dove avevi lasciato.";
            gruppoNuovoProfilo.SetActive(false);
            gruppoProfiliSalvati.SetActive(true);
            PopolaProfili(profili);
        }

        private void MostraNuovoProfilo(bool puoTornareAiProfili)
        {
            txtTitolo.text = "Prenditi un momento per te";
            txtSottotitolo.text = "Iniziamo creando il tuo profilo. Lo useremo per proporti ambienti adatti a te.";
            if (gruppoProfiliSalvati != null) gruppoProfiliSalvati.SetActive(false);
            gruppoNuovoProfilo.SetActive(true);
            if (btnTornaAiProfili != null) btnTornaAiProfili.gameObject.SetActive(puoTornareAiProfili);

            inputNomeUtente.SetTextWithoutNotify(string.Empty);
            AggiornaStatoCampo(string.Empty);
            if (EventSystem.current != null) inputNomeUtente.ActivateInputField();
        }

        // ---------- Profili salvati ----------

        private void PopolaProfili(List<ProfiloUtente> profili)
        {
            foreach (var voce in vociCreate) Destroy(voce.gameObject);
            vociCreate.Clear();
            if (modelloProfilo == null || contenitoreProfili == null) return;

            int quanti = Mathf.Min(profili.Count, maxProfiliMostrati);
            for (int i = 0; i < quanti; i++)
            {
                var profilo = profili[i];
                var voce = Instantiate(modelloProfilo, contenitoreProfili);
                voce.gameObject.name = $"Profilo_{profilo.nomeUtente}";
                voce.gameObject.SetActive(true);
                voce.Imposta(profilo.nomeUtente, DescriviUltimoAccesso(profilo.ultimoAccessoTicks),
                    () => Accedi(profilo.nomeUtente));
                vociCreate.Add(voce);
            }
        }

        private static string DescriviUltimoAccesso(long ticks)
        {
            if (ticks <= 0) return "Profilo salvato su questo dispositivo";
            int giorni = (DateTime.UtcNow.ToLocalTime().Date - new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().Date).Days;
            if (giorni <= 0) return "Ultimo accesso: oggi";
            if (giorni == 1) return "Ultimo accesso: ieri";
            return $"Ultimo accesso: {giorni} giorni fa";
        }

        // ---------- Nuovo profilo ----------

        private void AggiornaStatoCampo(string testo)
        {
            string nome = (testo ?? string.Empty).Trim();
            bool valido = nome.Length > 0;

            btnAccedi.interactable = valido;
            if (etichettaAccedi != null) etichettaAccedi.alpha = valido ? 1f : 0.55f;

            if (!valido)
            {
                txtStato.text = string.Empty;
            }
            else if (LocalProfileStore.Esiste(nome))
            {
                txtStato.text = "Bentornato! Ritroverai le tue preferenze.";
                txtStato.color = coloreMessaggioPositivo;
            }
            else
            {
                txtStato.text = "Creeremo un nuovo profilo con questo nome.";
                txtStato.color = coloreMessaggioNeutro;
            }
        }

        private void GestisciAccesso()
        {
            string nome = (inputNomeUtente.text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(nome))
            {
                txtStato.text = "Scrivi un nome per continuare.";
                txtStato.color = coloreMessaggioNeutro;
                if (EventSystem.current != null) inputNomeUtente.ActivateInputField();
                return;
            }
            Accedi(nome);
        }

        private void Accedi(string nome)
        {
            ProfiloUtente profilo = LocalProfileStore.CaricaOCrea(nome, out _);
            OnAccountPronto?.Invoke(profilo);
        }
    }
}
