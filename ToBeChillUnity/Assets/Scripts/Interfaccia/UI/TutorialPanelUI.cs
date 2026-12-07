using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>
    /// Tutorial video (requisito del piano). Il file si cerca in StreamingAssets, così entra nella build
    /// Windows così com'è: StreamingAssets/Tutorial/tutorial.mp4. Se manca o non si riesce a riprodurre,
    /// al posto del video compare una guida scritta. Il video si ferma alla chiusura del pannello.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class TutorialPanelUI : MonoBehaviour
    {
        [SerializeField] private string percorsoVideo = "Tutorial/tutorial.mp4";

        [Header("Schermo")]
        [SerializeField] private RawImage schermo;
        [SerializeField] private GameObject guidaScritta;
        [SerializeField] private TMP_Text txtGuidaTitolo;

        [Header("Comandi")]
        [SerializeField] private GameObject comandiVideo;
        [SerializeField] private Button btnPlayPausa;
        [SerializeField] private TMP_Text txtPlayPausa;
        [SerializeField] private Button btnRicomincia;
        [SerializeField] private RectTransform riempimentoBarra;
        [SerializeField] private TMP_Text txtTempo;
        [SerializeField] private Button btnChiudi;

        public event Action OnChiudi;

        public string PercorsoCompleto => Path.Combine(Application.streamingAssetsPath, percorsoVideo);

        private VideoPlayer player;
        private RenderTexture texture;

        private void Awake()
        {
            player = GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.source = VideoSource.Url;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.audioOutputMode = VideoAudioOutputMode.Direct;
            player.prepareCompleted += AlVideoPronto;
            player.errorReceived += AlErroreVideo;
            player.loopPointReached += AllaFine;

            btnPlayPausa.onClick.AddListener(PlayPausa);
            btnRicomincia.onClick.AddListener(Ricomincia);
            btnChiudi.onClick.AddListener(() => OnChiudi?.Invoke());
        }

        private void OnDestroy()
        {
            if (player != null)
            {
                player.prepareCompleted -= AlVideoPronto;
                player.errorReceived -= AlErroreVideo;
                player.loopPointReached -= AllaFine;
            }
            btnPlayPausa.onClick.RemoveAllListeners();
            btnRicomincia.onClick.RemoveAllListeners();
            btnChiudi.onClick.RemoveAllListeners();
            if (texture != null) texture.Release();
        }

        private void OnDisable()
        {
            // Chiudendo il pannello il video si ferma e libera le risorse
            if (player != null) player.Stop();
        }

        /// <summary>Apre il tutorial: video se il file c'è, altrimenti la guida scritta.</summary>
        public void Apri()
        {
            AggiornaBarra(0, 0);
            if (!File.Exists(PercorsoCompleto))
            {
                MostraGuida("Il video del tutorial non è ancora disponibile");
                Debug.Log($"[Tutorial] Video non trovato in {PercorsoCompleto}: mostro la guida scritta.");
                return;
            }

            if (texture == null)
            {
                texture = new RenderTexture(1280, 720, 0) { name = "Tutorial_Video" };
                texture.Create();
            }
            player.targetTexture = texture;
            schermo.texture = texture;

            schermo.gameObject.SetActive(true);
            guidaScritta.SetActive(false);
            comandiVideo.SetActive(true);
            txtPlayPausa.text = "Pausa";

            player.url = PercorsoCompleto;
            player.Prepare(); // la riproduzione parte in AlVideoPronto
        }

        // ---------------------------------------------------------------------

        private void Update()
        {
            if (player == null || !player.isPrepared) return;
            AggiornaBarra(player.time, player.length);
        }

        private void AlVideoPronto(VideoPlayer p) => p.Play();

        private void AlErroreVideo(VideoPlayer p, string messaggio)
        {
            Debug.LogWarning($"[Tutorial] Errore nella riproduzione del video: {messaggio}");
            MostraGuida("Non è stato possibile riprodurre il video");
        }

        private void AllaFine(VideoPlayer p) => txtPlayPausa.text = "Riproduci";

        private void PlayPausa()
        {
            if (!player.isPrepared) return;
            if (player.isPlaying)
            {
                player.Pause();
                txtPlayPausa.text = "Riproduci";
            }
            else
            {
                // Finito il video, "Riproduci" riparte dall'inizio
                if (player.length > 0 && player.time >= player.length - 0.1) player.time = 0;
                player.Play();
                txtPlayPausa.text = "Pausa";
            }
        }

        private void Ricomincia()
        {
            if (!player.isPrepared) return;
            player.time = 0;
            player.Play();
            txtPlayPausa.text = "Pausa";
        }

        private void MostraGuida(string titolo)
        {
            schermo.gameObject.SetActive(false);
            guidaScritta.SetActive(true);
            comandiVideo.SetActive(false);
            if (txtGuidaTitolo != null) txtGuidaTitolo.text = titolo;
        }

        private void AggiornaBarra(double tempo, double durata)
        {
            float k = durata > 0 ? Mathf.Clamp01((float)(tempo / durata)) : 0f;
            if (riempimentoBarra != null) riempimentoBarra.anchorMax = new Vector2(k, 1f);
            if (txtTempo != null) txtTempo.text = $"{Minuti(tempo)} / {Minuti(durata)}";
        }

        private static string Minuti(double secondi)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt((float)secondi));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
