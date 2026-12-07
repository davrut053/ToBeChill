using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using ToBeChill.Interfaccia.UI;
using static ToBeChill.Interfaccia.EditorTools.StilePannelloAccountEditor;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Ricostruisce Panel_Questionario con lo stile del Pannello Account.
    /// Menu: ToBeChill > UI > Applica stile Questionario.
    /// Riusa i 7 Toggle, il titolo e il pulsante già collegati; si può rieseguire; tutto passa da Undo.
    /// </summary>
    public static class StileQuestionarioEditor
    {
        private const float LarghezzaCardQuestionario = 1180f;
        private static readonly Color Avviso = Hex(0xF5C27A);

        private static readonly HashSet<string> NomiGenerati = new HashSet<string>
        {
            "Contenuto", "Bagliore_Lavanda", "Bagliore_Teal"
        };

        private static Sprite spunta;

        private struct VoceAmbiente
        {
            public Toggle toggle; public string nomeOggetto, titolo, icona;
        }

        private struct VoceStimolo
        {
            public Toggle toggle; public string nomeOggetto, titolo, descrizione;
        }

        [MenuItem("ToBeChill/UI/Applica stile Questionario")]
        public static void Applica()
        {
            if (!PreparaAsset()) return;
            var iconeAmbienti = new Dictionary<string, Sprite>();
            foreach (var nome in new[] { "Icona_Foresta", "Icona_GiardinoZen", "Icona_CieloStellato", "Icona_PratoAlba" })
                iconeAmbienti[nome] = ConfiguraSprite(CartellaSprite + nome + ".png", Vector4.zero);
            spunta = ConfiguraSprite(CartellaSprite + "Icona_Spunta.png", Vector4.zero);
            foreach (var s in iconeAmbienti.Values)
                if (s == null) { EditorUtility.DisplayDialog("ToBeChill", "Mancano le icone degli ambienti in Assets/UI/Sprites.", "OK"); return; }
            if (spunta == null) { EditorUtility.DisplayDialog("ToBeChill", "Manca Icona_Spunta.png in Assets/UI/Sprites.", "OK"); return; }

            var trovato = Object.FindAnyObjectByType<QuestionarioPanelUI>(FindObjectsInactive.Include);
            var pannelli = trovato != null ? new[] { trovato } : new QuestionarioPanelUI[0];
            if (pannelli.Length == 0)
            {
                EditorUtility.DisplayDialog("ToBeChill", "Nessun QuestionarioPanelUI nella scena aperta.", "OK");
                return;
            }

            var ui = pannelli[0];
            Transform pannello = ui.transform;
            var so = new SerializedObject(ui);
            Toggle T(string campo) => so.FindProperty(campo).objectReferenceValue as Toggle;

            var ambienti = new[]
            {
                new VoceAmbiente { toggle = T("tglForesta"), nomeOggetto = "Tgl_Foresta", titolo = "Foresta", icona = "Icona_Foresta" },
                new VoceAmbiente { toggle = T("tglGiardinoZen"), nomeOggetto = "Tgl_GiardinoZen", titolo = "Giardino zen", icona = "Icona_GiardinoZen" },
                new VoceAmbiente { toggle = T("tglCieloStellato"), nomeOggetto = "Tgl_CieloStellato", titolo = "Cielo stellato", icona = "Icona_CieloStellato" },
                new VoceAmbiente { toggle = T("tglPratoAlba"), nomeOggetto = "Tgl_PratoAlba", titolo = "Prato all'alba", icona = "Icona_PratoAlba" },
            };
            var stimoli = new[]
            {
                new VoceStimolo { toggle = T("tglLuciIntense"), nomeOggetto = "Tgl_LuciIntense", titolo = "Luci intense", descrizione = "Bagliori e cambi di luminosità marcati" },
                new VoceStimolo { toggle = T("tglAudioSecondario"), nomeOggetto = "Tgl_AudioSecondario", titolo = "Audio secondario", descrizione = "Suoni di sottofondo oltre alla traccia principale" },
                new VoceStimolo { toggle = T("tglAnimazioniRapide"), nomeOggetto = "Tgl_AnimazioniRapide", titolo = "Animazioni rapide", descrizione = "Movimenti veloci nell'ambiente" },
            };
            var btnSalva = so.FindProperty("btnSalva").objectReferenceValue as Button;
            var titoloT = CercaFiglio(pannello, "Txt_Titolo");
            var txtTitolo = titoloT != null ? titoloT.GetComponent<TMP_Text>() : null;

            foreach (var a in ambienti) if (a.toggle == null) { MancaRiferimento(); return; }
            foreach (var s in stimoli) if (s.toggle == null) { MancaRiferimento(); return; }
            if (btnSalva == null || txtTitolo == null) { MancaRiferimento(); return; }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Stile Questionario");
            int gruppoUndo = Undo.GetCurrentGroup();

            // 1. Oggetti riusati alla radice del pannello, poi via le parti generate in precedenza
            Undo.SetTransformParent(txtTitolo.transform, pannello, "Sposta");
            Undo.SetTransformParent(btnSalva.transform, pannello, "Sposta");
            foreach (var a in ambienti) Undo.SetTransformParent(a.toggle.transform, pannello, "Sposta");
            foreach (var s in stimoli) Undo.SetTransformParent(s.toggle.transform, pannello, "Sposta");

            var daEliminare = new List<GameObject>();
            foreach (Transform figlio in pannello)
                if (NomiGenerati.Contains(figlio.name)) daEliminare.Add(figlio.gameObject);
            foreach (var go in daEliminare) Undo.DestroyObjectImmediate(go);

            // 2. Pannello: niente più layout verticale né velo bianco; dissolvenza all'apertura
            var vlgVecchio = pannello.GetComponent<VerticalLayoutGroup>();
            if (vlgVecchio != null) Undo.DestroyObjectImmediate(vlgVecchio);
            var imgPannello = pannello.GetComponent<Image>();
            if (imgPannello != null)
            {
                Undo.RecordObject(imgPannello, "Pannello");
                imgPannello.color = new Color(0f, 0f, 0f, 0f);
            }
            Ottieni<CanvasGroup>(pannello.gameObject);
            Ottieni<DissolvenzaPannello>(pannello.gameObject);

            // 3. Bagliori, logo e card (come il Pannello Account)
            var bagLav = Crea("Bagliore_Lavanda", pannello);
            Centra(bagLav, new Vector2(-480f, 170f), new Vector2(1200f, 1200f));
            Immagine(bagLav, bagliore, WithAlpha(Lavanda, 0.18f), sliced: false);
            var bagTeal = Crea("Bagliore_Teal", pannello);
            Centra(bagTeal, new Vector2(480f, -190f), new Vector2(1100f, 1100f));
            Immagine(bagTeal, bagliore, WithAlpha(Teal, 0.10f), sliced: false);

            var contenuto = Crea("Contenuto", pannello);
            Centra(contenuto, Vector2.zero, Vector2.zero);
            var vlgContenuto = Verticale(contenuto, 40f, TextAnchor.UpperCenter);
            vlgContenuto.childForceExpandWidth = false;
            var csf = Undo.AddComponent<ContentSizeFitter>(contenuto.gameObject);
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var logoRt = Crea("Logo", contenuto);
            Immagine(logoRt, logo, Color.white, sliced: false).preserveAspect = true;
            Dimensioni(logoRt, 460f, 120f);

            var card = Crea("Card", contenuto);
            Dimensioni(card, LarghezzaCardQuestionario, -1f);
            var vlgCard = Verticale(card, 40f, TextAnchor.UpperLeft);
            vlgCard.padding = new RectOffset(66, 66, 60, 48);
            SuperficieCard(card);

            // Intestazione: passo 2 di 3 (il primo è completato)
            var intestazione = Crea("Intestazione", card);
            Orizzontale(intestazione, 9f, TextAnchor.MiddleLeft);
            Pillola(intestazione, "Passo_1", 9f, WithAlpha(Teal, 0.45f));
            Pillola(intestazione, "Passo_2", 33f, Teal);
            Pillola(intestazione, "Passo_3", 9f, BordoCampo);
            Testo(intestazione, "Txt_Passo", "Passo 2 di 3", medium, 18f, TestoTenue, TextAlignmentOptions.MidlineLeft)
                .margin = new Vector4(8f, 0f, 0f, 0f);

            var testi = Crea("Testi", card);
            Verticale(testi, 14f, TextAnchor.UpperLeft);
            Undo.SetTransformParent(txtTitolo.transform, testi, "Sposta titolo");
            StileTesto(txtTitolo, "Cosa ti fa stare bene?", bold, 45f, TestoTitolo, TextAlignmentOptions.TopLeft);
            txtTitolo.characterSpacing = -1f;
            Testo(testi, "Txt_Sottotitolo",
                "Scegli gli ambienti e gli stimoli che vuoi nelle tue sessioni. Potrai cambiarli quando vuoi.",
                medium, 23f, TestoCorpo, TextAlignmentOptions.TopLeft).lineSpacing = 8f;

            // Due colonne: ambienti (griglia 2x2) e stimoli (interruttori)
            var colonne = Crea("Colonne", card);
            Orizzontale(colonne, 48f, TextAnchor.UpperLeft);

            var colAmbienti = Colonna(colonne, "Col_Ambienti", "Ambienti", "Deseleziona quelli da evitare");
            var griglia = Crea("Griglia", colAmbienti);
            var grid = Undo.AddComponent<GridLayoutGroup>(griglia.gameObject);
            grid.cellSize = new Vector2(242f, 130f);
            grid.spacing = new Vector2(16f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;
            foreach (var a in ambienti)
            {
                Undo.SetTransformParent(a.toggle.transform, griglia, "Sposta ambiente");
                StileAmbiente(a, iconeAmbienti[a.icona]);
            }

            var colStimoli = Colonna(colonne, "Col_Stimoli", "Stimoli", "Disattiva quelli che ti disturbano");
            var elenco = Crea("Elenco", colStimoli);
            Verticale(elenco, 15f, TextAnchor.UpperLeft);
            foreach (var s in stimoli)
            {
                Undo.SetTransformParent(s.toggle.transform, elenco, "Sposta stimolo");
                StileStimolo(s);
            }

            // Piè di pagina: Indietro | avviso | Continua
            var pie = Crea("PiePagina", card);
            Verticale(pie, 24f, TextAnchor.UpperLeft);
            Linea(pie, "Divisore", flessibile: false);
            var riga = Crea("Riga", pie);
            Orizzontale(riga, 24f, TextAnchor.MiddleLeft);
            var btnIndietro = PulsanteTesto(riga, "Btn_Indietro", "Indietro", 20f, TextAlignmentOptions.MidlineLeft);
            var txtAvviso = Testo(riga, "Txt_Avviso", string.Empty, medium, 18f, Avviso, TextAlignmentOptions.MidlineRight);
            Ottieni<LayoutElement>(txtAvviso.gameObject).flexibleWidth = 1f;
            Undo.SetTransformParent(btnSalva.transform, riga, "Sposta pulsante");
            StilePulsantePrimario(btnSalva);
            Dimensioni(btnSalva.transform as RectTransform, 340f, AltezzaCampo);

            // 4. Riferimenti
            so.FindProperty("btnIndietro").objectReferenceValue = btnIndietro;
            so.FindProperty("txtAvviso").objectReferenceValue = txtAvviso;
            so.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(gruppoUndo);
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenuto);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = ui.gameObject;
            Debug.Log("[ToBeChill] Stile del Questionario applicato. Salva la scena (Ctrl+S); Ctrl+Z per annullare.");
        }

        // ---------------------------------------------------------------------

        private static void MancaRiferimento() =>
            EditorUtility.DisplayDialog("ToBeChill",
                "Mancano dei riferimenti in QuestionarioPanelUI (toggle, titolo o pulsante Salva).\nCollegali nell'Inspector e riprova.", "OK");

        private static void SuperficieCard(RectTransform card)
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

        private static RectTransform Colonna(RectTransform padre, string nome, string titolo, string suggerimento)
        {
            var col = Crea(nome, padre);
            Verticale(col, 16f, TextAnchor.UpperLeft);
            var le = Ottieni<LayoutElement>(col.gameObject);
            le.preferredWidth = 500f;
            le.flexibleWidth = 1f;

            var testa = Crea("Intestazione", col);
            Orizzontale(testa, 12f, TextAnchor.LowerLeft);
            Testo(testa, "Txt_Sezione", titolo, bold, 22f, TestoEtichetta, TextAlignmentOptions.BottomLeft);
            var hint = Testo(testa, "Txt_Suggerimento", suggerimento, medium, 17f, TestoTenue, TextAlignmentOptions.BottomRight);
            Ottieni<LayoutElement>(hint.gameObject).flexibleWidth = 1f;
            return col;
        }

        /// <summary>Svuota il Toggle dai figli di default (o generati prima) e prepara la base comune.</summary>
        private static (Image fondo, Image bordoImg) BaseToggle(Toggle toggle, string nomeOggetto)
        {
            var go = toggle.gameObject;
            Undo.RecordObject(go, "Rinomina");
            go.name = nomeOggetto;

            var figli = new List<GameObject>();
            foreach (Transform f in go.transform) figli.Add(f.gameObject);
            foreach (var f in figli) Undo.DestroyObjectImmediate(f);

            var fondo = Ottieni<Image>(go);
            Undo.RecordObject(fondo, "Stile toggle");
            ImpostaImmagine(fondo, arrotondato, SfondoCampo, true, RaggioCampo);
            fondo.raycastTarget = true;

            var bordoRt = Crea("Bordo", go.transform);
            Ignora(bordoRt);
            Allarga(bordoRt, Vector2.zero, Vector2.zero);
            var bordoImg = Immagine(bordoRt, bordo, Color.white, sliced: true, raggio: RaggioCampo);

            Undo.RecordObject(toggle, "Stile toggle");
            toggle.graphic = null;
            toggle.group = null;
            toggle.transition = Selectable.Transition.ColorTint;
            toggle.targetGraphic = bordoImg;
            var grigio = new Color(0.82f, 0.82f, 0.82f, 1f);
            toggle.colors = Tinte(grigio, Color.white, new Color(0.65f, 0.65f, 0.65f, 1f), grigio, new Color(1f, 1f, 1f, 0.4f));
            return (fondo, bordoImg);
        }

        private static void StileAmbiente(VoceAmbiente voce, Sprite icona)
        {
            var (fondo, bordoImg) = BaseToggle(voce.toggle, voce.nomeOggetto);
            var go = voce.toggle.gameObject;
            var le = go.GetComponent<LayoutElement>();
            if (le != null) Undo.DestroyObjectImmediate(le);

            var iconaRt = Crea("Icona", go.transform);
            Angolo(iconaRt, new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(46f, 46f));
            var imgIcona = Immagine(iconaRt, icona, TestoTenue, sliced: false);
            imgIcona.preserveAspect = true;

            var nome = Testo(go.transform as RectTransform, "Txt_Nome", voce.titolo, bold, 22f, TestoTenue, TextAlignmentOptions.BottomLeft);
            var nomeRt = nome.rectTransform;
            nomeRt.anchorMin = new Vector2(0f, 0f);
            nomeRt.anchorMax = new Vector2(1f, 0f);
            nomeRt.pivot = new Vector2(0.5f, 0f);
            nomeRt.offsetMin = new Vector2(24f, 18f);
            nomeRt.offsetMax = new Vector2(-24f, 50f);

            var badge = Crea("Badge", go.transform);
            Angolo(badge, new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(30f, 30f));
            var imgBadge = Immagine(badge, arrotondato, Teal, sliced: true, raggio: 15f);
            var badgeBordoRt = Crea("Bordo", badge);
            Allarga(badgeBordoRt, Vector2.zero, Vector2.zero);
            var imgBadgeBordo = Immagine(badgeBordoRt, bordo, Teal, sliced: true, raggio: 15f);
            var spuntaRt = Crea("Spunta", badge);
            Centra(spuntaRt, Vector2.zero, new Vector2(18f, 18f));
            var imgSpunta = Immagine(spuntaRt, spunta, TestoSuTeal, sliced: false);

            ImpostaAspetto(voce.toggle, null, 0f, 0f,
                (fondo, Color.Lerp(SfondoCampo, Teal, 0.08f), SfondoCampo),
                (bordoImg, Teal, BordoCampo),
                (imgIcona, Teal, TestoTenue),
                (nome, TestoTitolo, TestoTenue),
                (imgBadge, Teal, WithAlpha(Teal, 0f)),
                (imgBadgeBordo, Teal, BordoCampoHover),
                (imgSpunta, TestoSuTeal, WithAlpha(TestoSuTeal, 0f)));
        }

        private static void StileStimolo(VoceStimolo voce)
        {
            var (fondo, bordoImg) = BaseToggle(voce.toggle, voce.nomeOggetto);
            var rt = voce.toggle.transform as RectTransform;
            Dimensioni(rt, -1f, 82f);
            var hlg = Orizzontale(rt, 16f, TextAnchor.MiddleLeft);
            hlg.padding = new RectOffset(24, 20, 0, 0);

            var testi = Crea("Testi", rt);
            Verticale(testi, 2f, TextAnchor.MiddleLeft);
            Ottieni<LayoutElement>(testi.gameObject).flexibleWidth = 1f;
            var nome = Testo(testi, "Txt_Nome", voce.titolo, bold, 21f, TestoTitolo, TextAlignmentOptions.MidlineLeft);
            Testo(testi, "Txt_Descrizione", voce.descrizione, medium, 16f, TestoTenue, TextAlignmentOptions.MidlineLeft);

            var binario = Crea("Interruttore", rt);
            Dimensioni(binario, 64f, 36f);
            var imgBinario = Immagine(binario, arrotondato, Teal, sliced: true, raggio: 18f);
            var pomello = Crea("Pomello", binario);
            pomello.anchorMin = pomello.anchorMax = new Vector2(0f, 0.5f);
            pomello.pivot = new Vector2(0.5f, 0.5f);
            pomello.sizeDelta = new Vector2(28f, 28f);
            pomello.anchoredPosition = new Vector2(46f, 0f);
            var imgPomello = Immagine(pomello, arrotondato, TestoTitolo, sliced: true, raggio: 14f);

            ImpostaAspetto(voce.toggle, pomello, 18f, 46f,
                (fondo, SfondoCampo, SfondoCampo),
                (bordoImg, Color.Lerp(BordoCampo, Teal, 0.35f), BordoCampo),
                (nome, TestoTitolo, TestoTenue),
                (imgBinario, Teal, BordoCampo),
                (imgPomello, TestoTitolo, TestoEtichetta));
        }

        internal static void ImpostaAspetto(Toggle toggle, RectTransform pomello, float xSpento, float xAcceso,
            params (Graphic grafica, Color acceso, Color spento)[] colori)
        {
            var aspetto = Ottieni<ToggleAspettoUI>(toggle.gameObject);
            var so = new SerializedObject(aspetto);
            var lista = so.FindProperty("colori");
            lista.arraySize = colori.Length;
            for (int i = 0; i < colori.Length; i++)
            {
                var el = lista.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("grafica").objectReferenceValue = colori[i].grafica;
                el.FindPropertyRelative("acceso").colorValue = colori[i].acceso;
                el.FindPropertyRelative("spento").colorValue = colori[i].spento;
                // Colore iniziale coerente con lo stato attuale, anche prima del Play
                Undo.RecordObject(colori[i].grafica, "Colore");
                colori[i].grafica.color = toggle.isOn ? colori[i].acceso : colori[i].spento;
            }
            so.FindProperty("pomello").objectReferenceValue = pomello;
            so.FindProperty("pomelloXSpento").floatValue = xSpento;
            so.FindProperty("pomelloXAcceso").floatValue = xAcceso;
            so.ApplyModifiedProperties();

            if (pomello != null)
                pomello.anchoredPosition = new Vector2(toggle.isOn ? xAcceso : xSpento, 0f);
        }

        private static void Angolo(RectTransform rt, Vector2 ancora, Vector2 posizione, Vector2 dimensione)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = ancora;
            rt.anchoredPosition = posizione;
            rt.sizeDelta = dimensione;
        }
    }
}
