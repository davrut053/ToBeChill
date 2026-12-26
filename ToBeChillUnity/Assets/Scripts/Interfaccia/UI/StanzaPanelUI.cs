using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Ambienti;
using ToBeChill.Interfaccia.Persistence;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Comandi dentro la stanza: quattro cursori (valori 0..1, contratto RegolaManualmente),
    /// interruttore degli adattamenti automatici, velocità della visuale (GuardaIntorno del blocco 4)
    /// e ritorno al menu. Non copre lo schermo:
    /// è una scheda in basso a sinistra che si può nascondere.
    /// Riceve StatoAmbiente/ModificaApplicata dall'ambiente (iscritto da SessioneUtente).
    /// </summary>
    public class StanzaPanelUI : MonoBehaviour, IEventiAmbiente
    {
        [Serializable]
        public class VoceCursore
        {
            public Parametro parametro;
            public Slider slider;
            public TMP_Text txtValore;
        }

        [SerializeField] private TMP_Text txtStanza;
        [SerializeField] private TMP_Text txtStato;
        [Tooltip("Avviso visibile anche con i comandi nascosti, finché la stanza non è caricata.")]
        [SerializeField] private GameObject avvisoCaricamento;
        [SerializeField] private List<VoceCursore> cursori = new List<VoceCursore>();

        [Header("Adattamento automatico")]
        [SerializeField] private Toggle tglAdattamento;
        [SerializeField] private CanvasGroup gruppoAdattamento;
        [SerializeField] private TMP_Text txtAdattamentoDescrizione;
        [SerializeField] private TMP_Text txtNota;

        [Header("Visuale")]
        [Tooltip("Velocità con cui si ruota la visuale (tasto destro + mouse o frecce). " +
                 "Vale per tutte le stanze e viene salvata nel profilo dell'utente.")]
        [SerializeField] private Slider sldVisuale;
        [SerializeField] private TMP_Text txtVisuale;
        [SerializeField] private Button btnVisualeNormale;

        [Header("Navigazione")]
        [SerializeField] private GameObject comandi;
        [SerializeField] private Button btnMenu;
        [SerializeField] private Button btnNascondi;
        [SerializeField] private Button btnMostra;

        [Tooltip("Se disattivato, entrando in una stanza si vede solo il pulsante \"Comandi\".")]
        [SerializeField] private bool comandiVisibiliAllIngresso = false;

        [Tooltip("Intervallo minimo tra due invii mentre si trascina un cursore.")]
        [SerializeField, Range(0.05f, 0.5f)] private float intervalloInvio = 0.12f;

        public event Action OnTornaAlMenu;

        private IAzioniSessione azioni;
        private ProfiloUtente profilo;
        private Scena? scena;
        private bool pronta;
        private bool webcamAttiva;
        private bool adattamento;
        private bool aggiornandoDaAmbiente;

        private readonly Dictionary<Parametro, double> inAttesa = new Dictionary<Parametro, double>();
        private float prossimoInvio;

        // La velocità della visuale viene salvata su disco a ogni modifica: mentre si trascina
        // il cursore la si applica al massimo una volta per intervallo, come gli altri cursori.
        private float? visualeInAttesa;
        private float prossimoInvioVisuale;
        private static readonly CultureInfo Italiano = CultureInfo.GetCultureInfo("it-IT");

        private void Awake()
        {
            foreach (var voce in cursori)
            {
                var parametro = voce.parametro;
                var v = voce;
                voce.slider.minValue = 0f;
                voce.slider.maxValue = 1f;
                voce.slider.onValueChanged.AddListener(valore => CursoreSpostato(parametro, v, valore));
            }
            tglAdattamento.onValueChanged.AddListener(CambiaAdattamento);
            btnMenu.onClick.AddListener(() =>
            {
                scena = null;
                inAttesa.Clear();
                OnTornaAlMenu?.Invoke();
            });
            btnNascondi.onClick.AddListener(() => MostraComandi(false));
            btnMostra.onClick.AddListener(() => MostraComandi(true));

            if (sldVisuale != null)
            {
                sldVisuale.minValue = GuardaIntorno.SensibilitaMin;
                sldVisuale.maxValue = GuardaIntorno.SensibilitaMax;
                sldVisuale.wholeNumbers = false;
                sldVisuale.onValueChanged.AddListener(VisualeSpostata);
                MostraVisualeSalvata();
            }
            if (btnVisualeNormale != null && sldVisuale != null)
                btnVisualeNormale.onClick.AddListener(() => sldVisuale.value = 1f);
        }

        private void OnDestroy()
        {
            foreach (var voce in cursori) voce.slider.onValueChanged.RemoveAllListeners();
            tglAdattamento.onValueChanged.RemoveAllListeners();
            btnMenu.onClick.RemoveAllListeners();
            btnNascondi.onClick.RemoveAllListeners();
            btnMostra.onClick.RemoveAllListeners();
            if (sldVisuale != null) sldVisuale.onValueChanged.RemoveAllListeners();
            if (btnVisualeNormale != null) btnVisualeNormale.onClick.RemoveAllListeners();
        }

        private void OnDisable()
        {
            // Uscendo dalla stanza non si perde l'ultimo valore scelto
            ApplicaVisuale();
        }

        /// <summary>
        /// Ingresso in una stanza. ingressoManuale = true se scelta dal menu: il blocco 2 in quel caso
        /// disattiva gli adattamenti (EntraManualmente), quindi l'interruttore riparte spento.
        /// </summary>
        public void Apri(Scena nuovaScena, IAzioniSessione azioniSessione, bool webcam, bool ingressoManuale,
            ProfiloUtente profiloUtente = null)
        {
            ApplicaVisuale();   // un valore ancora in attesa appartiene al profilo precedente
            azioni = azioniSessione;
            profilo = profiloUtente;
            // La velocità della visuale è una preferenza dell'utente: si parte da quella del suo profilo
            if (profilo != null) GuardaIntorno.ImpostaSensibilita(profilo.sensibilitaVisuale);
            webcamAttiva = webcam;
            bool cambioStanza = scena != nuovaScena;
            scena = nuovaScena;
            if (cambioStanza) pronta = false;
            if (ingressoManuale || !webcam) adattamento = false;
            inAttesa.Clear();

            txtStanza.text = TestiUI.NomeScena(nuovaScena);
            txtStato.text = string.Empty;
            if (avvisoCaricamento != null) avvisoCaricamento.SetActive(!pronta);
            txtNota.text = string.Empty;
            ImpostaCursoriAttivi(pronta);

            tglAdattamento.SetIsOnWithoutNotify(adattamento);
            tglAdattamento.interactable = webcam;
            if (gruppoAdattamento != null) gruppoAdattamento.alpha = webcam ? 1f : 0.5f;
            txtAdattamentoDescrizione.text = webcam
                ? "La stanza si adatta gradualmente a come ti senti"
                : "Disponibile con la webcam accesa";

            MostraVisualeSalvata();

            // Di default si entra nella stanza senza la scheda davanti: si apre con "Comandi"
            MostraComandi(comandiVisibiliAllIngresso);
        }

        public Scena? ScenaCorrente => scena;

        /// <summary>La webcam si è fermata: niente più adattamenti, i cursori restano disponibili.</summary>
        public void WebcamInterrotta()
        {
            webcamAttiva = false;
            adattamento = false;
            tglAdattamento.SetIsOnWithoutNotify(false);
            tglAdattamento.interactable = false;
            if (gruppoAdattamento != null) gruppoAdattamento.alpha = 0.5f;
            txtAdattamentoDescrizione.text = "Disponibile con la webcam accesa";
            txtNota.text = "La webcam si è interrotta: puoi continuare a regolare la stanza a mano.";
        }

        // ---------- IEventiAmbiente ----------

        public void StatoAmbiente(Scena s, IReadOnlyDictionary<Parametro, double> parametri)
        {
            if (scena != s || parametri == null) return;

            aggiornandoDaAmbiente = true;
            foreach (var voce in cursori)
            {
                // Non sovrascrivere un valore che l'utente sta ancora trascinando
                if (inAttesa.ContainsKey(voce.parametro)) continue;
                if (parametri.TryGetValue(voce.parametro, out double valore))
                {
                    voce.slider.SetValueWithoutNotify((float)valore);
                    voce.txtValore.text = Percentuale(valore);
                }
            }
            aggiornandoDaAmbiente = false;

            if (!pronta)
            {
                pronta = true;
                if (avvisoCaricamento != null) avvisoCaricamento.SetActive(false);
                ImpostaCursoriAttivi(true);
            }
        }

        public void ModificaApplicata(long tempoUnixMs, Scena s, Parametro parametro, double prima, double dopo,
            Origine origine, string motivo, Esito esito, PacchettoAI indicatori)
        {
            // Qui interessa solo far capire all'utente che la stanza è cambiata da sola.
            // La registrazione su disco è compito del registro delle modifiche.
            if (scena != s || origine != Origine.automatica) return;
            txtNota.text = esito == Esito.completata
                ? "La stanza si è adattata per aiutarti a rilassarti."
                : "Adattamento interrotto: la stanza resta com'è adesso.";
        }

        // ---------------------------------------------------------------------

        private void Update()
        {
            if (visualeInAttesa.HasValue && Time.unscaledTime >= prossimoInvioVisuale) ApplicaVisuale();
            if (inAttesa.Count == 0 || Time.unscaledTime < prossimoInvio) return;
            InviaInAttesa();
        }

        // ---------- Velocità della visuale (salvata nel profilo; non passa dal blocco 2 e non va nel registro) ----------

        private void VisualeSpostata(float valore)
        {
            visualeInAttesa = valore;
            AggiornaTestoVisuale(valore);
        }

        private void ApplicaVisuale()
        {
            if (!visualeInAttesa.HasValue) return;
            GuardaIntorno.ImpostaSensibilita(visualeInAttesa.Value);
            visualeInAttesa = null;
            if (profilo != null)
            {
                profilo.sensibilitaVisuale = GuardaIntorno.SensibilitaUtente;
                LocalProfileStore.SalvaProfilo(profilo);
            }
            prossimoInvioVisuale = Time.unscaledTime + intervalloInvio;
        }

        private void MostraVisualeSalvata()
        {
            if (sldVisuale == null) return;
            float salvata = GuardaIntorno.SensibilitaUtente;
            sldVisuale.SetValueWithoutNotify(salvata);
            AggiornaTestoVisuale(salvata);
        }

        private void AggiornaTestoVisuale(float valore)
        {
            if (txtVisuale == null) return;
            string livello = valore < 0.8f ? "Lenta" : valore > 1.25f ? "Veloce" : "Normale";
            txtVisuale.text = $"{livello} · ×{valore.ToString("0.0", Italiano)}";
        }

        private void CursoreSpostato(Parametro parametro, VoceCursore voce, float valore)
        {
            voce.txtValore.text = Percentuale(valore);
            if (aggiornandoDaAmbiente || !pronta || !scena.HasValue) return;

            inAttesa[parametro] = valore;

            // Regola dei contratti: un intervento manuale sospende gli adattamenti fino a riattivazione
            if (adattamento)
            {
                adattamento = false;
                tglAdattamento.SetIsOnWithoutNotify(false);
                txtNota.text = "Adattamento in pausa perché hai regolato tu. Riattivalo quando vuoi.";
            }
        }

        private void InviaInAttesa()
        {
            prossimoInvio = Time.unscaledTime + intervalloInvio;
            if (azioni == null || !scena.HasValue) { inAttesa.Clear(); return; }

            foreach (var coppia in inAttesa)
                azioni.RegolaManualmente(scena.Value, coppia.Key, coppia.Value);
            inAttesa.Clear();
        }

        private void CambiaAdattamento(bool attivo)
        {
            if (azioni == null) return;
            if (inAttesa.Count > 0) InviaInAttesa(); // prima le regolazioni manuali, poi il nuovo stato
            adattamento = attivo;
            azioni.Adattamento(attivo);
            txtNota.text = attivo ? "La stanza si adatterà gradualmente a come ti senti." : string.Empty;
        }

        private void ImpostaCursoriAttivi(bool attivi)
        {
            foreach (var voce in cursori) voce.slider.interactable = attivi;
        }

        private void MostraComandi(bool mostra)
        {
            comandi.SetActive(mostra);
            btnMostra.gameObject.SetActive(!mostra);
        }

        private static string Percentuale(double valore) => $"{Mathf.RoundToInt((float)valore * 100f)}%";
    }
}
