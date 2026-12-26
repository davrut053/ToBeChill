using System;
using UnityEngine;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Persistence;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Navigazione tra i pannelli. La sessione (blocco 2, processo AI) è gestita da SessioneUtente.
    /// Flusso: Account -> Questionario -> Consenso -> Menu. Dal menu: stanze, webcam, preferenze, uscita.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Pannelli")]
        [SerializeField] private AccountPanelUI accountPanel;
        [SerializeField] private QuestionarioPanelUI questionarioPanel;
        [SerializeField] private ConsensoPanelUI consensoPanel;
        [SerializeField] private MenuPanelUI menuPanel;
        [SerializeField] private StanzaPanelUI stanzaPanel;
        [SerializeField] private FeedbackPanelUI feedbackPanel;
        [SerializeField] private TutorialPanelUI tutorialPanel;
        [Tooltip("Sfondo dell'interfaccia (bg_Ambiente): nascosto quando si è dentro una stanza 3D.")]
        [SerializeField] private GameObject sfondoInterfaccia;

        [Header("Sessione")]
        [SerializeField] private SessioneUtente sessione;
        [SerializeField] private NotificheUI notifiche;

        private ProfiloUtente profiloCorrente;
        private GameObject pannelloPrimaDelTutorial;

        private void Awake()
        {
            accountPanel.OnAccountPronto += GestisciAccountPronto;
            accountPanel.OnRichiestaTutorial += GestisciRichiestaTutorial;
            questionarioPanel.OnPreferenzeSalvate += GestisciPreferenzeSalvate;
            questionarioPanel.OnIndietro += GestisciIndietroDaQuestionario;

            if (consensoPanel != null)
            {
                consensoPanel.OnConsensoDato += GestisciConsensoDato;
                consensoPanel.OnConsensoRifiutato += GestisciConsensoRifiutato;
                consensoPanel.OnIndietro += GestisciIndietroDaConsenso;
            }
            if (menuPanel != null)
            {
                menuPanel.OnEntraStanza += GestisciEntraStanza;
                menuPanel.OnCambiaWebcam += GestisciCambiaWebcam;
                menuPanel.OnModificaPreferenze += GestisciModificaPreferenze;
                menuPanel.OnTutorial += GestisciRichiestaTutorial;
                menuPanel.OnEsci += GestisciEsci;
            }
            if (stanzaPanel != null) stanzaPanel.OnTornaAlMenu += GestisciTornaAlMenu;
            if (feedbackPanel != null) feedbackPanel.OnConcluso += GestisciFeedbackConcluso;
            if (tutorialPanel != null) tutorialPanel.OnChiudi += GestisciChiusuraTutorial;
            if (sessione != null) sessione.OnWebcamInterrotta += GestisciWebcamInterrotta;
            if (notifiche != null) notifiche.OnPropostaAccettata += GestisciPropostaAccettata;
        }

        private void Start()
        {
            if (sessione == null) Debug.LogError("[UIManager] SessioneUtente non collegata.");
            MostraSolo(accountPanel.gameObject);
        }

        private void OnDestroy()
        {
            accountPanel.OnAccountPronto -= GestisciAccountPronto;
            accountPanel.OnRichiestaTutorial -= GestisciRichiestaTutorial;
            questionarioPanel.OnPreferenzeSalvate -= GestisciPreferenzeSalvate;
            questionarioPanel.OnIndietro -= GestisciIndietroDaQuestionario;

            if (consensoPanel != null)
            {
                consensoPanel.OnConsensoDato -= GestisciConsensoDato;
                consensoPanel.OnConsensoRifiutato -= GestisciConsensoRifiutato;
                consensoPanel.OnIndietro -= GestisciIndietroDaConsenso;
            }
            if (menuPanel != null)
            {
                menuPanel.OnEntraStanza -= GestisciEntraStanza;
                menuPanel.OnCambiaWebcam -= GestisciCambiaWebcam;
                menuPanel.OnModificaPreferenze -= GestisciModificaPreferenze;
                menuPanel.OnTutorial -= GestisciRichiestaTutorial;
                menuPanel.OnEsci -= GestisciEsci;
            }
            if (stanzaPanel != null) stanzaPanel.OnTornaAlMenu -= GestisciTornaAlMenu;
            if (feedbackPanel != null) feedbackPanel.OnConcluso -= GestisciFeedbackConcluso;
            if (tutorialPanel != null) tutorialPanel.OnChiudi -= GestisciChiusuraTutorial;
            if (sessione != null) sessione.OnWebcamInterrotta -= GestisciWebcamInterrotta;
            if (notifiche != null) notifiche.OnPropostaAccettata -= GestisciPropostaAccettata;
        }

        private bool SessioneAttiva => sessione != null && sessione.Attiva;

        // ---------- Account e questionario ----------

        private void GestisciAccountPronto(ProfiloUtente profilo)
        {
            profiloCorrente = profilo;
            questionarioPanel.CaricaProfilo(profilo);
            MostraSolo(questionarioPanel.gameObject);
        }

        private void GestisciRichiestaTutorial()
        {
            if (tutorialPanel == null)
            {
                Debug.Log("[UIManager] Panel_Tutorial non collegato.");
                return;
            }
            // Si ricorda da dove si arriva (account o menu) per tornarci alla chiusura
            pannelloPrimaDelTutorial = menuPanel != null && menuPanel.gameObject.activeInHierarchy
                ? menuPanel.gameObject
                : accountPanel.gameObject;
            MostraSolo(tutorialPanel.gameObject);
            tutorialPanel.Apri();
        }

        private void GestisciChiusuraTutorial()
        {
            if (menuPanel != null && pannelloPrimaDelTutorial == menuPanel.gameObject) MostraMenu();
            else MostraSolo(accountPanel.gameObject);
        }

        private void GestisciIndietroDaQuestionario()
        {
            // Aperto dal menu: si torna al menu senza cambiare nulla
            if (SessioneAttiva) MostraMenu();
            else MostraSolo(accountPanel.gameObject);
        }

        private void GestisciPreferenzeSalvate(ProfiloUtente profilo)
        {
            profiloCorrente = profilo;

            if (SessioneAttiva)
            {
                sessione.AggiornaPreferenze(profilo);
                MostraMenu();
                menuPanel.MostraMessaggio("Preferenze aggiornate.");
                return;
            }

            if (consensoPanel != null) MostraSolo(consensoPanel.gameObject);
            else Debug.Log("[UIManager] Preferenze salvate. Panel_Consenso non collegato.");
        }

        // ---------- Consenso webcam ----------

        private void GestisciConsensoDato()
        {
            try
            {
                sessione.Avvia(profiloCorrente, consenso: true);
                MostraMenu();
            }
            catch (Exception e)
            {
                // La sessione resta aperta in modalità manuale: si può riprovare o continuare senza
                Debug.LogWarning($"[UIManager] Avvio della webcam non riuscito: {e.Message}");
                consensoPanel.MostraErrore("Non è stato possibile avviare l'analisi della webcam. Puoi riprovare o continuare senza.");
            }
        }

        private void GestisciConsensoRifiutato()
        {
            try
            {
                sessione.Avvia(profiloCorrente, consenso: false);
                MostraMenu();
            }
            catch (Exception e)
            {
                Debug.LogError($"[UIManager] Apertura della sessione non riuscita: {e}");
                consensoPanel.MostraErrore("Qualcosa non ha funzionato nell'avvio della sessione. Riprova.");
            }
        }

        private void GestisciIndietroDaConsenso()
        {
            if (profiloCorrente != null) questionarioPanel.CaricaProfilo(profiloCorrente);
            MostraSolo(questionarioPanel.gameObject);
        }

        // ---------- Menu ----------

        private void MostraMenu()
        {
            if (menuPanel == null)
            {
                Debug.Log("[UIManager] Panel_Menu non collegato.");
                return;
            }
            MostraSolo(menuPanel.gameObject);
            menuPanel.Mostra(sessione.Profilo ?? profiloCorrente, sessione.WebcamAttiva);
        }

        private void GestisciEntraStanza(Scena scena)
        {
            MostraStanza(scena, ingressoManuale: true); // prima il pannello, così riceve lo StatoAmbiente
            sessione.Azioni.EntraManualmente(scena);
        }

        private void GestisciTornaAlMenu()
        {
            sessione.Azioni.EsciScena();
            MostraMenu();
        }

        private void GestisciPropostaAccettata(Scena scena)
        {
            // Il blocco 2 ha già chiesto l'ingresso al blocco 4 (Accetta)
            MostraStanza(scena, ingressoManuale: false);
        }

        private void MostraStanza(Scena scena, bool ingressoManuale)
        {
            if (stanzaPanel == null)
            {
                menuPanel.MostraMessaggio($"Ingresso in {TestiUI.NomeScena(scena)}...");
                Debug.Log("[UIManager] Panel_Stanza non collegato.");
                return;
            }
            MostraSolo(stanzaPanel.gameObject);
            stanzaPanel.Apri(scena, sessione.Azioni, sessione.WebcamAttiva, ingressoManuale, sessione.Profilo ?? profiloCorrente);
        }

        private void GestisciCambiaWebcam(bool accendi)
        {
            try
            {
                sessione.CambiaConsenso(accendi);
                menuPanel.AggiornaWebcam(sessione.WebcamAttiva);
                menuPanel.MostraMessaggio(accendi ? "Webcam accesa." : "Webcam spenta. Puoi riaccenderla quando vuoi.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[UIManager] Cambio del consenso non riuscito: {e.Message}");
                menuPanel.AggiornaWebcam(sessione.WebcamAttiva);
                menuPanel.MostraMessaggio("Non è stato possibile accendere la webcam. Continui in modalità manuale.", errore: true);
            }
        }

        private void GestisciModificaPreferenze()
        {
            questionarioPanel.CaricaProfilo(sessione.Profilo ?? profiloCorrente);
            MostraSolo(questionarioPanel.gameObject);
        }

        private void GestisciEsci()
        {
            // Dati della sessione letti prima di chiuderla: Termina li azzera
            string id = sessione.IdSessione;
            string utente = (sessione.Profilo ?? profiloCorrente)?.nomeUtente;
            bool webcamUsata = sessione.WebcamUsata;

            // Prima si chiude tutto (webcam spenta, ricevitore chiuso), poi il feedback facoltativo
            sessione.Termina();

            if (feedbackPanel != null)
            {
                MostraSolo(feedbackPanel.gameObject);
                feedbackPanel.Mostra(id, utente, webcamUsata);
            }
            else
            {
                GestisciFeedbackConcluso();
            }
        }

        private void GestisciFeedbackConcluso()
        {
            profiloCorrente = null;
            MostraSolo(accountPanel.gameObject);
        }

        private void GestisciWebcamInterrotta()
        {
            string motivo = sessione != null ? sessione.MotivoInterruzione : null;
            string testo = motivo != null
                ? $"La webcam si è fermata. {motivo} Intanto prosegui in modalità manuale."
                : "La webcam si è interrotta. Controlla che non sia usata da un'altra app e che Windows " +
                  "consenta l'accesso alla fotocamera. Intanto prosegui in modalità manuale.";
            if (menuPanel != null && menuPanel.gameObject.activeInHierarchy)
            {
                menuPanel.AggiornaWebcam(false);
                menuPanel.MostraMessaggio(testo, errore: true);
            }
            else if (consensoPanel != null && consensoPanel.gameObject.activeInHierarchy)
            {
                consensoPanel.MostraErrore(testo);
            }
            else if (stanzaPanel != null && stanzaPanel.gameObject.activeInHierarchy)
            {
                stanzaPanel.WebcamInterrotta();
            }
        }

        // ---------------------------------------------------------------------

        private void MostraSolo(GameObject target)
        {
            if (accountPanel != null) accountPanel.gameObject.SetActive(target == accountPanel.gameObject);
            if (questionarioPanel != null) questionarioPanel.gameObject.SetActive(target == questionarioPanel.gameObject);
            if (consensoPanel != null) consensoPanel.gameObject.SetActive(target == consensoPanel.gameObject);
            if (menuPanel != null) menuPanel.gameObject.SetActive(target == menuPanel.gameObject);
            if (stanzaPanel != null) stanzaPanel.gameObject.SetActive(target == stanzaPanel.gameObject);
            if (feedbackPanel != null) feedbackPanel.gameObject.SetActive(target == feedbackPanel.gameObject);
            if (tutorialPanel != null) tutorialPanel.gameObject.SetActive(target == tutorialPanel.gameObject);

            // Dentro una stanza si vede la scena 3D: niente sfondo dell'interfaccia
            bool inStanza = stanzaPanel != null && target == stanzaPanel.gameObject;
            if (sfondoInterfaccia != null) sfondoInterfaccia.SetActive(!inStanza);
        }
    }
}
