using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;
using static ToBeChill.Interfaccia.EditorTools.StileConsensoEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Crea (o ricrea) Panel_Tutorial: schermo 16:9 per il video, guida scritta di riserva e comandi
    /// (Riproduci/Pausa, Ricomincia, avanzamento, tempo, Chiudi). Lo collega a UIManager.
    /// Menu: ToBeChill > UI > Crea pannello Tutorial. Rieseguibile; passa da Undo.
    /// </summary>
    public static class StileTutorialEditor
    {
        private const float LarghezzaCard = 1180f;
        private const float Interno = LarghezzaCard - 112f; // padding 56 + 56

        private const string Passi =
            "1. Scegli il tuo profilo o creane uno nuovo.\n" +
            "2. Indica gli ambienti e gli stimoli che preferisci.\n" +
            "3. Decidi se usare la webcam: puoi cambiare idea quando vuoi dal menu.\n" +
            "4. Entra in una stanza dal menu. Con \"Comandi\" regoli luce, colori, suoni e movimenti.\n" +
            "5. Con la webcam accesa ToBeChill può suggerirti un ambiente e adattarlo a come ti senti.\n" +
            "6. Quando hai finito premi Esci: la webcam si spegne e puoi lasciare un breve feedback.";

        [MenuItem("ToBeChill/UI/Crea pannello Tutorial")]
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
            Undo.SetCurrentGroupName("Pannello Tutorial");
            int gruppoUndo = Undo.GetCurrentGroup();

            // 1. Pannello
            var esistente = Object.FindFirstObjectByType<TutorialPanelUI>(FindObjectsInactive.Include);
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
                pannello = Crea("Panel_Tutorial", canvas);
                var notifiche = Object.FindFirstObjectByType<NotificheUI>(FindObjectsInactive.Include);
                // Prima dell'overlay della sessione, che deve restare sopra a tutto
                if (notifiche != null) pannello.SetSiblingIndex(notifiche.transform.GetSiblingIndex());
            }
            Allarga(pannello, Vector2.zero, Vector2.zero);
            var imgPannello = Ottieni<Image>(pannello.gameObject);
            imgPannello.sprite = null;
            imgPannello.color = new Color(0f, 0f, 0f, 0f);
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);
            var player = Ottieni<VideoPlayer>(pannello.gameObject);
            player.playOnAwake = false;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.source = VideoSource.Url;
            var ui = Ottieni<TutorialPanelUI>(pannello.gameObject);

            // 2. Bagliori e card (niente logo: il video ha bisogno di spazio)
            var bagLav = Crea("Bagliore_Lavanda", pannello);
            Centra(bagLav, new Vector2(-480f, 170f), new Vector2(1200f, 1200f));
            Immagine(bagLav, bagliore, WithAlpha(Lavanda, 0.18f), sliced: false);
            var bagTeal = Crea("Bagliore_Teal", pannello);
            Centra(bagTeal, new Vector2(480f, -190f), new Vector2(1100f, 1100f));
            Immagine(bagTeal, bagliore, WithAlpha(Teal, 0.10f), sliced: false);

            var card = Crea("Card", pannello);
            Centra(card, Vector2.zero, new Vector2(LarghezzaCard, 0f));
            Verticale(card, 24f, TextAnchor.UpperLeft).padding = new RectOffset(56, 56, 44, 40);
            var csf = Undo.AddComponent<ContentSizeFitter>(card.gameObject);
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            SuperficieCard(card);

            // Intestazione
            var testa = Crea("Testa", card);
            Orizzontale(testa, 16f, TextAnchor.MiddleLeft);
            var titolo = Testo(testa, "Txt_Titolo", "Come funziona ToBeChill", bold, 34f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            Ottieni<LayoutElement>(titolo.gameObject).flexibleWidth = 1f;
            var btnChiudi = PulsanteTesto(testa, "Btn_Chiudi", "Chiudi", 20f, TextAlignmentOptions.MidlineRight);

            // Schermo 16:9
            var schermoRt = Crea("Schermo", card);
            Dimensioni(schermoRt, Interno, Interno * 9f / 16f);
            Immagine(schermoRt, arrotondato, Hex(0x05061A), sliced: true, raggio: 16f);
            Undo.AddComponent<RectMask2D>(schermoRt.gameObject);

            var videoRt = Crea("Video", schermoRt);
            Allarga(videoRt, Vector2.zero, Vector2.zero);
            var raw = Undo.AddComponent<RawImage>(videoRt.gameObject);
            raw.raycastTarget = false;
            raw.color = Color.white;
            videoRt.gameObject.SetActive(false);

            var guida = Crea("Guida", schermoRt);
            Allarga(guida, Vector2.zero, Vector2.zero);
            var vlgGuida = Verticale(guida, 18f, TextAnchor.MiddleLeft);
            vlgGuida.padding = new RectOffset(72, 72, 48, 48);
            var txtGuidaTitolo = Testo(guida, "Txt_Titolo", "Il video del tutorial non è ancora disponibile",
                bold, 26f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            Testo(guida, "Txt_Sottotitolo", "Ecco come funziona, in breve:", medium, 20f, TestoCorpo, TextAlignmentOptions.MidlineLeft);
            var passi = Testo(guida, "Txt_Passi", Passi, medium, 21f, TestoEtichetta, TextAlignmentOptions.TopLeft);
            passi.lineSpacing = 22f;

            // Comandi del video
            var comandi = Crea("Comandi", card);
            Orizzontale(comandi, 18f, TextAnchor.MiddleLeft);
            var btnPlay = PulsanteContorno(comandi, "Btn_PlayPausa", "Pausa");
            Dimensioni(btnPlay.transform as RectTransform, 180f, 56f);
            Ottieni<LayoutElement>(btnPlay.gameObject).flexibleWidth = 0f;
            var txtPlay = btnPlay.GetComponentInChildren<TMP_Text>(true);
            var btnRicomincia = PulsanteTesto(comandi, "Btn_Ricomincia", "Ricomincia", 19f, TextAlignmentOptions.MidlineLeft);

            var barra = Crea("Barra", comandi);
            Dimensioni(barra, 100f, 8f);
            Ottieni<LayoutElement>(barra.gameObject).flexibleWidth = 1f;
            Immagine(barra, arrotondato, BordoCampo, sliced: true, raggio: 4f);
            var riemp = Crea("Riempimento", barra);
            riemp.anchorMin = Vector2.zero;
            riemp.anchorMax = new Vector2(0f, 1f);
            riemp.offsetMin = riemp.offsetMax = Vector2.zero;
            Immagine(riemp, arrotondato, Teal, sliced: true, raggio: 4f);

            var txtTempo = Testo(comandi, "Txt_Tempo", "0:00 / 0:00", medium, 18f, TestoTenue, TextAlignmentOptions.MidlineRight);
            txtTempo.textWrappingMode = TextWrappingModes.NoWrap;
            comandi.gameObject.SetActive(false);

            // 3. Collegamenti
            var so = new SerializedObject(ui);
            so.FindProperty("schermo").objectReferenceValue = raw;
            so.FindProperty("guidaScritta").objectReferenceValue = guida.gameObject;
            so.FindProperty("txtGuidaTitolo").objectReferenceValue = txtGuidaTitolo;
            so.FindProperty("comandiVideo").objectReferenceValue = comandi.gameObject;
            so.FindProperty("btnPlayPausa").objectReferenceValue = btnPlay;
            so.FindProperty("txtPlayPausa").objectReferenceValue = txtPlay;
            so.FindProperty("btnRicomincia").objectReferenceValue = btnRicomincia;
            so.FindProperty("riempimentoBarra").objectReferenceValue = riemp;
            so.FindProperty("txtTempo").objectReferenceValue = txtTempo;
            so.FindProperty("btnChiudi").objectReferenceValue = btnChiudi;
            so.ApplyModifiedProperties();

            var soManager = new SerializedObject(manager);
            soManager.FindProperty("tutorialPanel").objectReferenceValue = ui;
            soManager.ApplyModifiedProperties();

            pannello.gameObject.SetActive(false);

            Undo.CollapseUndoOperations(gruppoUndo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Selection.activeGameObject = pannello.gameObject;
            Debug.Log("[ToBeChill] Panel_Tutorial creato. Il video va in Assets/StreamingAssets/Tutorial/tutorial.mp4.");
        }
    }
}
