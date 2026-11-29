using System.Collections.Generic;
using ToBeChill.Contracts;
using ToBeChill.Stimoli;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ToBeChill.Ambienti
{
    /// <summary>
    /// Uno per ogni scena-stanza, su un GameObject radice chiamato "_Stanza".
    /// Traduce i valori [0,1] degli slider nei limiti fisici della stanza.
    /// Collega nell'Inspector luci, Volume, audio, Animator e particelle.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StanzaConfig : MonoBehaviour
    {
        [Header("Profili della stanza")]
        public ProfiliScena profili;

        [Header("Luminosità: moltiplica l'intensità di luci e luce ambientale")]
        public Light[] luci = new Light[0];
        public bool includiLuceAmbientale = true;
        [Tooltip("x = moltiplicatore con slider a 0, y = con slider a 1")]
        public Vector2 moltiplicatoreLuce = new Vector2(0.3f, 1f);

        [Header("Saturazione: Color Adjustments del Volume URP (da -100 a 100)")]
        public Volume volumePost;
        public Vector2 saturazioneUrp = new Vector2(-60f, 0f);

        [Header("Volume dei suoni secondari (non il sottofondo principale)")]
        public AudioSource[] suoniSecondari = new AudioSource[0];
        public Vector2 moltiplicatoreVolume = new Vector2(0f, 1f);

        [Header("Velocità di animazioni, particelle e script Ondeggia/RuotaLenta")]
        public Animator[] animatori = new Animator[0];
        public ParticleSystem[] particelle = new ParticleSystem[0];
        public Vector2 moltiplicatoreVelocita = new Vector2(0.2f, 1f);

        float[] intensitaBase;
        float[] volumiBase;
        float ambienteBase = 1f;
        ColorAdjustments coloreUrp;
        bool inizializzata;

        /// <summary>Chiamato dal ControllerAmbiente dopo che la scena è diventata attiva.</summary>
        public void Inizializza()
        {
            if (inizializzata) return;
            intensitaBase = new float[luci.Length];
            for (int i = 0; i < luci.Length; i++) intensitaBase[i] = luci[i] ? luci[i].intensity : 0f;

            volumiBase = new float[suoniSecondari.Length];
            for (int i = 0; i < suoniSecondari.Length; i++)
                volumiBase[i] = suoniSecondari[i] ? suoniSecondari[i].volume : 0f;

            ambienteBase = RenderSettings.ambientIntensity;

            if (volumePost && volumePost.profile.TryGet(out coloreUrp))
                coloreUrp.saturation.overrideState = true;
            else if (volumePost)
                Debug.LogWarning("[Ambienti] Il Volume non ha l'override Color Adjustments", this);

            inizializzata = true;
        }

        public void Applica(Parametro parametro, double valore01)
        {
            if (!inizializzata) Inizializza();
            float t = Mathf.Clamp01((float)valore01);

            switch (parametro)
            {
                case Parametro.luminosita:
                    float m = Mathf.Lerp(moltiplicatoreLuce.x, moltiplicatoreLuce.y, t);
                    for (int i = 0; i < luci.Length; i++)
                        if (luci[i]) luci[i].intensity = intensitaBase[i] * m;
                    if (includiLuceAmbientale) RenderSettings.ambientIntensity = ambienteBase * m;
                    break;

                case Parametro.saturazione:
                    if (coloreUrp != null)
                        coloreUrp.saturation.value = Mathf.Lerp(saturazioneUrp.x, saturazioneUrp.y, t);
                    break;

                case Parametro.volume_secondario:
                    float v = Mathf.Lerp(moltiplicatoreVolume.x, moltiplicatoreVolume.y, t);
                    for (int i = 0; i < suoniSecondari.Length; i++)
                        if (suoniSecondari[i]) suoniSecondari[i].volume = volumiBase[i] * v;
                    break;

                case Parametro.velocita_animazioni:
                    float s = Mathf.Lerp(moltiplicatoreVelocita.x, moltiplicatoreVelocita.y, t);
                    foreach (var a in animatori) if (a) a.speed = s;
                    foreach (var p in particelle)
                    {
                        if (!p) continue;
                        var main = p.main;
                        main.simulationSpeed = s;
                    }
                    TempoStimoli.Moltiplicatore = s;
                    break;
            }
        }

        /// <summary>Disattiva tutte le SorgenteStimolo della scena il cui ID è escluso.</summary>
        public void ApplicaEsclusioni(ICollection<string> esclusi)
        {
            foreach (var radice in gameObject.scene.GetRootGameObjects())
            foreach (var s in radice.GetComponentsInChildren<SorgenteStimolo>(true))
                s.Escludi(esclusi.Contains(s.idStimolo));
        }

        public static StanzaConfig TrovaIn(Scene scena)
        {
            foreach (var radice in scena.GetRootGameObjects())
            {
                var c = radice.GetComponentInChildren<StanzaConfig>(true);
                if (c) return c;
            }
            return null;
        }
    }
}
