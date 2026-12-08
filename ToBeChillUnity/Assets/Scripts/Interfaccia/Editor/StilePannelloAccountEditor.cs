using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Interfaccia.UI;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Ricostruisce Panel_Account con lo stile del brand ToBeChill.
    /// Menu: ToBeChill > UI > Applica stile Pannello Account.
    /// Riusa gli oggetti già collegati (campo nome, pulsante, stato, titolo) e si può rieseguire:
    /// ogni volta rigenera solo le parti che crea lui. Tutto passa da Undo (Ctrl+Z annulla).
    /// </summary>
    public static class StilePannelloAccountEditor
    {
        // ---------- Percorsi asset ----------
        internal const string CartellaSprite = "Assets/UI/Sprites/";
        internal const string CartellaBrand = "Assets/UI/Brand/";
        internal const string FontMedium = "Assets/UI/Font/PlusJakartaSans-Medium SDF.asset";
        internal const string FontBold = "Assets/UI/Font/PlusJakartaSans-Bold SDF.asset";
        internal const string FontTtfMedium = "Assets/UI/Font/PlusJakartaSans-Medium.ttf";
        internal const string FontDinamico = "Assets/UI/Font/PlusJakartaSans-Medium Dinamico SDF.asset";

        // ---------- Palette (dal logo) ----------
        internal static readonly Color Teal = Hex(0x4DEDE5);
        internal static readonly Color Lavanda = Hex(0x9C74EF);
        internal static readonly Color Link = Hex(0xB49BFF);
        internal static readonly Color SfondoCard = Hex(0x13163D, 0.92f);
        internal static readonly Color BordoCard = new Color(0.63f, 0.66f, 1f, 0.14f);
        internal static readonly Color SfondoCampo = Hex(0x090B24);
        internal static readonly Color BordoCampo = Hex(0x2B2F5E);
        internal static readonly Color BordoCampoHover = Hex(0x474C8C);
        internal static readonly Color TestoTitolo = Hex(0xF1F3FF);
        internal static readonly Color TestoCorpo = Hex(0xA9AED6);
        internal static readonly Color TestoTenue = Hex(0x8C92C0);
        internal static readonly Color TestoEtichetta = Hex(0xD3D6F0);
        internal static readonly Color TestoSuTeal = Hex(0x04122A);
        internal static readonly Color SfondoCentro = Hex(0x121440);
        internal static readonly Color SfondoBordo = Hex(0x04041A);

        // ---------- Misure (riferimento 1920x1080) ----------
        internal const float LarghezzaCard = 690f;
        internal const float RaggioCard = 36f;
        internal const float RaggioCampo = 21f;
        internal const float AltezzaCampo = 78f;
        internal const float RaggioSprite = 32f; // raggio con cui è disegnato Arrotondato.png

        internal static readonly HashSet<string> NomiGenerati = new HashSet<string>
        {
            "Card", "Contenuto", "Bagliore_Lavanda", "Bagliore_Teal"
        };

        internal static TMP_FontAsset medium, bold;
        internal static Sprite arrotondato, bordo, ombra, bagliore, lucchetto, freccia, piu, logo;

        [MenuItem("ToBeChill/UI/Applica stile Pannello Account")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;

            var trovato = Object.FindAnyObjectByType<AccountPanelUI>(FindObjectsInactive.Include);
            var pannelli = trovato != null ? new[] { trovato } : new AccountPanelUI[0];
            if (pannelli.Length == 0)
            {
                EditorUtility.DisplayDialog("ToBeChill", "Nessun AccountPanelUI nella scena aperta.\nApri InterfacciaSandbox e riprova.", "OK");
                return;
            }

            var ui = pannelli[0];
            var so = new SerializedObject(ui);
            var input = so.FindProperty("inputNomeUtente").objectReferenceValue as TMP_InputField;
            var btnAccedi = so.FindProperty("btnAccedi").objectReferenceValue as Button;
            var txtStato = so.FindProperty("txtStato").objectReferenceValue as TMP_Text;
            var txtTitolo = so.FindProperty("txtTitolo").objectReferenceValue as TMP_Text;
            if (txtTitolo == null)
            {
                var t = CercaFiglio(ui.transform, "Txt_Titolo");
                if (t != null) txtTitolo = t.GetComponent<TMP_Text>();
            }

            if (input == null || btnAccedi == null || txtStato == null || txtTitolo == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Mancano dei riferimenti in AccountPanelUI (campo nome, pulsante, stato o titolo).\nCollegali nell'Inspector e riprova.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Stile Pannello Account");
            int gruppoUndo = Undo.GetCurrentGroup();

            Transform pannello = ui.transform;

            // 1. Mette da parte gli oggetti riusati e rimuove ciò che era stato generato (o la vecchia Card)
            foreach (var t in new Transform[] { input.transform, btnAccedi.transform, txtStato.transform, txtTitolo.transform })
                Undo.SetTransformParent(t, pannello, "Sposta");

            var daEliminare = new List<GameObject>();
            foreach (Transform figlio in pannello)
                if (NomiGenerati.Contains(figlio.name)) daEliminare.Add(figlio.gameObject);
            foreach (var go in daEliminare) Undo.DestroyObjectImmediate(go);

            // 2. Pannello: dissolvenza all'apertura
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);

            // 3. Bagliori di sfondo (lavanda + teal, come il logo)
            var bagLav = Crea("Bagliore_Lavanda", pannello);
            Centra(bagLav, new Vector2(-330f, 150f), new Vector2(1150f, 1150f));
            Immagine(bagLav, bagliore, WithAlpha(Lavanda, 0.18f), sliced: false);
            var bagTeal = Crea("Bagliore_Teal", pannello);
            Centra(bagTeal, new Vector2(330f, -170f), new Vector2(1050f, 1050f));
            Immagine(bagTeal, bagliore, WithAlpha(Teal, 0.10f), sliced: false);

            // 4. Contenuto: logo sopra, card sotto
            var contenuto = Crea("Contenuto", pannello);
            Centra(contenuto, Vector2.zero, Vector2.zero);
            var vlgContenuto = Verticale(contenuto, 40f, TextAnchor.UpperCenter);
            vlgContenuto.childForceExpandWidth = false;
            var csf = Undo.AddComponent<ContentSizeFitter>(contenuto.gameObject);
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var logoRt = Crea("Logo", contenuto);
            var imgLogo = Immagine(logoRt, logo, Color.white, sliced: false);
            imgLogo.preserveAspect = true;
            Dimensioni(logoRt, 460f, 120f);

            var card = Crea("Card", contenuto);
            Dimensioni(card, LarghezzaCard, -1f);
            var vlgCard = Verticale(card, 40f, TextAnchor.UpperLeft);
            vlgCard.padding = new RectOffset(66, 66, 60, 48);

            // Ombra morbida + superficie + bordo sottile (ignorano il layout, seguono la card)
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

            // Intestazione: indicatore di avanzamento
            var intestazione = Crea("Intestazione", card);
            Orizzontale(intestazione, 9f, TextAnchor.MiddleLeft);
            Pillola(intestazione, "Passo_1", 33f, Teal);
            Pillola(intestazione, "Passo_2", 9f, BordoCampo);
            Pillola(intestazione, "Passo_3", 9f, BordoCampo);
            var txtPasso = Testo(intestazione, "Txt_Passo", "Passo 1 di 3", medium, 18f, TestoTenue, TextAlignmentOptions.MidlineLeft);
            txtPasso.margin = new Vector4(8f, 0f, 0f, 0f);

            // Titolo e sottotitolo
            var testi = Crea("Testi", card);
            Verticale(testi, 14f, TextAnchor.UpperLeft);
            Undo.SetTransformParent(txtTitolo.transform, testi, "Sposta titolo");
            StileTesto(txtTitolo, "Prenditi un momento per te", bold, 45f, TestoTitolo, TextAlignmentOptions.TopLeft);
            txtTitolo.characterSpacing = -1f;
            var txtSottotitolo = Testo(testi, "Txt_Sottotitolo",
                "Iniziamo creando il tuo profilo. Lo useremo per proporti ambienti adatti a te.",
                medium, 23f, TestoCorpo, TextAlignmentOptions.TopLeft);
            txtSottotitolo.lineSpacing = 8f;

            // ----- Gruppo nuovo profilo -----
            var gruppoNuovo = Crea("Gruppo_NuovoProfilo", card);
            Verticale(gruppoNuovo, 40f, TextAnchor.UpperLeft);

            var campo = Crea("Campo", gruppoNuovo);
            Verticale(campo, 12f, TextAnchor.UpperLeft);
            Testo(campo, "Lbl_Nome", "Come vuoi essere chiamato?", bold, 20f, TestoEtichetta, TextAlignmentOptions.MidlineLeft);
            Undo.SetTransformParent(input.transform, campo, "Sposta campo");
            StileCampo(input);
            Undo.SetTransformParent(txtStato.transform, campo, "Sposta stato");
            StileTesto(txtStato, string.Empty, medium, 19f, TestoTenue, TextAlignmentOptions.TopLeft);
            Ottieni<LayoutElement>(txtStato.gameObject).minHeight = 26f;

            Undo.SetTransformParent(btnAccedi.transform, gruppoNuovo, "Sposta pulsante");
            StilePulsantePrimario(btnAccedi);

            var btnTorna = PulsanteTesto(gruppoNuovo, "Btn_TornaAiProfili", "Torna ai profili salvati", 19f, TextAlignmentOptions.Center);

            // ----- Gruppo profili salvati (attivato a runtime se esistono profili) -----
            var gruppoProfili = Crea("Gruppo_ProfiliSalvati", card);
            Verticale(gruppoProfili, 24f, TextAnchor.UpperLeft);

            var elenco = Crea("Elenco_Profili", gruppoProfili);
            Verticale(elenco, 15f, TextAnchor.UpperLeft);
            var modello = ModelloProfilo(elenco);

            var separatore = Crea("Separatore", gruppoProfili);
            Orizzontale(separatore, 18f, TextAnchor.MiddleCenter);
            Linea(separatore, "Linea_Sx", flessibile: true);
            Testo(separatore, "Txt_Oppure", "oppure", medium, 18f, TestoTenue, TextAlignmentOptions.Center);
            Linea(separatore, "Linea_Dx", flessibile: true);

            var btnNuovo = PulsanteSecondario(gruppoProfili, "Btn_NuovoProfilo", "Crea un nuovo profilo");
            gruppoProfili.gameObject.SetActive(false);

            // ----- Piè di pagina -----
            var pie = Crea("PiePagina", card);
            Verticale(pie, 24f, TextAnchor.UpperLeft);
            Linea(pie, "Divisore", flessibile: false);
            var riga = Crea("Riga", pie);
            Orizzontale(riga, 12f, TextAnchor.MiddleLeft);
            Icona(riga, "Icona_Lucchetto", lucchetto, 20f, TestoTenue);
            var txtPrivacy = Testo(riga, "Txt_Privacy", "Il profilo resta su questo dispositivo", medium, 18f, TestoTenue, TextAlignmentOptions.MidlineLeft);
            Ottieni<LayoutElement>(txtPrivacy.gameObject).flexibleWidth = 1f;
            var btnComeFunziona = PulsanteTesto(riga, "Btn_ComeFunziona", "Come funziona?", 20f, TextAlignmentOptions.MidlineRight);

            // 5. Sfondo procedurale con i colori del brand
            var sfondo = Object.FindAnyObjectByType<ProceduralBgTexture>(FindObjectsInactive.Include);
            if (sfondo != null)
            {
                var soSfondo = new SerializedObject(sfondo);
                soSfondo.FindProperty("centroColore").colorValue = SfondoCentro;
                soSfondo.FindProperty("bordoColore").colorValue = SfondoBordo;
                soSfondo.FindProperty("intensitaGrana").floatValue = 0.02f;
                soSfondo.ApplyModifiedProperties();
            }

            // 6. Collega i riferimenti di AccountPanelUI
            so.FindProperty("txtTitolo").objectReferenceValue = txtTitolo;
            so.FindProperty("txtSottotitolo").objectReferenceValue = txtSottotitolo;
            so.FindProperty("gruppoNuovoProfilo").objectReferenceValue = gruppoNuovo.gameObject;
            so.FindProperty("btnTornaAiProfili").objectReferenceValue = btnTorna;
            so.FindProperty("gruppoProfiliSalvati").objectReferenceValue = gruppoProfili.gameObject;
            so.FindProperty("contenitoreProfili").objectReferenceValue = elenco;
            so.FindProperty("modelloProfilo").objectReferenceValue = modello;
            so.FindProperty("btnNuovoProfilo").objectReferenceValue = btnNuovo;
            so.FindProperty("btnComeFunziona").objectReferenceValue = btnComeFunziona;
            so.FindProperty("coloreMessaggioNeutro").colorValue = TestoTenue;
            so.FindProperty("coloreMessaggioPositivo").colorValue = Teal;
            so.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(gruppoUndo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenuto);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = ui.gameObject;
            Debug.Log("[ToBeChill] Stile del Pannello Account applicato. Salva la scena (Ctrl+S); Ctrl+Z per annullare.");
        }

        // =====================================================================
        // Asset
        // =====================================================================

        internal static bool PreparaAsset()
        {
            AssetDatabase.Refresh();

            arrotondato = ConfiguraSprite(CartellaSprite + "Arrotondato.png", new Vector4(33, 33, 33, 33));
            bordo = ConfiguraSprite(CartellaSprite + "Arrotondato_Bordo.png", new Vector4(33, 33, 33, 33));
            ombra = ConfiguraSprite(CartellaSprite + "Ombra.png", new Vector4(80, 80, 80, 80));
            bagliore = ConfiguraSprite(CartellaSprite + "Bagliore.png", Vector4.zero);
            lucchetto = ConfiguraSprite(CartellaSprite + "Icona_Lucchetto.png", Vector4.zero);
            freccia = ConfiguraSprite(CartellaSprite + "Icona_Freccia.png", Vector4.zero);
            piu = ConfiguraSprite(CartellaSprite + "Icona_Piu.png", Vector4.zero);
            logo = ConfiguraSprite(CartellaBrand + "Logo_Banner.png", Vector4.zero);
            ConfiguraSprite(CartellaBrand + "Logo_Icona.png", Vector4.zero);

            medium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontMedium);
            bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontBold);

            if (arrotondato == null || bordo == null || ombra == null || bagliore == null || logo == null
                || lucchetto == null || freccia == null || piu == null || medium == null || bold == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Mancano alcuni asset in Assets/UI (sprite, logo o font Plus Jakarta Sans SDF). Controlla la Console.", "OK");
                return false;
            }

            AggiungiFallbackDinamico();
            return true;
        }

        internal static Sprite ConfiguraSprite(string percorso, Vector4 bordoSlice)
        {
            var importer = AssetImporter.GetAtPath(percorso) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[ToBeChill] Asset non trovato: {percorso}");
                return null;
            }

            bool cambia = importer.textureType != TextureImporterType.Sprite
                          || importer.spriteBorder != bordoSlice
                          || importer.mipmapEnabled
                          || !importer.alphaIsTransparency;
            if (cambia)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = bordoSlice;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(percorso);
        }

        /// <summary>
        /// I due font SDF del progetto sono statici e contengono solo caratteri ASCII:
        /// lettere accentate (à, è, ò...) nei nomi utente non comparirebbero.
        /// Crea un font dinamico dal .ttf e lo aggiunge come fallback.
        /// </summary>
        internal static void AggiungiFallbackDinamico()
        {
            try
            {
                var dinamico = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDinamico);
                if (dinamico == null)
                {
                    var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtfMedium);
                    if (ttf == null)
                    {
                        Debug.LogWarning($"[ToBeChill] {FontTtfMedium} non trovato: niente fallback per le lettere accentate.");
                        return;
                    }

                    dinamico = TMP_FontAsset.CreateFontAsset(ttf);
                    dinamico.name = "PlusJakartaSans-Medium Dinamico SDF";
                    AssetDatabase.CreateAsset(dinamico, FontDinamico);
                    if (dinamico.material != null)
                    {
                        dinamico.material.name = dinamico.name + " Material";
                        AssetDatabase.AddObjectToAsset(dinamico.material, dinamico);
                    }
                    if (dinamico.atlasTextures != null)
                    {
                        foreach (var tex in dinamico.atlasTextures)
                        {
                            if (tex == null) continue;
                            tex.name = dinamico.name + " Atlas";
                            AssetDatabase.AddObjectToAsset(tex, dinamico);
                        }
                    }
                    AssetDatabase.SaveAssets();
                }

                foreach (var statico in new[] { medium, bold })
                {
                    if (statico.fallbackFontAssetTable == null) statico.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!statico.fallbackFontAssetTable.Contains(dinamico))
                    {
                        statico.fallbackFontAssetTable.Add(dinamico);
                        EditorUtility.SetDirty(statico);
                    }
                }
                AssetDatabase.SaveAssets();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ToBeChill] Fallback dinamico non creato ({e.Message}). Le lettere accentate potrebbero non comparire.");
            }
        }

        // =====================================================================
        // Componenti stilizzati
        // =====================================================================

        internal static void StileCampo(TMP_InputField input)
        {
            var go = input.gameObject;
            Dimensioni(input.transform as RectTransform, -1f, AltezzaCampo);

            var img = Ottieni<Image>(go);
            Undo.RecordObject(img, "Stile campo");
            ImpostaImmagine(img, arrotondato, SfondoCampo, true, RaggioCampo);

            // Bordo: cambia colore con hover e focus tramite la transizione del campo
            var bordoT = go.transform.Find("Bordo") as RectTransform;
            if (bordoT == null) bordoT = Crea("Bordo", go.transform);
            bordoT.SetAsFirstSibling();
            Allarga(bordoT, Vector2.zero, Vector2.zero);
            var imgBordo = Immagine(bordoT, bordo, Color.white, sliced: true, raggio: RaggioCampo);

            Undo.RecordObject(input, "Stile campo");
            input.transition = Selectable.Transition.ColorTint;
            input.targetGraphic = imgBordo;
            input.colors = Tinte(BordoCampo, BordoCampoHover, Teal, Teal, WithAlpha(BordoCampo, 0.5f));
            input.characterLimit = 24;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = Teal;
            input.caretWidth = 2;
            input.selectionColor = WithAlpha(Teal, 0.3f);
            input.fontAsset = medium;
            input.pointSize = 26f;

            if (input.textViewport != null)
            {
                Undo.RecordObject(input.textViewport, "Stile campo");
                input.textViewport.anchorMin = Vector2.zero;
                input.textViewport.anchorMax = Vector2.one;
                input.textViewport.offsetMin = new Vector2(24f, 6f);
                input.textViewport.offsetMax = new Vector2(-24f, -6f);
            }
            if (input.placeholder is TMP_Text ph)
                StileTesto(ph, "Il tuo nome", medium, 26f, TestoTenue, TextAlignmentOptions.MidlineLeft);
            if (input.textComponent != null)
            {
                Undo.RecordObject(input.textComponent, "Stile campo");
                input.textComponent.font = medium;
                input.textComponent.fontSize = 26f;
                input.textComponent.color = TestoTitolo;
                input.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }

        internal static void StilePulsantePrimario(Button btn)
        {
            var go = btn.gameObject;
            Dimensioni(btn.transform as RectTransform, -1f, AltezzaCampo);

            var img = Ottieni<Image>(go);
            Undo.RecordObject(img, "Stile pulsante");
            ImpostaImmagine(img, arrotondato, Teal, true, RaggioCampo);

            Undo.RecordObject(btn, "Stile pulsante");
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = img;
            btn.colors = Tinte(Color.white, new Color(0.86f, 0.96f, 0.96f), new Color(0.72f, 0.84f, 0.84f), Color.white,
                new Color(1f, 1f, 1f, 0.35f));

            var hlg = Ottieni<HorizontalLayoutGroup>(go);
            Undo.RecordObject(hlg, "Stile pulsante");
            ConfiguraLayout(hlg, 12f, TextAnchor.MiddleCenter);

            var etichetta = go.GetComponentInChildren<TMP_Text>(true);
            if (etichetta != null)
            {
                StileTesto(etichetta, "Continua", bold, 26f, TestoSuTeal, TextAlignmentOptions.Center);
                etichetta.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var vecchiaIcona = go.transform.Find("Icona");
            if (vecchiaIcona != null) Undo.DestroyObjectImmediate(vecchiaIcona.gameObject);
            Icona(go.transform as RectTransform, "Icona", freccia, 24f, TestoSuTeal);
        }

        internal static Button PulsanteSecondario(RectTransform padre, string nome, string testo)
        {
            var rt = Crea(nome, padre);
            Dimensioni(rt, -1f, 72f);
            var img = Immagine(rt, bordo, Color.white, sliced: true, raggio: RaggioCampo);
            img.raycastTarget = true;
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = img;
            btn.colors = Tinte(Hex(0x3A3F75), Teal, Hex(0x3BC4BE), Hex(0x3A3F75), WithAlpha(BordoCampo, 0.5f));
            Orizzontale(rt, 12f, TextAnchor.MiddleCenter);
            Icona(rt, "Icona", piu, 20f, TestoEtichetta);
            Testo(rt, "Txt", testo, bold, 22f, TestoEtichetta, TextAlignmentOptions.Center);
            return btn;
        }

        internal static Button PulsanteTesto(RectTransform padre, string nome, string testo, float dimensione, TextAlignmentOptions allineamento)
        {
            var tmp = Testo(padre, nome, testo, bold, dimensione, Link, allineamento);
            tmp.raycastTarget = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var btn = Undo.AddComponent<Button>(tmp.gameObject);
            btn.targetGraphic = tmp;
            btn.colors = Tinte(Color.white, new Color(0.8f, 0.95f, 1f), new Color(0.7f, 0.7f, 0.85f), Color.white, new Color(1f, 1f, 1f, 0.4f));
            return btn;
        }

        internal static ProfiloVoceUI ModelloProfilo(RectTransform padre)
        {
            var rt = Crea("Tpl_Profilo", padre);
            Dimensioni(rt, -1f, 90f);
            var fondo = Immagine(rt, arrotondato, SfondoCampo, sliced: true, raggio: RaggioCampo);
            fondo.raycastTarget = true;

            var hlg = Orizzontale(rt, 18f, TextAnchor.MiddleLeft);
            hlg.padding = new RectOffset(22, 26, 0, 0);

            var bordoRt = Crea("Bordo", rt);
            Ignora(bordoRt);
            Allarga(bordoRt, Vector2.zero, Vector2.zero);
            var imgBordo = Immagine(bordoRt, bordo, Color.white, sliced: true, raggio: RaggioCampo);

            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = imgBordo;
            btn.colors = Tinte(BordoCampo, Teal, Hex(0x3BC4BE), Teal, WithAlpha(BordoCampo, 0.5f));

            var avatar = Crea("Avatar", rt);
            Dimensioni(avatar, 54f, 54f);
            Immagine(avatar, arrotondato, Lavanda, sliced: true, raggio: 27f);
            var iniziale = Testo(avatar, "Txt_Iniziale", "M", bold, 23f, TestoSuTeal, TextAlignmentOptions.Center);
            Allarga(iniziale.rectTransform, Vector2.zero, Vector2.zero);
            Ottieni<LayoutElement>(iniziale.gameObject).ignoreLayout = true;

            var testi = Crea("Testi", rt);
            Verticale(testi, 3f, TextAnchor.MiddleLeft);
            Ottieni<LayoutElement>(testi.gameObject).flexibleWidth = 1f;
            var nome = Testo(testi, "Txt_Nome", "Nome", bold, 23f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            var dettaglio = Testo(testi, "Txt_Dettaglio", "Ultimo accesso: oggi", medium, 18f, TestoCorpo, TextAlignmentOptions.MidlineLeft);

            Icona(rt, "Icona_Freccia", freccia, 24f, Teal);

            var voce = Undo.AddComponent<ProfiloVoceUI>(rt.gameObject);
            var so = new SerializedObject(voce);
            so.FindProperty("pulsante").objectReferenceValue = btn;
            so.FindProperty("txtIniziale").objectReferenceValue = iniziale;
            so.FindProperty("txtNome").objectReferenceValue = nome;
            so.FindProperty("txtDettaglio").objectReferenceValue = dettaglio;
            so.ApplyModifiedPropertiesWithoutUndo();

            rt.gameObject.SetActive(false);
            return voce;
        }

        // =====================================================================
        // Helper di base
        // =====================================================================

        internal static RectTransform Crea(string nome, Transform padre)
        {
            var go = new GameObject(nome, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Crea " + nome);
            go.layer = padre.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(padre, false);
            return rt;
        }

        internal static T Ottieni<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : Undo.AddComponent<T>(go);
        }

        internal static Image Immagine(RectTransform rt, Sprite sprite, Color colore, bool sliced, float raggio = RaggioSprite)
        {
            var img = Ottieni<Image>(rt.gameObject);
            ImpostaImmagine(img, sprite, colore, sliced, raggio);
            img.raycastTarget = false;
            return img;
        }

        internal static void ImpostaImmagine(Image img, Sprite sprite, Color colore, bool sliced, float raggio)
        {
            img.sprite = sprite;
            img.color = colore;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.fillCenter = true;
            // Lo sprite ha raggio 32 px: il moltiplicatore lo porta al raggio voluto
            img.pixelsPerUnitMultiplier = sliced ? RaggioSprite / Mathf.Max(raggio, 1f) : 1f;
        }

        internal static TextMeshProUGUI Testo(RectTransform padre, string nome, string testo, TMP_FontAsset font,
            float dimensione, Color colore, TextAlignmentOptions allineamento)
        {
            var rt = Crea(nome, padre);
            var tmp = Undo.AddComponent<TextMeshProUGUI>(rt.gameObject);
            StileTesto(tmp, testo, font, dimensione, colore, allineamento);
            tmp.raycastTarget = false;
            return tmp;
        }

        internal static void StileTesto(TMP_Text tmp, string testo, TMP_FontAsset font, float dimensione, Color colore,
            TextAlignmentOptions allineamento)
        {
            Undo.RecordObject(tmp, "Stile testo");
            tmp.text = testo;
            tmp.font = font;
            tmp.fontSize = dimensione;
            tmp.enableAutoSizing = false;
            tmp.fontStyle = FontStyles.Normal;
            tmp.color = colore;
            tmp.alignment = allineamento;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.richText = true;
        }

        internal static VerticalLayoutGroup Verticale(RectTransform rt, float spaziatura, TextAnchor allineamento)
        {
            var vlg = Ottieni<VerticalLayoutGroup>(rt.gameObject);
            ConfiguraLayout(vlg, spaziatura, allineamento);
            vlg.childForceExpandWidth = true;
            return vlg;
        }

        internal static HorizontalLayoutGroup Orizzontale(RectTransform rt, float spaziatura, TextAnchor allineamento)
        {
            var hlg = Ottieni<HorizontalLayoutGroup>(rt.gameObject);
            ConfiguraLayout(hlg, spaziatura, allineamento);
            return hlg;
        }

        internal static void ConfiguraLayout(HorizontalOrVerticalLayoutGroup g, float spaziatura, TextAnchor allineamento)
        {
            g.spacing = spaziatura;
            g.childAlignment = allineamento;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            g.childScaleWidth = false;
            g.childScaleHeight = false;
            g.padding = new RectOffset(0, 0, 0, 0);
        }

        /// <summary>Dimensione preferita via LayoutElement (-1 = lascia decidere al layout).</summary>
        internal static void Dimensioni(RectTransform rt, float larghezza, float altezza)
        {
            var le = Ottieni<LayoutElement>(rt.gameObject);
            Undo.RecordObject(le, "Dimensioni");
            le.ignoreLayout = false;
            le.preferredWidth = larghezza;
            le.minWidth = larghezza > 0 ? larghezza : -1f;
            le.preferredHeight = altezza;
            le.minHeight = altezza > 0 ? altezza : -1f;
            if (larghezza > 0) rt.sizeDelta = new Vector2(larghezza, rt.sizeDelta.y);
            if (altezza > 0) rt.sizeDelta = new Vector2(rt.sizeDelta.x, altezza);
        }

        internal static void Ignora(RectTransform rt)
        {
            Ottieni<LayoutElement>(rt.gameObject).ignoreLayout = true;
        }

        internal static void Allarga(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        internal static void Centra(RectTransform rt, Vector2 posizione, Vector2 dimensione)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = posizione;
            rt.sizeDelta = dimensione;
        }

        internal static void Pillola(RectTransform padre, string nome, float larghezza, Color colore)
        {
            var rt = Crea(nome, padre);
            Dimensioni(rt, larghezza, 9f);
            Immagine(rt, arrotondato, colore, sliced: true, raggio: 4.5f);
        }

        internal static void Linea(RectTransform padre, string nome, bool flessibile)
        {
            var rt = Crea(nome, padre);
            var le = Ottieni<LayoutElement>(rt.gameObject);
            le.preferredHeight = le.minHeight = 2f;
            if (flessibile) le.flexibleWidth = 1f;
            var img = Ottieni<Image>(rt.gameObject);
            img.sprite = null;
            img.color = BordoCard;
            img.raycastTarget = false;
        }

        internal static void Icona(RectTransform padre, string nome, Sprite sprite, float lato, Color colore)
        {
            var rt = Crea(nome, padre);
            Dimensioni(rt, lato, lato);
            var img = Immagine(rt, sprite, colore, sliced: false);
            img.preserveAspect = true;
        }

        internal static ColorBlock Tinte(Color normale, Color hover, Color premuto, Color selezionato, Color disattivo)
        {
            var c = ColorBlock.defaultColorBlock;
            c.normalColor = normale;
            c.highlightedColor = hover;
            c.pressedColor = premuto;
            c.selectedColor = selezionato;
            c.disabledColor = disattivo;
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.15f;
            return c;
        }

        internal static Transform CercaFiglio(Transform radice, string nome)
        {
            foreach (Transform figlio in radice)
            {
                if (figlio.name == nome) return figlio;
                var trovato = CercaFiglio(figlio, nome);
                if (trovato != null) return trovato;
            }
            return null;
        }

        internal static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        internal static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
