using System;
using System.Collections.Generic;
using UnityEngine;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;
using ToBeChill.Interfaccia.Persistence;
using ToBeChill.Interfaccia.UI;

namespace ToBeChill.Interfaccia.Session
{
    /// <summary>
    /// Ciclo di vita della sessione dal lato del blocco 3.
    /// Ordine richiesto dal blocco 2 (README Decisioni):
    ///   apertura  -> IniziaSessione(consenso) -> Preferenze -> (solo con consenso) AvviaAI
    ///   chiusura  -> ArrestaAI -> FineSessione
    /// Per cambiare il consenso a sessione in corso si chiude e si riapre ("fermare il vecchio
    /// produttore, riaprire la sessione di ricezione e azzerare il contatore", contracts/LEGGIMI.md).
    /// Deve stare su un oggetto sempre attivo, insieme a DecisionUnityAdapter.
    /// </summary>
    public class SessioneUtente : MonoBehaviour
    {
        [Header("Blocco 2 · Decisioni")]
        [Tooltip("Vuoto = MockDecisioni (registra le chiamate in Console, nessun ricevitore).")]
        [SerializeField] private DecisionUnityAdapter decisioni;

        [Header("Blocco 1 · Processo AI")]
        [SerializeField] private GestoreProcessoAI processoAIReale;
        [Tooltip("Processo finto che conta avvii e arresti: nessuna webcam, nessun Python. " +
                 "Con il ricevitore vero si può alimentare il segnale con: python contracts/v12/simula.py invia")]
        [SerializeField] private bool usaProcessoFittizio = false;
        [SerializeField] private string host = "127.0.0.1";
        [SerializeField] private int porta = 5055;

        [Header("Blocco 4 · Ambiente")]
        [Tooltip("Lo stesso gestore collegato a DecisionUnityAdapter, con supporto alle sottoscrizioni.")]
        [SerializeField] private MonoBehaviour gestoreAmbiente;
        [Tooltip("Componenti del blocco 3 che ricevono StatoAmbiente e ModificaApplicata (pannello stanza, registro).")]
        [SerializeField] private List<MonoBehaviour> ascoltatoriAmbiente = new List<MonoBehaviour>();

        [Header("Blocco 3 · Notifiche")]
        [SerializeField] private NotificheUI notifiche;

        /// <summary>La webcam si è fermata da sola: la sessione prosegue in modalità manuale.</summary>
        public event Action OnWebcamInterrotta;

        /// <summary>Causa dell'ultima interruzione della webcam, se il blocco 1 l'ha indicata (altrimenti null).</summary>
        public string MotivoInterruzione { get; private set; }

        public IAzioniSessione Azioni { get; private set; }
        public ProfiloUtente Profilo { get; private set; }
        public bool Attiva { get; private set; }
        public bool WebcamAttiva { get; private set; }

        /// <summary>
        /// Identificativo della sessione utente (per il registro). Resta lo stesso se la webcam viene
        /// spenta e riaccesa: cambia solo con una nuova sessione (Avvia) e si azzera con Termina.
        /// </summary>
        public string IdSessione { get; private set; }

        /// <summary>La webcam è stata accesa almeno una volta in questa sessione (per il feedback).</summary>
        public bool WebcamUsata { get; private set; }

        private IProcessoAI processo;
        private readonly List<IEventiAmbiente> iscrittiAmbiente = new List<IEventiAmbiente>();

        private void Awake()
        {
            Azioni = decisioni != null ? decisioni : new MockDecisioni();
            if (decisioni == null)
                Debug.LogWarning("[Sessione] DecisionUnityAdapter non collegato: uso MockDecisioni.");

            processo = usaProcessoFittizio || processoAIReale == null
                ? new ProcessoAIFittizio()
                : processoAIReale;
            if (processo is GestoreProcessoAI reale) reale.OnProcessoTerminato += GestisciProcessoTerminato;
        }

        private void Start()
        {
            // Il motore dell'ambiente viene creato in Awake.
            if (gestoreAmbiente == null || !(gestoreAmbiente is ISottoscrizioniAmbiente sottoscrizioni))
            {
                Debug.LogWarning("[Sessione] Collegare un gestore che implementa ISottoscrizioniAmbiente.");
                return;
            }

            if (decisioni != null) IscriviAllAmbiente(sottoscrizioni, decisioni);
            foreach (var componente in ascoltatoriAmbiente)
            {
                if (componente == null) continue;
                if (componente is IEventiAmbiente ascoltatore) IscriviAllAmbiente(sottoscrizioni, ascoltatore);
                else Debug.LogWarning($"[Sessione] {componente.name} non implementa IEventiAmbiente.");
            }
        }

