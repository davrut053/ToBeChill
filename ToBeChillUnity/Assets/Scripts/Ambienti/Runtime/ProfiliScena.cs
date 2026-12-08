using System;
using System.Collections.Generic;
using System.IO;
using ToBeChill.Ambienti.Core;
using ToBeChill.Contracts;
using UnityEngine;

namespace ToBeChill.Ambienti
{
    // I nomi dei campi coincidono con gli ID dei Parametro, così il JSON resta leggibile.
    [Serializable]
    public struct ValoriParametri
    {
        [Range(0f, 1f)] public float luminosita;
        [Range(0f, 1f)] public float saturazione;
        [Range(0f, 1f)] public float volume_secondario;
        [Range(0f, 1f)] public float velocita_animazioni;

        public ValoriParametri(float luminosita, float saturazione, float volumeSecondario, float velocitaAnimazioni)
        {
            this.luminosita = luminosita;
            this.saturazione = saturazione;
            volume_secondario = volumeSecondario;
            velocita_animazioni = velocitaAnimazioni;
        }

        public Dictionary<Parametro, double> ComeDizionario() => new Dictionary<Parametro, double>
        {
            [Parametro.luminosita] = Mathf.Clamp01(luminosita),
            [Parametro.saturazione] = Mathf.Clamp01(saturazione),
            [Parametro.volume_secondario] = Mathf.Clamp01(volume_secondario),
            [Parametro.velocita_animazioni] = Mathf.Clamp01(velocita_animazioni),
        };
    }

    [Serializable]
    public sealed class DatiProfili
    {
        public ValoriParametri iniziale = new ValoriParametri(1f, 1f, 1f, 1f);
        public ValoriParametri moderato = new ValoriParametri(0.8f, 0.8f, 0.6f, 0.7f);
        public ValoriParametri minimo   = new ValoriParametri(0.6f, 0.6f, 0.3f, 0.4f);
    }

    /// <summary>
    /// Profili di stimolazione di una stanza (slider in [0,1]). Crealo da
    /// Project > tasto destro > Create > ToBeChill > Profili scena.
    /// Per cambiarli senza ricompilare: StreamingAssets/ToBeChill/profili_[scena].json
    /// </summary>
    [CreateAssetMenu(fileName = "Profili_", menuName = "ToBeChill/Profili scena")]
    public sealed class ProfiliScena : ScriptableObject
    {
        public Scena scena;
        public DatiProfili valori = new DatiProfili();

        public string PercorsoJson =>
            Path.Combine(Application.streamingAssetsPath, "ToBeChill", $"profili_{scena}.json");

        public DefinizioneStanza CreaDefinizione(bool leggiJson)
        {
            var dati = valori;
            if (leggiJson && File.Exists(PercorsoJson))
            {
                try
                {
                    // Parte dai valori dell'asset e sovrascrive solo quelli presenti nel JSON.
                    var copia = JsonUtility.FromJson<DatiProfili>(JsonUtility.ToJson(valori));
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(PercorsoJson), copia);
                    dati = copia;
                    Debug.Log($"[Ambienti] Profili di {scena} letti da {PercorsoJson}");
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[Ambienti] JSON profili non valido ({PercorsoJson}), uso l'asset: {e.Message}");
                }
            }

            return new DefinizioneStanza
            {
                Scena = scena,
                Iniziale = dati.iniziale.ComeDizionario(),
                Profili = new Dictionary<Profilo, Dictionary<Parametro, double>>
                {
                    [Profilo.moderato] = dati.moderato.ComeDizionario(),
                    [Profilo.minimo] = dati.minimo.ComeDizionario(),
                }
            };
        }
    }
}
