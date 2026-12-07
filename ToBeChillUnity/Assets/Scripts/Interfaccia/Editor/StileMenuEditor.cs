using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;
using ToBeChill.Interfaccia.Session;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;
using static ToBeChill.Interfaccia.EditorTools.StileConsensoEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Crea (o ricrea) il menu principale, l'overlay della sessione (indicatore del segnale e proposta)
    /// e l'oggetto "Sessione" con SessioneUtente, DecisionUnityAdapter (blocco 2) e AmbienteFittizio,
    /// poi collega tutto a UIManager.
    /// Menu: ToBeChill > UI > Crea Menu e collegamento al blocco Decisioni. Rieseguibile; passa da Undo.
    /// </summary>
    public static class StileMenuEditor
    {
        private const float LarghezzaCardMenu = 1180f;
        private static readonly Color Avviso = Hex(0xF5C27A);

        [MenuItem("ToBeChill/UI/Crea Menu e collegamento al blocco Decisioni")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;
            var webcam = ConfiguraSprite(CartellaSprite + "Icona_Webcam.png", Vector4.zero);
            var icone = new Dictionary<Scena, Sprite>
            {
                { Scena.foresta, ConfiguraSprite(CartellaSprite + "Icona_Foresta.png", Vector4.zero) },
                { Scena.giardino_zen, ConfiguraSprite(CartellaSprite + "Icona_GiardinoZen.png", Vector4.zero) },
                { Scena.cielo_stellato, ConfiguraSprite(CartellaSprite + "Icona_CieloStellato.png", Vector4.zero) },
                { Scena.prato_alba, ConfiguraSprite(CartellaSprite + "Icona_PratoAlba.png", Vector4.zero) },
            };
            if (webcam == null || icone.ContainsValue(null))
            {
                EditorUtility.DisplayDialog("ToBeChill", "Mancano alcune icone in Assets/UI/Sprites (webcam o ambienti).", "OK");
                return;
            }

            var manager = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            var consenso = Object.FindFirstObjectByType<ConsensoPanelUI>(FindObjectsInactive.Include);
            if (manager == null || consenso == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Servono UIManager e Panel_Consenso nella scena aperta.\nEsegui prima 'Crea pannello Consenso webcam'.", "OK");
                return;
            }
            Transform canvas = consenso.transform.parent;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Menu e sessione");
            int gruppoUndo = Undo.GetCurrentGroup();

            var menu = CostruisciMenu(canvas, consenso.transform, webcam, icone);
            var notifiche = CostruisciOverlay(canvas, icone[Scena.foresta]);
            CollegaSessione(manager, menu, notifiche);

            menu.gameObject.SetActive(false); // lo mostra UIManager dopo il consenso

            Undo.CollapseUndoOperations(gruppoUndo);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Selection.activeGameObject = menu.gameObject;
            Debug.Log("[ToBeChill] Menu, overlay e oggetto Sessione creati e collegati. Salva la scena (Ctrl+S).");
        }

        // =====================================================================
        // Menu
        // =====================================================================

        private static MenuPanelUI CostruisciMenu(Transform canvas, Transform dopo, Sprite webcam, Dictionary<Scena, Sprite> icone)
        {
            var pannello = PannelloVuoto<MenuPanelUI>("Panel_Menu", canvas, dopo);
            var ui = pannello.GetComponent<MenuPanelUI>();

            var bagLav = Crea("Bagliore_Lavanda", pannello);
            Centra(bagLav, new Vector2(-480f, 170f), new Vector2(1200f, 1200f));
            Immagine(bagLav, bagliore, WithAlpha(Lavanda, 0.18f), sliced: false);
            var bagTeal = Crea("Bagliore_Teal", pannello);
            Centra(bagTeal, new Vector2(480f, -190f), new Vector2(1100f, 1100f));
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
            Dimensioni(card, LarghezzaCardMenu, -1f);
            Verticale(card, 36f, TextAnchor.UpperLeft).padding = new RectOffset(66, 66, 60, 48);
            SuperficieCard(card);

            // Saluto
            var testi = Crea("Testi", card);
            Verticale(testi, 14f, TextAnchor.UpperLeft);
            var saluto = Testo(testi, "Txt_Saluto", "Ciao", bold, 45f, TestoTitolo, TextAlignmentOptions.TopLeft);
            saluto.characterSpacing = -1f;
            Testo(testi, "Txt_Sottotitolo", "Dove vuoi andare adesso? Entra in una stanza quando ti senti pronto.",
                medium, 23f, TestoCorpo, TextAlignmentOptions.TopLeft);

            // Le quattro stanze
            var riga = Crea("Stanze", card);
            Orizzontale(riga, 16f, TextAnchor.UpperLeft);
            var voci = new List<(Scena scena, Button btn, CanvasGroup gruppo, TMP_Text azione)>();
            foreach (var coppia in icone)
                voci.Add(TesseraStanza(riga, coppia.Key, coppia.Value));

            Linea(card, "Divisore", flessibile: false);

            // Webcam
            var rigaWebcam = Crea("Webcam", card);
            Orizzontale(rigaWebcam, 18f, TextAnchor.MiddleLeft);
            var cerchio = Crea("Icona", rigaWebcam);
            Dimensioni(cerchio, 48f, 48f);
            Immagine(cerchio, arrotondato, WithAlpha(Teal, 0.12f), sliced: true, raggio: 24f);
            var simbolo = Crea("Simbolo", cerchio);
            Centra(simbolo, Vector2.zero, new Vector2(26f, 26f));
            Immagine(simbolo, webcam, Teal, sliced: false).preserveAspect = true;
            var testiWebcam = Crea("Testi", rigaWebcam);
            Verticale(testiWebcam, 2f, TextAnchor.MiddleLeft);
            Ottieni<LayoutElement>(testiWebcam.gameObject).flexibleWidth = 1f;
            Testo(testiWebcam, "Txt_Titolo", "Webcam", bold, 21f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            var txtWebcam = Testo(testiWebcam, "Txt_Stato", "Webcam spenta: scegli e regoli tu gli ambienti",
                medium, 17f, TestoCorpo, TextAlignmentOptions.MidlineLeft);
            var btnWebcam = PulsanteContorno(rigaWebcam, "Btn_Webcam", "Accendi webcam");
            Dimensioni(btnWebcam.transform as RectTransform, 240f, 60f);
            Ottieni<LayoutElement>(btnWebcam.gameObject).flexibleWidth = 0f;
            var txtBtnWebcam = btnWebcam.GetComponentInChildren<TMP_Text>(true);

            // Azioni secondarie
            var azioni = Crea("Azioni", card);
            Orizzontale(azioni, 32f, TextAnchor.MiddleLeft);
            var btnPreferenze = PulsanteTesto(azioni, "Btn_Preferenze", "Modifica preferenze", 20f, TextAlignmentOptions.MidlineLeft);
            var btnTutorial = PulsanteTesto(azioni, "Btn_Tutorial", "Come funziona?", 20f, TextAlignmentOptions.MidlineLeft);
            var spazio = Crea("Spazio", azioni);
            Ottieni<LayoutElement>(spazio.gameObject).flexibleWidth = 1f;
            var btnEsci = PulsanteTesto(azioni, "Btn_Esci", "Esci", 20f, TextAlignmentOptions.MidlineRight);

            var txtMessaggio = Testo(card, "Txt_Messaggio", string.Empty, medium, 18f, TestoTenue, TextAlignmentOptions.Center);
            Ottieni<LayoutElement>(txtMessaggio.gameObject).minHeight = 24f;

            // Collegamenti
            var so = new SerializedObject(ui);
            so.FindProperty("txtSaluto").objectReferenceValue = saluto;
            var lista = so.FindProperty("stanze");
            lista.arraySize = voci.Count;
            for (int i = 0; i < voci.Count; i++)
            {
                var el = lista.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("scena").enumValueIndex = (int)voci[i].scena;
                el.FindPropertyRelative("pulsante").objectReferenceValue = voci[i].btn;
                el.FindPropertyRelative("gruppo").objectReferenceValue = voci[i].gruppo;
                el.FindPropertyRelative("txtAzione").objectReferenceValue = voci[i].azione;
            }
            so.FindProperty("txtWebcamStato").objectReferenceValue = txtWebcam;
            so.FindProperty("btnWebcam").objectReferenceValue = btnWebcam;
            so.FindProperty("txtBtnWebcam").objectReferenceValue = txtBtnWebcam;
            so.FindProperty("btnPreferenze").objectReferenceValue = btnPreferenze;
            so.FindProperty("btnTutorial").objectReferenceValue = btnTutorial;
            so.FindProperty("btnEsci").objectReferenceValue = btnEsci;
            so.FindProperty("txtMessaggio").objectReferenceValue = txtMessaggio;
            so.FindProperty("coloreMessaggio").colorValue = TestoTenue;
            so.FindProperty("coloreErrore").colorValue = Avviso;
            so.ApplyModifiedProperties();

            LayoutRebuilder.ForceRebuildLayoutImmediate(contenuto);
            return ui;
        }

        private static (Scena, Button, CanvasGroup, TMP_Text) TesseraStanza(RectTransform padre, Scena scena, Sprite icona)
        {
            var rt = Crea("Stanza_" + scena, padre);
            Dimensioni(rt, 250f, 200f);
            Ottieni<LayoutElement>(rt.gameObject).flexibleWidth = 1f;

            var fondo = Immagine(rt, arrotondato, SfondoCampo, sliced: true, raggio: RaggioCampo);
            fondo.raycastTarget = true;
            var gruppo = Ottieni<CanvasGroup>(rt.gameObject);

            var bordoRt = Crea("Bordo", rt);
            Allarga(bordoRt, Vector2.zero, Vector2.zero);
            var imgBordo = Immagine(bordoRt, bordo, Color.white, sliced: true, raggio: RaggioCampo);

            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = imgBordo;
            btn.colors = Tinte(BordoCampo, Teal, Hex(0x3BC4BE), BordoCampo, BordoCampo);

            var iconaRt = Crea("Icona", rt);
            iconaRt.anchorMin = iconaRt.anchorMax = iconaRt.pivot = new Vector2(0f, 1f);
            iconaRt.anchoredPosition = new Vector2(24f, -24f);
            iconaRt.sizeDelta = new Vector2(52f, 52f);
            Immagine(iconaRt, icona, Teal, sliced: false).preserveAspect = true;

            var nome = Testo(rt, "Txt_Nome", TestiUI.NomeScena(scena), bold, 24f, TestoTitolo, TextAlignmentOptions.BottomLeft);
            Fascia(nome.rectTransform, 54f, 88f);
            var azione = Testo(rt, "Txt_Azione", "Entra", medium, 18f, Link, TextAlignmentOptions.BottomLeft);
            Fascia(azione.rectTransform, 22f, 50f);

            return (scena, btn, gruppo, azione);
        }

        private static void Fascia(RectTransform rt, float basso, float alto)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(24f, basso);
            rt.offsetMax = new Vector2(-24f, alto);
        }

        // =====================================================================
        // Overlay: indicatore del segnale e proposta
        // =====================================================================

        private static NotificheUI CostruisciOverlay(Transform canvas, Sprite iconaForesta)
        {
            var esistente = Object.FindFirstObjectByType<NotificheUI>(FindObjectsInactive.Include);
            RectTransform overlay;
            if (esistente != null)
            {
                overlay = (RectTransform)esistente.transform;
                var figli = new List<GameObject>();
                foreach (Transform f in overlay) figli.Add(f.gameObject);
                foreach (var f in figli) Undo.DestroyObjectImmediate(f);
            }
            else
            {
                overlay = Crea("Overlay_Sessione", canvas);
            }
            overlay.SetAsLastSibling(); // sopra a tutti i pannelli
            Allarga(overlay, Vector2.zero, Vector2.zero);
            var ui = Ottieni<NotificheUI>(overlay.gameObject);

            // Indicatore (in alto a destra)
            var ind = Crea("Indicatore", overlay);
            ind.anchorMin = ind.anchorMax = ind.pivot = new Vector2(1f, 1f);
            ind.anchoredPosition = new Vector2(-40f, -40f);
            Immagine(ind, arrotondato, SfondoCard, sliced: true, raggio: 22f);
            var bordoInd = Crea("Bordo", ind);
            Ignora(bordoInd);
            Allarga(bordoInd, Vector2.zero, Vector2.zero);
            Immagine(bordoInd, bordo, BordoCard, sliced: true, raggio: 22f);
            var hlg = Orizzontale(ind, 10f, TextAnchor.MiddleLeft);
            hlg.padding = new RectOffset(18, 22, 12, 12);
            var csfInd = Undo.AddComponent<ContentSizeFitter>(ind.gameObject);
            csfInd.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csfInd.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var gruppoInd = Ottieni<CanvasGroup>(ind.gameObject);
            gruppoInd.blocksRaycasts = false;
            gruppoInd.interactable = false;
            gruppoInd.alpha = 0f;

            var pallinoRt = Crea("Pallino", ind);
            Dimensioni(pallinoRt, 12f, 12f);
            var pallino = Immagine(pallinoRt, arrotondato, TestoTenue, sliced: true, raggio: 6f);
            var txtSegnale = Testo(ind, "Txt_Segnale", "Webcam spenta", medium, 18f, TestoEtichetta, TextAlignmentOptions.MidlineLeft);
            txtSegnale.textWrappingMode = TextWrappingModes.NoWrap;

            // Proposta (in basso a destra)
            var prop = Crea("Proposta", overlay);
            prop.anchorMin = prop.anchorMax = prop.pivot = new Vector2(1f, 0f);
            prop.anchoredPosition = new Vector2(-40f, 40f);
            prop.sizeDelta = new Vector2(500f, 0f);
            Verticale(prop, 18f, TextAnchor.UpperLeft).padding = new RectOffset(28, 28, 28, 24);
            var csfProp = Undo.AddComponent<ContentSizeFitter>(prop.gameObject);
            csfProp.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            SuperficieCard(prop);

            var testa = Crea("Testa", prop);
            Orizzontale(testa, 16f, TextAnchor.UpperLeft);
            var cerchio = Crea("Icona", testa);
            Dimensioni(cerchio, 52f, 52f);
            Immagine(cerchio, arrotondato, WithAlpha(Teal, 0.12f), sliced: true, raggio: 26f);
            var simbolo = Crea("Simbolo", cerchio);
            Centra(simbolo, Vector2.zero, new Vector2(30f, 30f));
            Immagine(simbolo, iconaForesta, Teal, sliced: false).preserveAspect = true;
            var testiProp = Crea("Testi", testa);
            Verticale(testiProp, 6f, TextAnchor.UpperLeft);
            Ottieni<LayoutElement>(testiProp.gameObject).flexibleWidth = 1f;
            var txtTitolo = Testo(testiProp, "Txt_Titolo", "Ti suggeriamo: Foresta", bold, 23f, TestoTitolo, TextAlignmentOptions.TopLeft);
            var txtMotivo = Testo(testiProp, "Txt_Motivo",
                "Sembra un momento intenso. Un ambiente tranquillo può aiutarti a rallentare.",
                medium, 18f, TestoCorpo, TextAlignmentOptions.TopLeft);

            var bottoni = Crea("Bottoni", prop);
            Orizzontale(bottoni, 12f, TextAnchor.MiddleLeft);
            var btnIgnora = PulsanteContorno(bottoni, "Btn_Ignora", "Ignora");
            Dimensioni(btnIgnora.transform as RectTransform, 150f, 64f);
            var btnAccetta = PulsantePrimarioNuovo(bottoni, "Btn_Accetta", "Accetta", freccia);
            Dimensioni(btnAccetta.transform as RectTransform, 150f, 64f);
            btnAccetta.transform.Find("Icona")?.SetAsLastSibling(); // freccia dopo il testo

            var btnDisattiva = PulsanteTesto(prop, "Btn_Disattiva", "Non mostrare più suggerimenti", 17f, TextAlignmentOptions.Center);

            prop.gameObject.SetActive(false);

            var so = new SerializedObject(ui);
            so.FindProperty("indicatore").objectReferenceValue = gruppoInd;
            so.FindProperty("pallino").objectReferenceValue = pallino;
            so.FindProperty("txtSegnale").objectReferenceValue = txtSegnale;
            so.FindProperty("proposta").objectReferenceValue = prop.gameObject;
            so.FindProperty("txtPropostaTitolo").objectReferenceValue = txtTitolo;
            so.FindProperty("txtPropostaMotivo").objectReferenceValue = txtMotivo;
            so.FindProperty("btnAccetta").objectReferenceValue = btnAccetta;
            so.FindProperty("btnIgnora").objectReferenceValue = btnIgnora;
            so.FindProperty("btnDisattiva").objectReferenceValue = btnDisattiva;
            so.FindProperty("coloreSpento").colorValue = TestoTenue;
            so.FindProperty("coloreAttesa").colorValue = Lavanda;
            so.FindProperty("coloreValido").colorValue = Teal;
            so.FindProperty("colorePerso").colorValue = Avviso;
            so.ApplyModifiedProperties();
            return ui;
        }

        // =====================================================================
        // Oggetto Sessione e collegamenti
        // =====================================================================

        private static void CollegaSessione(UIManager manager, MenuPanelUI menu, NotificheUI notifiche)
        {
            var sessione = Object.FindFirstObjectByType<SessioneUtente>(FindObjectsInactive.Include);
            GameObject go;
            if (sessione != null) go = sessione.gameObject;
            else
            {
                go = new GameObject("Sessione");
                Undo.RegisterCreatedObjectUndo(go, "Crea Sessione");
                SceneManager_MoveToScene(go, manager.gameObject);
            }

            var adapter = Ottieni<DecisionUnityAdapter>(go);
            var ambiente = Ottieni<AmbienteFittizio>(go);
            sessione = Ottieni<SessioneUtente>(go);
            var processo = Ottieni<GestoreProcessoAI>(manager.gameObject); // già aggiunto dal pannello Consenso

            // Blocco 2: notifiche dal blocco 3, comandi verso l'ambiente (fittizio finché il blocco 4 non è in main)
            var soAdapter = new SerializedObject(adapter);
            soAdapter.FindProperty("notificheUI").objectReferenceValue = notifiche;
            var campoAmbiente = soAdapter.FindProperty("gestoreAmbiente");
            if (campoAmbiente.objectReferenceValue == null || campoAmbiente.objectReferenceValue is AmbienteFittizio)
                campoAmbiente.objectReferenceValue = ambiente; // non sovrascrive un controller vero già collegato
            soAdapter.ApplyModifiedProperties();

            var soSessione = new SerializedObject(sessione);
            soSessione.FindProperty("decisioni").objectReferenceValue = adapter;
            // Stesso ambiente del blocco 2: SessioneUtente vi iscrive il blocco 2 e i pannelli del blocco 3
            soSessione.FindProperty("gestoreAmbiente").objectReferenceValue = campoAmbiente.objectReferenceValue;
            soSessione.FindProperty("processoAIReale").objectReferenceValue = processo;
            soSessione.FindProperty("notifiche").objectReferenceValue = notifiche;
            soSessione.ApplyModifiedProperties();

            var soNotifiche = new SerializedObject(notifiche);
            soNotifiche.FindProperty("sessione").objectReferenceValue = sessione;
            soNotifiche.ApplyModifiedProperties();

            var soManager = new SerializedObject(manager);
            soManager.FindProperty("menuPanel").objectReferenceValue = menu;
            soManager.FindProperty("sessione").objectReferenceValue = sessione;
            soManager.FindProperty("notifiche").objectReferenceValue = notifiche;
            soManager.ApplyModifiedProperties();
        }

        private static void SceneManager_MoveToScene(GameObject go, GameObject riferimento)
        {
            if (go.scene != riferimento.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, riferimento.scene);
        }

        // =====================================================================

        /// <summary>Pannello a schermo intero: riusa quello esistente (svuotandolo) o lo crea.</summary>
        private static RectTransform PannelloVuoto<T>(string nome, Transform canvas, Transform dopo) where T : Component
        {
            var esistente = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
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
                pannello = Crea(nome, canvas);
                pannello.SetSiblingIndex(dopo.GetSiblingIndex() + 1);
            }
            Allarga(pannello, Vector2.zero, Vector2.zero);
            var img = Ottieni<Image>(pannello.gameObject);
            img.sprite = null;
            img.color = new Color(0f, 0f, 0f, 0f);
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);
            Ottieni<T>(pannello.gameObject);
            return pannello;
        }
    }
}
