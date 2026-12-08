using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Interfaccia.Persistence;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Secondo passo dell'onboarding. Domanda in positivo: l'utente sceglie cosa VUOLE
    /// (toggle attivo = incluso). Nel profilo restano salvate le esclusioni, come prima.
    /// </summary>
    public class QuestionarioPanelUI : MonoBehaviour
    {
        [Header("Ambienti (attivo = incluso)")]
        [SerializeField, FormerlySerializedAs("tglEscludiForesta")] private Toggle tglForesta;
        [SerializeField, FormerlySerializedAs("tglEscludiGiardinoZen")] private Toggle tglGiardinoZen;
        [SerializeField, FormerlySerializedAs("tglEscludiCieloStellato")] private Toggle tglCieloStellato;
        [SerializeField, FormerlySerializedAs("tglEscludiPratoAlba")] private Toggle tglPratoAlba;

        [Header("Stimoli (attivo = incluso)")]
        [SerializeField, FormerlySerializedAs("tglEscludiLuciIntense")] private Toggle tglLuciIntense;
        [SerializeField, FormerlySerializedAs("tglEscludiAudioSecondario")] private Toggle tglAudioSecondario;
        [SerializeField, FormerlySerializedAs("tglEscludiAnimazioniRapide")] private Toggle tglAnimazioniRapide;

        [Header("Azioni")]
        [SerializeField] private Button btnSalva;
        [SerializeField] private Button btnIndietro;
        [SerializeField] private TMP_Text txtAvviso;

        public event Action<ProfiloUtente> OnPreferenzeSalvate;
        public event Action OnIndietro;

        private ProfiloUtente profiloCorrente;
        private TMP_Text etichettaSalva;

        private Toggle[] ToggleAmbienti => new[] { tglForesta, tglGiardinoZen, tglCieloStellato, tglPratoAlba };

        private void Awake()
        {
            btnSalva.onClick.AddListener(SalvaPreferenze);
            if (btnIndietro != null) btnIndietro.onClick.AddListener(() => OnIndietro?.Invoke());
            foreach (var t in ToggleAmbienti) t.onValueChanged.AddListener(_ => AggiornaValidazione());
            etichettaSalva = btnSalva.GetComponentInChildren<TMP_Text>(true);
        }

        private void OnDestroy()
        {
            btnSalva.onClick.RemoveListener(SalvaPreferenze);
            if (btnIndietro != null) btnIndietro.onClick.RemoveAllListeners();
            foreach (var t in ToggleAmbienti) if (t != null) t.onValueChanged.RemoveAllListeners();
        }

        public void CaricaProfilo(ProfiloUtente profilo)
        {
            profiloCorrente = profilo;

            var scene = new HashSet<Scena>(profilo.sceneEscluse ?? Array.Empty<Scena>());
            tglForesta.SetIsOnWithoutNotify(!scene.Contains(Scena.foresta));
            tglGiardinoZen.SetIsOnWithoutNotify(!scene.Contains(Scena.giardino_zen));
            tglCieloStellato.SetIsOnWithoutNotify(!scene.Contains(Scena.cielo_stellato));
            tglPratoAlba.SetIsOnWithoutNotify(!scene.Contains(Scena.prato_alba));

            var stimoli = new HashSet<string>(profilo.stimoliEsclusi ?? Array.Empty<string>());
            tglLuciIntense.SetIsOnWithoutNotify(!stimoli.Contains("luci_intense"));
            tglAudioSecondario.SetIsOnWithoutNotify(!stimoli.Contains("audio_secondario"));
            tglAnimazioniRapide.SetIsOnWithoutNotify(!stimoli.Contains("animazioni_rapide"));

            AggiornaValidazione();
        }

        /// <summary>Serve almeno un ambiente: altrimenti il sistema non avrebbe nulla da proporre.</summary>
        private void AggiornaValidazione()
        {
            bool almenoUno = false;
            foreach (var t in ToggleAmbienti) almenoUno |= t.isOn;

            btnSalva.interactable = almenoUno;
            if (etichettaSalva != null) etichettaSalva.alpha = almenoUno ? 1f : 0.55f;
            if (txtAvviso != null) txtAvviso.text = almenoUno ? string.Empty : "Lascia attivo almeno un ambiente.";
        }

        private void SalvaPreferenze()
        {
            if (profiloCorrente == null) return;

            var sceneEscluse = new List<Scena>();
            if (!tglForesta.isOn) sceneEscluse.Add(Scena.foresta);
            if (!tglGiardinoZen.isOn) sceneEscluse.Add(Scena.giardino_zen);
            if (!tglCieloStellato.isOn) sceneEscluse.Add(Scena.cielo_stellato);
            if (!tglPratoAlba.isOn) sceneEscluse.Add(Scena.prato_alba);
            if (sceneEscluse.Count == 4) return; // protetto anche dal pulsante disattivato

            var stimoliEsclusi = new List<string>();
            if (!tglLuciIntense.isOn) stimoliEsclusi.Add("luci_intense");
            if (!tglAudioSecondario.isOn) stimoliEsclusi.Add("audio_secondario");
            if (!tglAnimazioniRapide.isOn) stimoliEsclusi.Add("animazioni_rapide");

            profiloCorrente.sceneEscluse = sceneEscluse.ToArray();
            profiloCorrente.stimoliEsclusi = stimoliEsclusi.ToArray();

            LocalProfileStore.SalvaProfilo(profiloCorrente);
            OnPreferenzeSalvate?.Invoke(profiloCorrente);
        }
    }
}
