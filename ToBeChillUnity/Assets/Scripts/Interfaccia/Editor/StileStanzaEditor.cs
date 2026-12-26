using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Contracts;
using ToBeChill.Ambienti;
using ToBeChill.Decisioni;
using ToBeChill.Interfaccia.Session;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;
using static ToBeChill.Interfaccia.EditorTools.StileConsensoEditor;
using static ToBeChill.Interfaccia.EditorTools.StileQuestionarioEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Crea (o ricrea) Panel_Stanza: la scheda dei comandi dentro la stanza (cursori, adattamento,
    /// velocità della visuale, ritorno al menu) e il pulsante per riaprirla. La collega a UIManager e a SessioneUtente.
    /// Menu: ToBeChill > UI > Crea comandi della stanza. Rieseguibile; passa da Undo.
    /// </summary>
    public static class StileStanzaEditor
    {
        private const float LarghezzaScheda = 440f;

        [MenuItem("ToBeChill/UI/Crea comandi della stanza")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;
            var cursoriIcona = ConfiguraSprite(CartellaSprite + "Icona_Cursori.png", Vector4.zero);

            var manager = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            var menu = Object.FindAnyObjectByType<MenuPanelUI>(FindObjectsInactive.Include);
            var sessione = Object.FindAnyObjectByType<SessioneUtente>(FindObjectsInactive.Include);
            if (manager == null || menu == null || sessione == null || cursoriIcona == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Servono UIManager, Panel_Menu e l'oggetto Sessione.\nEsegui prima 'Crea Menu e collegamento al blocco Decisioni'.", "OK");
                return;
            }
            Transform canvas = menu.transform.parent;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Comandi della stanza");
            int gruppoUndo = Undo.GetCurrentGroup();

            // 1. Pannello senza sfondo: dietro deve vedersi la stanza 3D
            var esistente = Object.FindAnyObjectByType<StanzaPanelUI>(FindObjectsInactive.Include);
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
                pannello = Crea("Panel_Stanza", canvas);
                pannello.SetSiblingIndex(menu.transform.GetSiblingIndex() + 1);
            }
            Allarga(pannello, Vector2.zero, Vector2.zero);
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);
            var ui = Ottieni<StanzaPanelUI>(pannello.gameObject);

            // 2. Scheda dei comandi (in basso a sinistra)
            var scheda = Crea("Comandi", pannello);
            scheda.anchorMin = scheda.anchorMax = scheda.pivot = Vector2.zero;
            scheda.anchoredPosition = new Vector2(40f, 40f);
            scheda.sizeDelta = new Vector2(LarghezzaScheda, 0f);
            Verticale(scheda, 18f, TextAnchor.UpperLeft).padding = new RectOffset(28, 28, 26, 24);
            var csf = Undo.AddComponent<ContentSizeFitter>(scheda.gameObject);
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            SuperficieCard(scheda);

            var testa = Crea("Testa", scheda);
            Orizzontale(testa, 12f, TextAnchor.MiddleLeft);
            var txtStanza = Testo(testa, "Txt_Stanza", "Foresta", bold, 26f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            Ottieni<LayoutElement>(txtStanza.gameObject).flexibleWidth = 1f;
            var btnNascondi = PulsanteTesto(testa, "Btn_Nascondi", "Nascondi", 17f, TextAlignmentOptions.MidlineRight);

            var txtStato = Testo(scheda, "Txt_Stato", string.Empty, medium, 17f, TestoTenue, TextAlignmentOptions.TopLeft);

            var voci = new List<(Parametro, Slider, TMP_Text)>();
            foreach (Parametro p in System.Enum.GetValues(typeof(Parametro)))
                voci.Add(RigaCursore(scheda, p));

            Linea(scheda, "Divisore", flessibile: false);

            // Adattamento automatico
            var rigaAdatt = Crea("Adattamento", scheda);
            Orizzontale(rigaAdatt, 16f, TextAnchor.MiddleLeft);
            var gruppoAdatt = Ottieni<CanvasGroup>(rigaAdatt.gameObject);
            var testiAdatt = Crea("Testi", rigaAdatt);
            Verticale(testiAdatt, 2f, TextAnchor.MiddleLeft);
            Ottieni<LayoutElement>(testiAdatt.gameObject).flexibleWidth = 1f;
            Testo(testiAdatt, "Txt_Titolo", "Adattamento automatico", bold, 19f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            var txtDescrizione = Testo(testiAdatt, "Txt_Descrizione", "La stanza si adatta gradualmente a come ti senti",
                medium, 16f, TestoCorpo, TextAlignmentOptions.MidlineLeft);
            var tglAdattamento = Interruttore(rigaAdatt);

            Linea(scheda, "Divisore_Visuale", flessibile: false);

            // Velocità della visuale (GuardaIntorno del blocco 4)
            var visuale = Crea("Visuale", scheda);
            Verticale(visuale, 8f, TextAnchor.UpperLeft);
            var testaVisuale = Crea("Etichette", visuale);
            Orizzontale(testaVisuale, 8f, TextAnchor.MiddleLeft);
            var nomeVisuale = Testo(testaVisuale, "Txt_Nome", "Velocità della visuale", bold, 18f, TestoEtichetta,
                TextAlignmentOptions.MidlineLeft);
            Ottieni<LayoutElement>(nomeVisuale.gameObject).flexibleWidth = 1f;
            var txtVisuale = Testo(testaVisuale, "Txt_Valore", "Normale · ×1,0", medium, 17f, TestoTenue,
                TextAlignmentOptions.MidlineRight);
            var btnVisualeNormale = PulsanteTesto(testaVisuale, "Btn_Normale", "Normale", 16f, TextAlignmentOptions.MidlineRight);
            var sldVisuale = CreaSlider(visuale);
            sldVisuale.minValue = GuardaIntorno.SensibilitaMin;
            sldVisuale.maxValue = GuardaIntorno.SensibilitaMax;
            sldVisuale.value = 1f;
            Testo(visuale, "Txt_Aiuto", "Tieni premuto il tasto destro del mouse, o usa le frecce, per guardarti intorno.",
                medium, 15f, TestoTenue, TextAlignmentOptions.TopLeft);

            var txtNota = Testo(scheda, "Txt_Nota", string.Empty, medium, 16f, TestoCorpo, TextAlignmentOptions.TopLeft);

            var btnMenu = PulsanteContorno(scheda, "Btn_Menu", "Torna al menu");
            Dimensioni(btnMenu.transform as RectTransform, 300f, 56f);

            // 3. Pulsante per riaprire la scheda quando è nascosta
            var btnMostraRt = Crea("Btn_Mostra", pannello);
            btnMostraRt.anchorMin = btnMostraRt.anchorMax = btnMostraRt.pivot = Vector2.zero;
            btnMostraRt.anchoredPosition = new Vector2(40f, 40f);
            var imgMostra = Immagine(btnMostraRt, arrotondato, SfondoCard, sliced: true, raggio: 22f);
            imgMostra.raycastTarget = true;
            var bordoMostra = Crea("Bordo", btnMostraRt);
            Ignora(bordoMostra);
            Allarga(bordoMostra, Vector2.zero, Vector2.zero);
            var imgBordoMostra = Immagine(bordoMostra, bordo, Color.white, sliced: true, raggio: 22f);
            var hlg = Orizzontale(btnMostraRt, 10f, TextAnchor.MiddleLeft);
            hlg.padding = new RectOffset(18, 22, 12, 12);
            var csfMostra = Undo.AddComponent<ContentSizeFitter>(btnMostraRt.gameObject);
            csfMostra.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csfMostra.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Icona(btnMostraRt, "Icona", cursoriIcona, 20f, Teal);
            Testo(btnMostraRt, "Txt", "Comandi", bold, 18f, TestoEtichetta, TextAlignmentOptions.MidlineLeft)
                .textWrappingMode = TextWrappingModes.NoWrap;
            var btnMostra = Undo.AddComponent<Button>(btnMostraRt.gameObject);
            btnMostra.targetGraphic = imgBordoMostra;
            btnMostra.colors = Tinte(BordoCampo, Teal, Hex(0x3BC4BE), BordoCampo, BordoCampo);
            btnMostraRt.gameObject.SetActive(false);

            // 3b. Avviso di caricamento (in alto a sinistra): si vede anche con i comandi nascosti
            var avviso = Crea("Avviso_Caricamento", pannello);
            avviso.anchorMin = avviso.anchorMax = avviso.pivot = new Vector2(0f, 1f);
            avviso.anchoredPosition = new Vector2(40f, -40f);
            Immagine(avviso, arrotondato, SfondoCard, sliced: true, raggio: 22f);
            var bordoAvviso = Crea("Bordo", avviso);
            Ignora(bordoAvviso);
            Allarga(bordoAvviso, Vector2.zero, Vector2.zero);
            Immagine(bordoAvviso, bordo, BordoCard, sliced: true, raggio: 22f);
            var hlgAvviso = Orizzontale(avviso, 10f, TextAnchor.MiddleLeft);
            hlgAvviso.padding = new RectOffset(18, 22, 12, 12);
            var csfAvviso = Undo.AddComponent<ContentSizeFitter>(avviso.gameObject);
            csfAvviso.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csfAvviso.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var gruppoAvviso = Ottieni<CanvasGroup>(avviso.gameObject);
            gruppoAvviso.blocksRaycasts = false;
            gruppoAvviso.interactable = false;
            var pallinoAvviso = Crea("Pallino", avviso);
            Dimensioni(pallinoAvviso, 12f, 12f);
            Immagine(pallinoAvviso, arrotondato, Lavanda, sliced: true, raggio: 6f);
            Testo(avviso, "Txt", "Caricamento della stanza...", medium, 18f, TestoEtichetta, TextAlignmentOptions.MidlineLeft)
                .textWrappingMode = TextWrappingModes.NoWrap;
            avviso.gameObject.SetActive(false);

            // 4. Collegamenti del pannello
            var so = new SerializedObject(ui);
            so.FindProperty("txtStanza").objectReferenceValue = txtStanza;
            so.FindProperty("txtStato").objectReferenceValue = txtStato;
            so.FindProperty("avvisoCaricamento").objectReferenceValue = avviso.gameObject;
            var lista = so.FindProperty("cursori");
            lista.arraySize = voci.Count;
            for (int i = 0; i < voci.Count; i++)
            {
                var el = lista.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("parametro").enumValueIndex = (int)voci[i].Item1;
                el.FindPropertyRelative("slider").objectReferenceValue = voci[i].Item2;
                el.FindPropertyRelative("txtValore").objectReferenceValue = voci[i].Item3;
            }
            so.FindProperty("tglAdattamento").objectReferenceValue = tglAdattamento;
            so.FindProperty("gruppoAdattamento").objectReferenceValue = gruppoAdatt;
            so.FindProperty("txtAdattamentoDescrizione").objectReferenceValue = txtDescrizione;
            so.FindProperty("txtNota").objectReferenceValue = txtNota;
            so.FindProperty("sldVisuale").objectReferenceValue = sldVisuale;
            so.FindProperty("txtVisuale").objectReferenceValue = txtVisuale;
            so.FindProperty("btnVisualeNormale").objectReferenceValue = btnVisualeNormale;
            so.FindProperty("comandi").objectReferenceValue = scheda.gameObject;
            so.FindProperty("btnMenu").objectReferenceValue = btnMenu;
            so.FindProperty("btnNascondi").objectReferenceValue = btnNascondi;
            so.FindProperty("btnMostra").objectReferenceValue = btnMostra;
            so.ApplyModifiedProperties();

            // 5. UIManager: pannello e sfondo da nascondere nella stanza
            var sfondo = Object.FindAnyObjectByType<ProceduralBgTexture>(FindObjectsInactive.Include);
            var soManager = new SerializedObject(manager);
            soManager.FindProperty("stanzaPanel").objectReferenceValue = ui;
            if (sfondo != null) soManager.FindProperty("sfondoInterfaccia").objectReferenceValue = sfondo.gameObject;
            soManager.ApplyModifiedProperties();

            // 6. SessioneUtente: il pannello ascolta StatoAmbiente/ModificaApplicata
            var soSessione = new SerializedObject(sessione);
            var campoGestore = soSessione.FindProperty("gestoreAmbiente");
            if (campoGestore.objectReferenceValue == null)
            {
                var adapter = sessione.GetComponent<DecisionUnityAdapter>();
                if (adapter != null)
                    campoGestore.objectReferenceValue = new SerializedObject(adapter).FindProperty("gestoreAmbiente").objectReferenceValue;
            }
            var ascoltatori = soSessione.FindProperty("ascoltatoriAmbiente");
            bool presente = false;
            for (int i = 0; i < ascoltatori.arraySize; i++)
                presente |= ascoltatori.GetArrayElementAtIndex(i).objectReferenceValue == ui;
            if (!presente)
            {
                ascoltatori.arraySize++;
                ascoltatori.GetArrayElementAtIndex(ascoltatori.arraySize - 1).objectReferenceValue = ui;
            }
            soSessione.ApplyModifiedProperties();

            pannello.gameObject.SetActive(false);

            Undo.CollapseUndoOperations(gruppoUndo);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Selection.activeGameObject = pannello.gameObject;
            Debug.Log("[ToBeChill] Panel_Stanza creato e collegato. Salva la scena (Ctrl+S).");
        }

        // ---------------------------------------------------------------------

        private static (Parametro, Slider, TMP_Text) RigaCursore(RectTransform padre, Parametro parametro)
        {
            var riga = Crea("Cursore_" + parametro, padre);
            Verticale(riga, 8f, TextAnchor.UpperLeft);

            var etichette = Crea("Etichette", riga);
            Orizzontale(etichette, 8f, TextAnchor.MiddleLeft);
            var nome = Testo(etichette, "Txt_Nome", TestiUI.NomeParametro(parametro), bold, 18f, TestoEtichetta,
                TextAlignmentOptions.MidlineLeft);
            Ottieni<LayoutElement>(nome.gameObject).flexibleWidth = 1f;
            var valore = Testo(etichette, "Txt_Valore", "70%", medium, 17f, TestoTenue, TextAlignmentOptions.MidlineRight);

            return (parametro, CreaSlider(riga), valore);
        }

        /// <summary>Slider uGUI costruito a mano: binario 8 px, riempimento teal, maniglia rotonda.</summary>
        private static Slider CreaSlider(RectTransform padre)
        {
            var rt = Crea("Slider", padre);
            Dimensioni(rt, -1f, 28f);

            var binario = Crea("Binario", rt);
            binario.anchorMin = new Vector2(0f, 0.5f);
            binario.anchorMax = new Vector2(1f, 0.5f);
            binario.offsetMin = new Vector2(0f, -4f);
            binario.offsetMax = new Vector2(0f, 4f);
            Immagine(binario, arrotondato, BordoCampo, sliced: true, raggio: 4f);

            var areaRiemp = Crea("AreaRiempimento", rt);
            areaRiemp.anchorMin = new Vector2(0f, 0.5f);
            areaRiemp.anchorMax = new Vector2(1f, 0.5f);
            areaRiemp.offsetMin = new Vector2(0f, -4f);
            areaRiemp.offsetMax = new Vector2(0f, 4f);
            var riemp = Crea("Riempimento", areaRiemp);
            riemp.anchorMin = Vector2.zero;
            riemp.anchorMax = new Vector2(0.7f, 1f);
            riemp.offsetMin = riemp.offsetMax = Vector2.zero;
            Immagine(riemp, arrotondato, Teal, sliced: true, raggio: 4f);

            var areaManiglia = Crea("AreaManiglia", rt);
            Allarga(areaManiglia, Vector2.zero, Vector2.zero);
            var maniglia = Crea("Maniglia", areaManiglia);
            maniglia.anchorMin = new Vector2(0.7f, 0f);
            maniglia.anchorMax = new Vector2(0.7f, 1f);
            maniglia.sizeDelta = new Vector2(24f, -4f);
            var imgManiglia = Immagine(maniglia, arrotondato, TestoTitolo, sliced: true, raggio: 12f);
            imgManiglia.raycastTarget = true;

            var slider = Undo.AddComponent<Slider>(rt.gameObject);
            slider.fillRect = riemp;
            slider.handleRect = maniglia;
            slider.targetGraphic = imgManiglia;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = 0.7f;
            slider.transition = Selectable.Transition.ColorTint;
            slider.colors = Tinte(new Color(0.9f, 0.9f, 0.9f, 1f), Color.white, new Color(0.75f, 0.95f, 0.95f, 1f),
                Color.white, new Color(1f, 1f, 1f, 0.4f));
            return slider;
        }

        private static Toggle Interruttore(RectTransform padre)
        {
            var rt = Crea("Tgl_Adattamento", padre);
            Dimensioni(rt, 64f, 36f);

            var binario = Crea("Binario", rt);
            Allarga(binario, Vector2.zero, Vector2.zero);
            var imgBinario = Immagine(binario, arrotondato, BordoCampo, sliced: true, raggio: 18f);
            imgBinario.raycastTarget = true;

            var pomello = Crea("Pomello", rt);
            pomello.anchorMin = pomello.anchorMax = new Vector2(0f, 0.5f);
            pomello.pivot = new Vector2(0.5f, 0.5f);
            pomello.sizeDelta = new Vector2(28f, 28f);
            pomello.anchoredPosition = new Vector2(18f, 0f);
            var imgPomello = Immagine(pomello, arrotondato, TestoEtichetta, sliced: true, raggio: 14f);

            var toggle = Undo.AddComponent<Toggle>(rt.gameObject);
            toggle.isOn = false;
            toggle.graphic = null;
            toggle.targetGraphic = imgBinario;
            toggle.transition = Selectable.Transition.ColorTint;
            toggle.colors = Tinte(new Color(0.9f, 0.9f, 0.9f, 1f), Color.white, new Color(0.75f, 0.75f, 0.75f, 1f),
                new Color(0.9f, 0.9f, 0.9f, 1f), new Color(1f, 1f, 1f, 0.4f));

            ImpostaAspetto(toggle, pomello, 18f, 46f,
                (imgBinario, Teal, BordoCampo),
                (imgPomello, TestoTitolo, TestoEtichetta));
            return toggle;
        }
    }
}