        private void IscriviAllAmbiente(ISottoscrizioniAmbiente sottoscrizioni, IEventiAmbiente ascoltatore)
        {
            if (iscrittiAmbiente.Contains(ascoltatore)) return;
            sottoscrizioni.Registra(ascoltatore);
            iscrittiAmbiente.Add(ascoltatore);
        }

        private void OnDestroy()
        {
            if (processo is GestoreProcessoAI reale) reale.OnProcessoTerminato -= GestisciProcessoTerminato;
            if (gestoreAmbiente != null && gestoreAmbiente is ISottoscrizioniAmbiente sottoscrizioni)
                foreach (var ascoltatore in iscrittiAmbiente)
                    sottoscrizioni.Rimuovi(ascoltatore);
            Termina();
        }

        private void OnApplicationQuit() => Termina();

        // ---------------------------------------------------------------------
        // API per UIManager
        // ---------------------------------------------------------------------

        /// <summary>
        /// Apre una nuova sessione per il profilo. Se il consenso è dato ma l'AI non parte,
        /// la sessione resta aperta in modalità manuale e l'eccezione viene rilanciata.
        /// </summary>
        public void Avvia(ProfiloUtente profilo, bool consenso)
        {
            Termina();
            Profilo = profilo ?? throw new ArgumentNullException(nameof(profilo));
            IdSessione = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            WebcamUsata = false;
            Apri(consenso);
        }

        /// <summary>Accende o spegne la webcam a sessione in corso (revoca o nuovo consenso).</summary>
        public void CambiaConsenso(bool consenso)
        {
            if (!Attiva) throw new InvalidOperationException("Nessuna sessione attiva.");
            if (consenso == WebcamAttiva) return;
            var stanza = decisioni != null ? decisioni.ScenaDaRipristinare : null;
            Chiudi();
            try
            {
                Apri(consenso);
            }
            finally
            {
                RipristinaStanza(stanza);
            }
        }

        /// <summary>Preferenze modificate dal menu: il blocco 2 sostituisce l'intero insieme.</summary>
        public void AggiornaPreferenze(ProfiloUtente profilo)
        {
            Profilo = profilo;
            if (Attiva) InviaPreferenze();
        }

        /// <summary>Fine sessione: esce dalla stanza, ferma la webcam e chiude il ricevitore.</summary>
        public void Termina()
        {
            if (Attiva || WebcamAttiva)
            {
                if (decisioni != null) decisioni.EsciScena();
                Chiudi();
            }
            else processo?.ArrestaAI();
            IdSessione = null;
            if (notifiche != null) notifiche.Nascondi();
        }

        // ---------------------------------------------------------------------

        private void Apri(bool consenso)
        {
            try
            {
                ApriInterno(consenso);
            }
            catch
            {
                Chiudi();
                if (consenso) ApriInterno(false); // ripiego: sessione manuale, senza ricevitore né webcam
                throw;
            }
        }

        private void ApriInterno(bool consenso)
        {
            // 1. Sessione di ricezione (il listener UDP parte solo con il consenso)
            if (decisioni != null) decisioni.IniziaSessione(consenso, porta);
            Attiva = true;

            // 2. Preferenze, dopo l'apertura: FineSessione del blocco 2 le azzera
            InviaPreferenze();

            if (decisioni == null && notifiche != null)
                notifiche.StatoSegnale(consenso ? Segnale.attesa : Segnale.disabilitato, "fittizio");

            // 3. Produttore AI, solo dopo che il ricevitore è in ascolto
            if (consenso)
            {
                processo.AvviaAI(host, porta);
                WebcamAttiva = true;
                WebcamUsata = true;
            }
        }

        private void Chiudi()
        {
            processo?.ArrestaAI();                      // prima il produttore: libera la webcam
            if (decisioni != null) decisioni.FineSessione();
            Attiva = false;
            WebcamAttiva = false;
        }

        private void InviaPreferenze()
        {
            Azioni.Preferenze(
                Profilo?.sceneEscluse ?? Array.Empty<Scena>(),
                Profilo?.stimoliEsclusi ?? Array.Empty<string>());
        }

        private void GestisciProcessoTerminato(int codice, bool atteso)
        {
            if (atteso || !WebcamAttiva) return;
            MotivoInterruzione = processo is GestoreProcessoAI reale ? reale.MotivoUltimaChiusura : null;
            Debug.LogWarning($"[Sessione] Webcam interrotta (codice {codice}): proseguo in modalità manuale.");
            var stanza = decisioni != null ? decisioni.ScenaDaRipristinare : null;
            Chiudi();
            ApriInterno(false);
            RipristinaStanza(stanza);
            OnWebcamInterrotta?.Invoke();
        }

        private void RipristinaStanza(Scena? stanza)
        {
            if (Attiva && stanza.HasValue) Azioni.EntraManualmente(stanza.Value);
        }
    }
}
