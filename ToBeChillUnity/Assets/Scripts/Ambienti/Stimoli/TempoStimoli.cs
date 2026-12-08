using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>Moltiplicatore globale impostato dal parametro velocita_animazioni della stanza.</summary>
    public static class TempoStimoli
    {
        public static float Moltiplicatore = 1f;
        public static float Delta => Time.deltaTime * Moltiplicatore;
    }
}
