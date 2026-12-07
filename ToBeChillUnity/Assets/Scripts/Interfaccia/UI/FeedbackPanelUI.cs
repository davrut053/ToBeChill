using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Interfaccia.Persistence;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Feedback facoltativo a fine sessione. Compare dopo "Esci", quando la webcam è già spenta.
    /// Domande: come ci si sente rispetto a inizio sessione; se la webcam è stata usata, quanto sono
    /// stati utili suggerimenti e adattamenti; un commento libero. "Salta" non salva nulla.
    /// </summary>
    public class FeedbackPanelUI : MonoBehaviour
    {
        [Serializable]
        public class Scelta
        {
            public Toggle toggle;
            public string valore; // per l'umore: da "-2" a "2"; per gli automatismi: "si", "in_parte"...
        }

        [Header("Domande")]
        [SerializeField] private List<Scelta> scelteUmore = new List<Scelta>();
        [SerializeField] private GameObject gruppoAutomatismi;
        [SerializeField] private List<Scelta> scelteAutomatismi = new List<Scelta>();
        [SerializeField] private TMP_InputField inputCommento;

        [Header("Testi e pulsanti")]
        [SerializeField] private TMP_Text txtNota;
        [SerializeField] private Button btnInvia;
        [SerializeField] private Button btnSalta;

        /// <summary>Feedback inviato o saltato: si torna alla scelta dell'account.</summary>
        public event Action OnConcluso;

        private string idSessione;
        private string utente;
        private bool webcamUsata;
        private TMP_Text etichettaInvia;

        private void Awake()
        {
            btnInvia.onClick.AddListener(Invia);
            btnSalta.onClick.AddListener(() => OnConcluso?.Invoke());
            foreach (var s in scelteUmore) s.toggle.onValueChanged.AddListener(_ => AggiornaInvia());
            foreach (var s in scelteAutomatismi) s.toggle.onValueChanged.AddListener(_ => AggiornaInvia());
            inputCommento.onValueChanged.AddListener(_ => AggiornaInvia());
            etichettaInvia = btnInvia.GetComponentInChildren<TMP_Text>(true);
        }

        private void OnDestroy()
        {
            btnInvia.onClick.RemoveAllListeners();
            btnSalta.onClick.RemoveAllListeners();
            foreach (var s in scelteUmore) s.toggle.onValueChanged.RemoveAllListeners();
            foreach (var s in scelteAutomatismi) s.toggle.onValueChanged.RemoveAllListeners();
            inputCommento.onValueChanged.RemoveAllListeners();
        }

        /// <summary>Prepara il pannello per la sessione appena chiusa.</summary>
        public void Mostra(string sessione, string nomeUtente, bool webcamUsataInSessione)
        {
            idSessione = sessione;
            utente = nomeUtente;
            webcamUsata = webcamUsataInSessione;

            foreach (var s in scelteUmore) s.toggle.SetIsOnWithoutNotify(false);
            foreach (var s in scelteAutomatismi) s.toggle.SetIsOnWithoutNotify(false);
            inputCommento.SetTextWithoutNotify(string.Empty);

            // La domanda sugli automatismi ha senso solo se la webcam è stata usata
            gruppoAutomatismi.SetActive(webcamUsata);
            txtNota.text = webcamUsata
                ? "La webcam è già spenta. Le risposte restano su questo computer."
                : "Le risposte restano su questo computer.";

            AggiornaInvia();
        }

        private void AggiornaInvia()
        {
            // Si può inviare appena c'è almeno una risposta
            bool qualcosa = Selezionata(scelteUmore) != null
                            || (webcamUsata && Selezionata(scelteAutomatismi) != null)
                            || !string.IsNullOrWhiteSpace(inputCommento.text);
            btnInvia.interactable = qualcosa;
            if (etichettaInvia != null) etichettaInvia.alpha = qualcosa ? 1f : 0.55f;
        }

        private void Invia()
        {
            string umore = Selezionata(scelteUmore);
            int? valoreUmore = int.TryParse(umore, out int u) ? u : (int?)null;
            string automatismi = webcamUsata ? Selezionata(scelteAutomatismi) : null;

            ArchivioFeedback.Salva(idSessione, utente, valoreUmore, webcamUsata, automatismi, inputCommento.text);
            OnConcluso?.Invoke();
        }

        private static string Selezionata(List<Scelta> scelte)
        {
            foreach (var s in scelte)
                if (s.toggle != null && s.toggle.isOn) return s.valore;
            return null;
        }
    }
}
