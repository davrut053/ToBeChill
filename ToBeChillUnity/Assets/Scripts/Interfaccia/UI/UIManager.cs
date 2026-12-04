using System;
using UnityEngine;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Persistence;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("Pannelli")]
        [SerializeField] private AccountPanelUI accountPanel;
        [SerializeField] private QuestionarioPanelUI questionarioPanel;
        [SerializeField] private ConsensoPanelUI consensoPanel;

        [Header("Processo AI (blocco 1)")]
        [SerializeField] private GestoreProcessoAI processoAIReale;
        [Tooltip("Usa un processo finto che conta avvii e arresti: nessuna webcam, nessun Python.")]
        [SerializeField] private bool usaProcessoFittizio = false;
        [SerializeField] private string hostAI = "127.0.0.1";
        [SerializeField] private int portaAI = 5055;

        private IAzioniSessione azioniSessione;
        private IProcessoAI processoAI;
        private ProfiloUtente profiloCorrente;

        /// <summary>Esito del consenso per la sessione corrente (null = non ancora scelto).</summary>
        public bool? ConsensoWebcam { get; private set; }

        private void Awake()
        {
            azioniSessione = new MockDecisioni();
            processoAI = usaProcessoFittizio || processoAIReale == null
                ? new ProcessoAIFittizio()
                : processoAIReale;
            if (!usaProcessoFittizio && processoAIReale == null)
                Debug.LogWarning("[UIManager] GestoreProcessoAI non collegato: uso il processo fittizio.");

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
            if (processoAI is GestoreProcessoAI reale) reale.OnProcessoTerminato += GestisciProcessoTerminato;
        }

        private void Start()
        {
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
            if (processoAI is GestoreProcessoAI reale) reale.OnProcessoTerminato -= GestisciProcessoTerminato;

            // Fine sessione: il processo AI non deve sopravvivere all'interfaccia
            processoAI?.ArrestaAI();
        }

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
            MostraSolo(accountPanel.gameObject);
        }

        private void GestisciPreferenzeSalvate(ProfiloUtente profilo)
        {
            profiloCorrente = profilo;
            azioniSessione.Preferenze(profilo.sceneEscluse, profilo.stimoliEsclusi);

            if (consensoPanel != null) MostraSolo(consensoPanel.gameObject);
            else Debug.Log("[UIManager] Preferenze salvate. Panel_Consenso non collegato.");
        }

        // ---------- Consenso webcam (contratto 3 -> 1) ----------

        private void GestisciConsensoDato()
        {
            try
            {
                processoAI.AvviaAI(hostAI, portaAI);
                ConsensoWebcam = true;
                consensoPanel.MostraMessaggio("Webcam autorizzata. Analisi avviata.");
                // TODO blocco 2: aprire qui il ricevitore UDP sulla stessa porta (stato segnale: attesa).
                Debug.Log("[UIManager] Consenso dato, processo AI avviato. Prossimo pannello: Menu.");
            }
            catch (Exception e)
            {
                ConsensoWebcam = null;
                Debug.LogWarning($"[UIManager] Avvio dell'AI non riuscito: {e.Message}");
                consensoPanel.MostraErrore("Non è stato possibile avviare l'analisi della webcam. Puoi riprovare o continuare senza.");
            }
        }

        private void GestisciConsensoRifiutato()
        {
            processoAI.ArrestaAI(); // nessun effetto se non era avviato
            ConsensoWebcam = false;
            consensoPanel.MostraMessaggio("Proseguirai senza webcam: scegli e regoli tu gli ambienti.");
            Debug.Log("[UIManager] Consenso rifiutato: modalità manuale. Prossimo pannello: Menu.");
        }

        private void GestisciIndietroDaConsenso()
        {
            if (profiloCorrente != null) questionarioPanel.CaricaProfilo(profiloCorrente);
            MostraSolo(questionarioPanel.gameObject);
        }

        private void GestisciProcessoTerminato(int codice, bool atteso)
        {
            if (atteso) return;
            ConsensoWebcam = null;
            if (consensoPanel != null && consensoPanel.gameObject.activeInHierarchy)
            {
                consensoPanel.MostraErrore(
                    "La webcam si è interrotta. Controlla che non sia usata da un'altra app e che Windows " +
                    "consenta l'accesso alla fotocamera, poi riprova o continua senza.");
            }
        }

        // ---------------------------------------------------------------------

        private void MostraSolo(GameObject target)
        {
            if (accountPanel != null) accountPanel.gameObject.SetActive(target == accountPanel.gameObject);
            if (questionarioPanel != null) questionarioPanel.gameObject.SetActive(target == questionarioPanel.gameObject);
            if (consensoPanel != null) consensoPanel.gameObject.SetActive(target == consensoPanel.gameObject);
        }
    }
}
