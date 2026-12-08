using System;
using System.Collections;
using System.Collections.Generic;
using ToBeChill.Ambienti.Core;
using ToBeChill.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToBeChill.Ambienti
{
    /// <summary>
    /// Controller unico condiviso dalle quattro stanze (blocco 4). Implementa IAmbiente:
    /// il blocco 2 lo chiama sul thread principale. Vive nella scena persistente
    /// (per ora ProvaAmbienti, poi la scena principale del gruppo) e carica le stanze
    /// in modo additivo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ControllerAmbiente : MonoBehaviour, IAmbiente, ISottoscrizioniAmbiente
    {
        [Serializable]
        public struct VoceScena
        {
            public Scena scena;
            [Tooltip("Nome del file .unity, che deve essere nella lista scene della build")]
            public string nomeScenaUnity;
        }

        [SerializeField]
        VoceScena[] scene =
        {
            new VoceScena { scena = Scena.foresta,        nomeScenaUnity = "Foresta" },
            new VoceScena { scena = Scena.giardino_zen,   nomeScenaUnity = "GiardinoZen" },
            new VoceScena { scena = Scena.cielo_stellato, nomeScenaUnity = "CieloStellato" },
            new VoceScena { scena = Scena.prato_alba,     nomeScenaUnity = "PratoAlba" },
        };

        [Tooltip("Legge StreamingAssets/ToBeChill/profili_[scena].json se presente")]
        [SerializeField] bool leggiProfiliJson = true;

        [Tooltip("Stanza da aprire all'avvio (solo per le prove del blocco 4)")]
        [SerializeField] bool apriAllAvvio;
        [SerializeField] Scena stanzaIniziale = Scena.foresta;

        readonly HashSet<string> esclusi = new HashSet<string>();
        StanzaConfig stanza;
        Scene scenaCaricata;
        Scena? scenaRichiesta;

        public MotoreAmbiente Motore { get; private set; }
        public bool InCaricamento { get; private set; }
        public Scena? ScenaCorrente => Motore.ScenaCorrente;
        public IReadOnlyCollection<string> StimoliEsclusi => esclusi;

        void Awake()
        {
            Motore = new MotoreAmbiente(new OrologioSistema());
            Motore.ValoreCambiato += (p, v) => { if (stanza) stanza.Applica(p, v); };
            Motore.Avviso += m => Debug.LogWarning("[Ambienti] " + m, this);
        }

        void Start()
        {
            if (apriAllAvvio) EntraScena(stanzaIniziale);
        }

        void Update() => Motore.Aggiorna();

        /// <summary>I blocchi 2 e 3 si registrano qui per ricevere StatoAmbiente e ModificaApplicata.</summary>
        public void Registra(IEventiAmbiente ascoltatore) => Motore.Registra(ascoltatore);
        public void Rimuovi(IEventiAmbiente ascoltatore) => Motore.Rimuovi(ascoltatore);

        // ------------------------------------------------------------- IAmbiente

        public void Esclusioni(string[] stimoliEsclusi)
        {
            esclusi.Clear();
            if (stimoliEsclusi != null)
                foreach (var id in stimoliEsclusi)
                {
                    if (CatalogoStimoli.Esiste(id)) esclusi.Add(id);
                    else Debug.LogWarning($"[Ambienti] Stimolo sconosciuto ignorato: '{id}'", this);
                }
            if (stanza) stanza.ApplicaEsclusioni(esclusi);
        }

        public void EntraScena(Scena scena)
        {
            scenaRichiesta = scena;
            if (InCaricamento) return;

            if (Motore.ScenaCorrente == scena)
                Motore.EmettiStato();
            else
                StartCoroutine(Carica());
        }

        public void EsciScena()
        {
            scenaRichiesta = null;
            if (!InCaricamento && scenaCaricata.IsValid() && scenaCaricata.isLoaded)
                StartCoroutine(Carica());
        }

        public void ApplicaProfilo(Scena scena, Profilo profilo, double durataSec, PacchettoAI indicatori)
        {
            if (InCaricamento) { Debug.LogWarning("[Ambienti] ApplicaProfilo ignorato: stanza in caricamento", this); return; }
            Motore.ApplicaProfilo(scena, profilo, durataSec, indicatori);
        }

        public void RegolaParametro(Scena scena, Parametro parametro, double valore)
        {
            if (InCaricamento) { Debug.LogWarning("[Ambienti] RegolaParametro ignorato: stanza in caricamento", this); return; }
            Motore.RegolaParametro(scena, parametro, valore);
        }

        public void SospendiAutomatico() => Motore.SospendiAutomatico();

        // -------------------------------------------------------------- caricamento

        IEnumerator Carica()
        {
            InCaricamento = true;
            DefinizioneStanza definizione = null;
            try
            {
                while (true)
                {
                    Motore.ScaricaStanza();
                    stanza = null;
                    if (scenaCaricata.IsValid() && scenaCaricata.isLoaded)
                    {
                        if (SceneManager.GetActiveScene() == scenaCaricata && gameObject.scene.isLoaded)
                            SceneManager.SetActiveScene(gameObject.scene);
                        yield return SceneManager.UnloadSceneAsync(scenaCaricata);
                    }
                    scenaCaricata = default;

                    if (!scenaRichiesta.HasValue) break;

                    Scena obiettivo = scenaRichiesta.Value;
                    string nome = NomeUnity(obiettivo);
                    if (string.IsNullOrEmpty(nome))
                    {
                        Debug.LogError($"[Ambienti] Nessuna scena Unity associata a {obiettivo}", this);
                        break;
                    }

                    var op = SceneManager.LoadSceneAsync(nome, LoadSceneMode.Additive);
                    if (op == null)
                    {
                        Debug.LogError($"[Ambienti] Impossibile caricare '{nome}': è nella lista scene della build?", this);
                        break;
                    }
                    yield return op;
                    scenaCaricata = SceneManager.GetSceneByName(nome);

                    // Una richiesta nuova (anche di uscita) sostituisce quella appena caricata.
                    if (scenaRichiesta != obiettivo) continue;

                    stanza = StanzaConfig.TrovaIn(scenaCaricata);
                    if (!stanza || !stanza.profili)
                    {
                        Debug.LogError($"[Ambienti] '{nome}' non contiene uno StanzaConfig con ProfiliScena assegnato", this);
                        scenaRichiesta = null;
                        continue;
                    }

                    SceneManager.SetActiveScene(scenaCaricata);
                    stanza.Inizializza();
                    stanza.ApplicaEsclusioni(esclusi);
                    definizione = stanza.profili.CreaDefinizione(leggiProfiliJson);
                    definizione.Scena = obiettivo;
                    break;
                }
            }
            finally
            {
                InCaricamento = false;
            }

            // StatoAmbiente può provocare subito un comando di adattamento dal blocco 2.
            if (definizione != null) Motore.CaricaStanza(definizione);
        }

        string NomeUnity(Scena s)
        {
            foreach (var v in scene) if (v.scena == s) return v.nomeScenaUnity;
            return null;
        }
    }
}
