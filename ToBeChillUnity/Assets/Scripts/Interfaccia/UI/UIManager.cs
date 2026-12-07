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

        [Header("Sessione")]
        [SerializeField] private SessioneUtente sessione;
        [SerializeField] private NotificheUI notifiche;

        private ProfiloUtente profiloCorrente;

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
            // Da collegare al pannello del video tutorial (requisito "Video tutorial").
            Debug.Log("[UIManager] Richiesto il tutorial. Pannello da collegare: Panel_Tutorial.");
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
            sessione.Azioni.EntraManualmente(scena);
            menuPanel.MostraMessaggio($"Ingresso in {TestiUI.NomeScena(scena)}...");
            // TODO: mostrare i comandi della stanza (cursori, adattamento, torna al menu).
            Debug.Log($"[UIManager] Ingresso manuale: {scena}. Pannello da collegare: comandi della stanza.");
        }

        private void GestisciPropostaAccettata(Scena scena)
        {
            if (menuPanel != null && menuPanel.gameObject.activeInHierarchy)
                menuPanel.MostraMessaggio($"Ingresso in {TestiUI.NomeScena(scena)}...");
            Debug.Log($"[UIManager] Proposta accettata: {scena}. Pannello da collegare: comandi della stanza.");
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
            // TODO: pannello di feedback facoltativo prima della chiusura (requisito "Feedback").
            sessione.Termina();
            profiloCorrente = null;
            MostraSolo(accountPanel.gameObject);
        }

        private void GestisciWebcamInterrotta()
        {
            const string testo = "La webcam si è interrotta. Controlla che non sia usata da un'altra app e che Windows " +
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
        }

        // ---------------------------------------------------------------------

        private void MostraSolo(GameObject target)
        {
            if (accountPanel != null) accountPanel.gameObject.SetActive(target == accountPanel.gameObject);
            if (questionarioPanel != null) questionarioPanel.gameObject.SetActive(target == questionarioPanel.gameObject);
            if (consensoPanel != null) consensoPanel.gameObject.SetActive(target == consensoPanel.gameObject);
            if (menuPanel != null) menuPanel.gameObject.SetActive(target == menuPanel.gameObject);
        }
    }
}
