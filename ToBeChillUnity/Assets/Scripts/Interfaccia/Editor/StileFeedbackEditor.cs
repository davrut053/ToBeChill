using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;
using static ToBeChill.Interfaccia.EditorTools.StileConsensoEditor;
using static ToBeChill.Interfaccia.EditorTools.StileQuestionarioEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Crea (o ricrea) Panel_Feedback con lo stile degli altri pannelli e lo collega a UIManager.
    /// Menu: ToBeChill > UI > Crea pannello Feedback. Rieseguibile; passa da Undo.
    /// </summary>
    public static class StileFeedbackEditor
    {
        private const float LarghezzaCardFeedback = 760f;

        [MenuItem("ToBeChill/UI/Crea pannello Feedback")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;

            var manager = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            var menu = Object.FindFirstObjectByType<MenuPanelUI>(FindObjectsInactive.Include);
            if (manager == null || menu == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Servono UIManager e Panel_Menu.\nEsegui prima 'Crea Menu e collegamento al blocco Decisioni'.", "OK");
                return;
            }
            Transform canvas = menu.transform.parent;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Pannello Feedback");
            int gruppoUndo = Undo.GetCurrentGroup();

            // 1. Pannello: riusa quello esistente (svuotandolo) o lo crea
            var esistente = Object.FindFirstObjectByType<FeedbackPanelUI>(FindObjectsInactive.Include);
            RectTransform pannello;
            if (esistente != null)
            {
                pannello = (RectTransform)esistente.transform;
                var figli = new List<GameObject>();
                foreach (Transform f in pannello) figli.Add(f.gameObject);
                foreach (var f in figli) Undo.DestroyObjectImmediate(f);
            }
            else
            {
                pannello = Crea("Panel_Feedback", canvas);
                var stanza = Object.FindFirstObjectByType<StanzaPanelUI>(FindObjectsInactive.Include);
                var dopo = stanza != null ? stanza.transform : menu.transform;
                pannello.SetSiblingIndex(dopo.GetSiblingIndex() + 1);
            }
            Allarga(pannello, Vector2.zero, Vector2.zero);
            var imgPannello = Ottieni<Image>(pannello.gameObject);
            imgPannello.sprite = null;
            imgPannello.color = new Color(0f, 0f, 0f, 0f);
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);
            var ui = Ottieni<FeedbackPanelUI>(pannello.gameObject);

            // 2. Bagliori, logo, card
            var bagLav = Crea("Bagliore_Lavanda", pannello);
            Centra(bagLav, new Vector2(-340f, 160f), new Vector2(1150f, 1150f));
            Immagine(bagLav, bagliore, WithAlpha(Lavanda, 0.18f), sliced: false);
            var bagTeal = Crea("Bagliore_Teal", pannello);
            Centra(bagTeal, new Vector2(340f, -180f), new Vector2(1050f, 1050f));
            Immagine(bagTeal, bagliore, WithAlpha(Teal, 0.10f), sliced: false);

            var contenuto = Crea("Contenuto", pannello);
            Centra(contenuto, Vector2.zero, Vector2.zero);
            Verticale(contenuto, 40f, TextAnchor.UpperCenter).childForceExpandWidth = false;
            var csf = Undo.AddComponent<ContentSizeFitter>(contenuto.gameObject);
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var logoRt = Crea("Logo", contenuto);
            Immagine(logoRt, logo, Color.white, sliced: false).preserveAspect = true;
            Dimensioni(logoRt, 460f, 120f);

            var card = Crea("Card", contenuto);
            Dimensioni(card, LarghezzaCardFeedback, -1f);
            Verticale(card, 32f, TextAnchor.UpperLeft).padding = new RectOffset(66, 66, 56, 48);
            SuperficieCard(card);

            // Titolo
            var testi = Crea("Testi", card);
            Verticale(testi, 12f, TextAnchor.UpperLeft);
            Testo(testi, "Txt_Titolo", "Com'è andata?", bold, 45f, TestoTitolo, TextAlignmentOptions.TopLeft)
                .characterSpacing = -1f;
            var txtNota = Testo(testi, "Txt_Nota", "Le risposte restano su questo computer.",
                medium, 20f, TestoCorpo, TextAlignmentOptions.TopLeft);

            // Domanda 1: umore rispetto a inizio sessione
            var domanda1 = Domanda(card, "Domanda_Umore", "Rispetto a inizio sessione, come ti senti?");
            var umore = RigaScelte(domanda1, "Scelte_Umore", new[]
            {
                ("Molto peggio", "-2"), ("Peggio", "-1"), ("Come prima", "0"), ("Meglio", "1"), ("Molto meglio", "2")
            });

            // Domanda 2: solo se la webcam è stata usata
            var domanda2 = Domanda(card, "Domanda_Automatismi", "Suggerimenti e adattamenti automatici ti sono stati utili?");
            var automatismi = RigaScelte(domanda2, "Scelte_Automatismi", new[]
            {
                ("Sì", "si"), ("In parte", "in_parte"), ("No", "no"), ("Non li ho notati", "non_notati")
            });

            // Domanda 3: commento libero
            var domanda3 = Domanda(card, "Domanda_Commento", "Vuoi aggiungere qualcosa? (facoltativo)");
            var commento = CampoMultilinea(domanda3);

            // Pulsanti
            var bottoni = Crea("Bottoni", card);
            Orizzontale(bottoni, 18f, TextAnchor.MiddleLeft);
            var btnSalta = PulsanteContorno(bottoni, "Btn_Salta", "Salta");
            var btnInvia = PulsantePrimarioNuovo(bottoni, "Btn_Invia", "Invia", freccia);
            btnInvia.transform.Find("Icona")?.SetAsLastSibling();

            // 3. Collegamenti
            var so = new SerializedObject(ui);
            ScriviScelte(so.FindProperty("scelteUmore"), umore);
            so.FindProperty("gruppoAutomatismi").objectReferenceValue = domanda2.gameObject;
            ScriviScelte(so.FindProperty("scelteAutomatismi"), automatismi);
            so.FindProperty("inputCommento").objectReferenceValue = commento;
            so.FindProperty("txtNota").objectReferenceValue = txtNota;
            so.FindProperty("btnInvia").objectReferenceValue = btnInvia;
            so.FindProperty("btnSalta").objectReferenceValue = btnSalta;
            so.ApplyModifiedProperties();

            var soManager = new SerializedObject(manager);
            soManager.FindProperty("feedbackPanel").objectReferenceValue = ui;
            soManager.ApplyModifiedProperties();

            pannello.gameObject.SetActive(false);

            Undo.CollapseUndoOperations(gruppoUndo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenuto);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Selection.activeGameObject = pannello.gameObject;
            Debug.Log("[ToBeChill] Panel_Feedback creato e collegato. Salva la scena (Ctrl+S).");
        }

        // ---------------------------------------------------------------------

        private static RectTransform Domanda(RectTransform padre, string nome, string testo)
        {
            var rt = Crea(nome, padre);
            Verticale(rt, 12f, TextAnchor.UpperLeft);
            Testo(rt, "Txt_Domanda", testo, bold, 20f, TestoEtichetta, TextAlignmentOptions.MidlineLeft);
            return rt;
        }

        /// <summary>Una riga di scelte a pillola: al massimo una selezionata (ToggleGroup), anche nessuna.</summary>
        private static List<(Toggle, string)> RigaScelte(RectTransform padre, string nome, (string testo, string valore)[] voci)
        {
            var riga = Crea(nome, padre);
            Orizzontale(riga, 10f, TextAnchor.MiddleLeft);
            var gruppo = Undo.AddComponent<ToggleGroup>(riga.gameObject);
            gruppo.allowSwitchOff = true;

            var risultato = new List<(Toggle, string)>();
            foreach (var voce in voci)
            {
                var rt = Crea("Scelta_" + voce.valore, riga);
                Dimensioni(rt, 100f, 56f);
                Ottieni<LayoutElement>(rt.gameObject).flexibleWidth = 1f;

                var fondo = Immagine(rt, arrotondato, SfondoCampo, sliced: true, raggio: 28f);
                fondo.raycastTarget = true;
                var bordoRt = Crea("Bordo", rt);
                Allarga(bordoRt, Vector2.zero, Vector2.zero);
                var imgBordo = Immagine(bordoRt, bordo, Color.white, sliced: true, raggio: 28f);
                var txt = Testo(rt, "Txt", voce.testo, medium, 16f, TestoCorpo, TextAlignmentOptions.Center);
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                Allarga(txt.rectTransform, new Vector2(8f, 0f), new Vector2(-8f, 0f));

                var toggle = Undo.AddComponent<Toggle>(rt.gameObject);
                toggle.isOn = false;
                toggle.graphic = null;
                toggle.group = gruppo;
                toggle.transition = Selectable.Transition.ColorTint;
                toggle.targetGraphic = imgBordo;
                var grigio = new Color(0.85f, 0.85f, 0.85f, 1f);
                toggle.colors = Tinte(grigio, Color.white, new Color(0.7f, 0.7f, 0.7f, 1f), grigio, new Color(1f, 1f, 1f, 0.4f));

                ImpostaAspetto(toggle, null, 0f, 0f,
                    (fondo, Color.Lerp(SfondoCampo, Teal, 0.15f), SfondoCampo),
                    (imgBordo, Teal, BordoCampo),
                    (txt, TestoTitolo, TestoCorpo));

                risultato.Add((toggle, voce.valore));
            }
            return risultato;
        }

        private static void ScriviScelte(SerializedProperty lista, List<(Toggle toggle, string valore)> scelte)
        {
            lista.arraySize = scelte.Count;
            for (int i = 0; i < scelte.Count; i++)
            {
                var el = lista.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("toggle").objectReferenceValue = scelte[i].toggle;
                el.FindPropertyRelative("valore").stringValue = scelte[i].valore;
            }
        }

        /// <summary>Campo di testo multilinea TextMeshPro costruito a mano nello stile dei campi.</summary>
        private static TMP_InputField CampoMultilinea(RectTransform padre)
        {
            var rt = Crea("Campo_Commento", padre);
            Dimensioni(rt, -1f, 110f);
            var fondo = Immagine(rt, arrotondato, SfondoCampo, sliced: true, raggio: RaggioCampo);
            fondo.raycastTarget = true;

            var bordoRt = Crea("Bordo", rt);
            Allarga(bordoRt, Vector2.zero, Vector2.zero);
            var imgBordo = Immagine(bordoRt, bordo, Color.white, sliced: true, raggio: RaggioCampo);

            var area = Crea("Text Area", rt);
            Allarga(area, new Vector2(20f, 14f), new Vector2(-20f, -14f));
            Undo.AddComponent<RectMask2D>(area.gameObject);

            var segnaposto = Testo(area, "Placeholder", "Scrivi qui, se vuoi...", medium, 18f, TestoTenue, TextAlignmentOptions.TopLeft);
            Allarga(segnaposto.rectTransform, Vector2.zero, Vector2.zero);
            var testo = Testo(area, "Text", string.Empty, medium, 18f, TestoTitolo, TextAlignmentOptions.TopLeft);
            Allarga(testo.rectTransform, Vector2.zero, Vector2.zero);

            var input = Undo.AddComponent<TMP_InputField>(rt.gameObject);
            input.textViewport = area;
            input.textComponent = testo;
            input.placeholder = segnaposto;
            input.lineType = TMP_InputField.LineType.MultiLineNewline;
            input.characterLimit = 300;
            input.transition = Selectable.Transition.ColorTint;
            input.targetGraphic = imgBordo;
            input.colors = Tinte(BordoCampo, BordoCampoHover, Teal, Teal, WithAlpha(BordoCampo, 0.5f));
            input.customCaretColor = true;
            input.caretColor = Teal;
            input.caretWidth = 2;
            input.selectionColor = WithAlpha(Teal, 0.3f);
            input.fontAsset = medium;
            input.pointSize = 18f;
            return input;
        }
    }
}
