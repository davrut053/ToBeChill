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

        [Header("Modelli grafici degli stimoli")]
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
        private readonly Dictionary<string, Toggle> toggleStimoli = new Dictionary<string, Toggle>();

        private static readonly Dictionary<string, string> NomiStimoli = new Dictionary<string, string>
        {
            [CatalogoStimoli.Uccelli] = "Uccelli",
            [CatalogoStimoli.Insetti] = "Insetti",
            [CatalogoStimoli.Acqua] = "Acqua",
            [CatalogoStimoli.Vento] = "Vento",
            [CatalogoStimoli.Campanelli] = "Campanelli",
            [CatalogoStimoli.FruscioFoglie] = "Fruscio delle foglie",
            [CatalogoStimoli.Farfalle] = "Farfalle",
            [CatalogoStimoli.Lucciole] = "Lucciole",
            [CatalogoStimoli.Pesci] = "Pesci",
            [CatalogoStimoli.StelleCadenti] = "Stelle cadenti"
        };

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

            if (toggleStimoli.Count == 0) CreaToggleStimoli();
            var stimoli = new HashSet<string>(profilo.stimoliEsclusi ?? Array.Empty<string>());
            foreach (var voce in toggleStimoli)
                voce.Value.SetIsOnWithoutNotify(!stimoli.Contains(voce.Key));

            AggiornaValidazione();
        }

        private void CreaToggleStimoli()
        {
            // CaricaProfilo può essere chiamato mentre il pannello è ancora disattivato.
            var modello = tglLuciIntense;
            var elenco = modello.transform.parent;
            modello.gameObject.SetActive(false);
            tglAudioSecondario.gameObject.SetActive(false);
            tglAnimazioniRapide.gameObject.SetActive(false);

            var colonne = new GameObject("GruppiStimoli", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            colonne.transform.SetParent(elenco, false);
            var layout = colonne.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            CreaGruppoStimoli(colonne.transform, modello, "Suoni", CatalogoStimoli.Suoni);
            CreaGruppoStimoli(colonne.transform, modello, "Elementi in movimento", CatalogoStimoli.Movimento);
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)elenco);
        }

        private void CreaGruppoStimoli(Transform colonne, Toggle modello, string titolo, string[] ids)
        {
            var colonna = new GameObject(titolo, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            colonna.transform.SetParent(colonne, false);
            var layout = colonna.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 5f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            colonna.GetComponent<LayoutElement>().preferredWidth = 232f;

            var intestazione = Instantiate(modello.transform.Find("Testi/Txt_Nome").GetComponent<TMP_Text>(), colonna.transform);
            intestazione.text = titolo;
            intestazione.fontSize = 17f;
            intestazione.raycastTarget = false;

            foreach (var id in ids)
            {
                var toggle = Instantiate(modello, colonna.transform);
                toggle.name = id;
                var dimensioni = toggle.GetComponent<LayoutElement>();
                dimensioni.minHeight = dimensioni.preferredHeight = 38f;
                var riga = toggle.GetComponent<HorizontalLayoutGroup>();
                riga.padding = new RectOffset(8, 8, 0, 0);
                riga.spacing = 6f;
                var nome = toggle.transform.Find("Testi/Txt_Nome").GetComponent<TMP_Text>();
                nome.text = NomiStimoli[id];
                nome.fontSize = 16f;
                toggle.transform.Find("Testi/Txt_Descrizione").gameObject.SetActive(false);
                toggleStimoli.Add(id, toggle);
                toggle.gameObject.SetActive(true);
            }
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

            profiloCorrente.sceneEscluse = sceneEscluse.ToArray();
            profiloCorrente.stimoliEsclusi = Array.FindAll(CatalogoStimoli.Tutti, id => !toggleStimoli[id].isOn);

            LocalProfileStore.SalvaProfilo(profiloCorrente);
            OnPreferenzeSalvate?.Invoke(profiloCorrente);
        }
    }
}
