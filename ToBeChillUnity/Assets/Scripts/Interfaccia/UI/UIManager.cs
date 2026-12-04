using UnityEngine;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Persistence;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.UI
{
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private AccountPanelUI accountPanel;
        [SerializeField] private QuestionarioPanelUI questionarioPanel;
        [SerializeField] private GameObject panelConsenso; // Da collegare nel prossimo step

        private IAzioniSessione azioniSessione;

        private void Awake()
        {
            azioniSessione = new MockDecisioni();

            accountPanel.OnAccountPronto += GestisciAccountPronto;
            accountPanel.OnRichiestaTutorial += GestisciRichiestaTutorial;
            questionarioPanel.OnPreferenzeSalvate += GestisciPreferenzeSalvate;
            questionarioPanel.OnIndietro += GestisciIndietroDaQuestionario;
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
        }

        private void GestisciAccountPronto(ProfiloUtente profilo)
        {
            questionarioPanel.CaricaProfilo(profilo);
            MostraSolo(questionarioPanel.gameObject);
        }

        private void GestisciIndietroDaQuestionario()
        {
            MostraSolo(accountPanel.gameObject);
        }

        private void GestisciRichiestaTutorial()
        {
            // Da collegare al pannello del video tutorial (requisito "Video tutorial").
            Debug.Log("[UIManager] Richiesto il tutorial. Pannello da collegare: Panel_Tutorial.");
        }

        private void GestisciPreferenzeSalvate(ProfiloUtente profilo)
        {
            azioniSessione.Preferenze(profilo.sceneEscluse, profilo.stimoliEsclusi);

            if (panelConsenso != null)
            {
                MostraSolo(panelConsenso);
            }
            else
            {
                Debug.Log("[UIManager] Preferenze salvate. Prossimo pannello da collegare: Panel_Consenso.");
            }
        }

        private void MostraSolo(GameObject target)
        {
            if (accountPanel != null) accountPanel.gameObject.SetActive(target == accountPanel.gameObject);
            if (questionarioPanel != null) questionarioPanel.gameObject.SetActive(target == questionarioPanel.gameObject);
            if (panelConsenso != null) panelConsenso.SetActive(target == panelConsenso);
        }
    }
}
