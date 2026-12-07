using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Interfaccia.Session;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Crea (o ricrea) Panel_Consenso con lo stile degli altri pannelli e lo collega a UIManager.
    /// Aggiunge anche GestoreProcessoAI all'oggetto di UIManager.
    /// Menu: ToBeChill > UI > Crea pannello Consenso webcam. Si può rieseguire; tutto passa da Undo.
    /// </summary>
    public static class StileConsensoEditor
    {
        private const float LarghezzaCardConsenso = 760f;
        private static readonly Color Avviso = Hex(0xF5C27A);

        [MenuItem("ToBeChill/UI/Crea pannello Consenso webcam")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;
            var webcam = ConfiguraSprite(CartellaSprite + "Icona_Webcam.png", Vector4.zero);
            var cursori = ConfiguraSprite(CartellaSprite + "Icona_Cursori.png", Vector4.zero);
            var ripeti = ConfiguraSprite(CartellaSprite + "Icona_Ripeti.png", Vector4.zero);
            if (webcam == null || cursori == null || ripeti == null)
            {
                EditorUtility.DisplayDialog("ToBeChill", "Mancano Icona_Webcam, Icona_Cursori o Icona_Ripeti in Assets/UI/Sprites.", "OK");
                return;
            }

            var manager = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            var questionario = Object.FindFirstObjectByType<QuestionarioPanelUI>(FindObjectsInactive.Include);
            if (manager == null || questionario == null)
            {
                EditorUtility.DisplayDialog("ToBeChill", "Servono UIManager e Panel_Questionario nella scena aperta.", "OK");
                return;
            }
            Transform canvas = questionario.transform.parent;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Pannello Consenso");
            int gruppoUndo = Undo.GetCurrentGroup();

            // 1. Pannello: riusa quello esistente (svuotandolo) o ne crea uno nuovo
            var esistente = Object.FindFirstObjectByType<ConsensoPanelUI>(FindObjectsInactive.Include);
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
                pannello = Crea("Panel_Consenso", canvas);
                pannello.SetSiblingIndex(questionario.transform.GetSiblingIndex() + 1);
            }
            Allarga(pannello, Vector2.zero, Vector2.zero);
            var imgPannello = Ottieni<Image>(pannello.gameObject);
            imgPannello.sprite = null;
            imgPannello.color = new Color(0f, 0f, 0f, 0f);
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);
            var ui = Ottieni<ConsensoPanelUI>(pannello.gameObject);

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
            Dimensioni(card, LarghezzaCardConsenso, -1f);
            Verticale(card, 36f, TextAnchor.UpperLeft).padding = new RectOffset(66, 66, 60, 48);
            SuperficieCard(card);

            // Intestazione: passo 3 di 3
            var intestazione = Crea("Intestazione", card);
            Orizzontale(intestazione, 9f, TextAnchor.MiddleLeft);
            Pillola(intestazione, "Passo_1", 9f, WithAlpha(Teal, 0.45f));
            Pillola(intestazione, "Passo_2", 9f, WithAlpha(Teal, 0.45f));
            Pillola(intestazione, "Passo_3", 33f, Teal);
            Testo(intestazione, "Txt_Passo", "Passo 3 di 3", medium, 18f, TestoTenue, TextAlignmentOptions.MidlineLeft)
                .margin = new Vector4(8f, 0f, 0f, 0f);

            // Titolo e spiegazione
            var testi = Crea("Testi", card);
            Verticale(testi, 14f, TextAnchor.UpperLeft);
            var titolo = Testo(testi, "Txt_Titolo", "Vuoi usare la webcam?", bold, 45f, TestoTitolo, TextAlignmentOptions.TopLeft);
            titolo.characterSpacing = -1f;
            Testo(testi, "Txt_Sottotitolo",
                "Con il tuo permesso ToBeChill legge le espressioni del viso per capire come stai e proporti l'ambiente più adatto.",
                medium, 23f, TestoCorpo, TextAlignmentOptions.TopLeft).lineSpacing = 8f;

            // Tre garanzie
            var info = Crea("Informazioni", card);
            Verticale(info, 20f, TextAnchor.UpperLeft);
            RigaInfo(info, "Info_Privacy", lucchetto, "Le immagini restano su questo computer",
                "Vengono analizzate sul momento, mai salvate né inviate.");
            RigaInfo(info, "Info_Manuale", cursori, "Funziona anche senza",
                "Senza webcam scegli e regoli tu gli ambienti.");
            RigaInfo(info, "Info_Revoca", ripeti, "Puoi cambiare idea",
                "Potrai disattivare la webcam durante la sessione.");

            // Azioni: due scelte con lo stesso peso, poi il messaggio di stato
            var azioni = Crea("Azioni", card);
            Verticale(azioni, 16f, TextAnchor.UpperLeft);
            var bottoni = Crea("Bottoni", azioni);
            Orizzontale(bottoni, 18f, TextAnchor.MiddleLeft);
            var btnSenza = PulsanteContorno(bottoni, "Btn_SenzaWebcam", "Continua senza webcam");
            var btnConsenti = PulsantePrimarioNuovo(bottoni, "Btn_Consenti", "Consenti la webcam", webcam);
            var txtStato = Testo(azioni, "Txt_Stato", string.Empty, medium, 18f, TestoTenue, TextAlignmentOptions.Center);
            Ottieni<LayoutElement>(txtStato.gameObject).minHeight = 24f;

            // Piè di pagina
            var pie = Crea("PiePagina", card);
            Verticale(pie, 24f, TextAnchor.UpperLeft);
            Linea(pie, "Divisore", flessibile: false);
            var riga = Crea("Riga", pie);
            Orizzontale(riga, 12f, TextAnchor.MiddleLeft);
            var btnIndietro = PulsanteTesto(riga, "Btn_Indietro", "Indietro", 20f, TextAlignmentOptions.MidlineLeft);
            var nota = Testo(riga, "Txt_Nota", "Puoi rispondere in modo diverso a ogni sessione", medium, 17f, TestoTenue,
                TextAlignmentOptions.MidlineRight);
            Ottieni<LayoutElement>(nota.gameObject).flexibleWidth = 1f;

            // 3. Collegamenti del pannello
            var so = new SerializedObject(ui);
            so.FindProperty("btnConsenti").objectReferenceValue = btnConsenti;
            so.FindProperty("btnSenzaWebcam").objectReferenceValue = btnSenza;
            so.FindProperty("btnIndietro").objectReferenceValue = btnIndietro;
            so.FindProperty("txtStato").objectReferenceValue = txtStato;
            so.FindProperty("coloreMessaggio").colorValue = TestoTenue;
            so.FindProperty("coloreErrore").colorValue = Avviso;
            so.ApplyModifiedProperties();

            // 4. UIManager: pannello e gestore del processo AI sullo stesso oggetto
            var gestore = Ottieni<GestoreProcessoAI>(manager.gameObject);
            var soManager = new SerializedObject(manager);
            soManager.FindProperty("consensoPanel").objectReferenceValue = ui;
            soManager.FindProperty("processoAIReale").objectReferenceValue = gestore;
            soManager.ApplyModifiedProperties();

            pannello.gameObject.SetActive(false); // lo mostra UIManager dopo il questionario

            Undo.CollapseUndoOperations(gruppoUndo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenuto);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Selection.activeGameObject = pannello.gameObject;
            Debug.Log("[ToBeChill] Panel_Consenso creato e collegato. Salva la scena (Ctrl+S); Ctrl+Z per annullare.");
        }

        // ---------------------------------------------------------------------

        internal static void SuperficieCard(RectTransform card)
        {
            var ombraRt = Crea("Ombra", card);
            Ignora(ombraRt);
            Allarga(ombraRt, new Vector2(-48f, -68f), new Vector2(48f, 28f));
            Immagine(ombraRt, ombra, new Color(0f, 0f, 0f, 0.6f), sliced: true, raggio: RaggioSprite);

            var superficie = Crea("Sfondo", card);
            Ignora(superficie);
            Allarga(superficie, Vector2.zero, Vector2.zero);
            Immagine(superficie, arrotondato, SfondoCard, sliced: true, raggio: RaggioCard).raycastTarget = true;
            var bordoCard = Crea("Bordo", superficie);
            Allarga(bordoCard, Vector2.zero, Vector2.zero);
            Immagine(bordoCard, bordo, BordoCard, sliced: true, raggio: RaggioCard);
        }

        internal static void RigaInfo(RectTransform padre, string nome, Sprite icona, string titolo, string descrizione)
        {
            var riga = Crea(nome, padre);
            Orizzontale(riga, 18f, TextAnchor.MiddleLeft);

            var cerchio = Crea("Icona", riga);
            Dimensioni(cerchio, 48f, 48f);
            Immagine(cerchio, arrotondato, WithAlpha(Teal, 0.12f), sliced: true, raggio: 24f);
            var simbolo = Crea("Simbolo", cerchio);
            Centra(simbolo, Vector2.zero, new Vector2(24f, 24f));
            Immagine(simbolo, icona, Teal, sliced: false).preserveAspect = true;

            var testi = Crea("Testi", riga);
            Verticale(testi, 2f, TextAnchor.MiddleLeft);
            Ottieni<LayoutElement>(testi.gameObject).flexibleWidth = 1f;
            Testo(testi, "Txt_Titolo", titolo, bold, 21f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            Testo(testi, "Txt_Descrizione", descrizione, medium, 17f, TestoCorpo, TextAlignmentOptions.MidlineLeft);
        }

        internal static Button PulsantePrimarioNuovo(RectTransform padre, string nome, string testo, Sprite icona)
        {
            var rt = Crea(nome, padre);
            Ottieni<Image>(rt.gameObject).raycastTarget = true;
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            Testo(rt, "Text (TMP)", testo, bold, 26f, TestoSuTeal, TextAlignmentOptions.Center);
            StilePulsantePrimario(btn); // imposta forma, colori, layout e freccia

            var etichetta = rt.GetComponentInChildren<TMP_Text>(true);
            etichetta.text = testo;
            etichetta.fontSize = 24f;
            var iconaT = rt.Find("Icona");
            if (iconaT != null)
            {
                iconaT.GetComponent<Image>().sprite = icona;
                iconaT.SetAsFirstSibling(); // icona prima del testo
            }
            Larghezza(rt);
            return btn;
        }

        internal static Button PulsanteContorno(RectTransform padre, string nome, string testo)
        {
            var rt = Crea(nome, padre);
            var img = Immagine(rt, bordo, Color.white, sliced: true, raggio: RaggioCampo);
            img.raycastTarget = true;
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = img;
            btn.colors = Tinte(Hex(0x4A4F8A), Teal, Hex(0x3BC4BE), Hex(0x4A4F8A), WithAlpha(BordoCampo, 0.5f));
            Orizzontale(rt, 12f, TextAnchor.MiddleCenter);
            var t = Testo(rt, "Txt", testo, bold, 22f, TestoEtichetta, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Larghezza(rt);
            return btn;
        }

        /// <summary>Stessa larghezza per entrambe le scelte: nessuna delle due "spinta" più dell'altra.</summary>
        internal static void Larghezza(RectTransform rt)
        {
            Dimensioni(rt, 300f, AltezzaCampo);
            Ottieni<LayoutElement>(rt.gameObject).flexibleWidth = 1f;
        }
    }
}
