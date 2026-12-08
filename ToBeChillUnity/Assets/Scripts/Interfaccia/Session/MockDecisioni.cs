using UnityEngine;
using ToBeChill.Contracts;

namespace ToBeChill.Interfaccia.Session
{
    public class MockDecisioni : IAzioniSessione
    {
        public void Preferenze(Scena[] sceneEscluse, string[] stimoliEsclusi)
        {
            Debug.Log($"[MockDecisioni] Preferenze ricevute -> Scene escluse: [{string.Join(", ", sceneEscluse)}], Stimoli esclusi: [{string.Join(", ", stimoliEsclusi)}]");
        }

        public void Accetta(long idProposta) =>
            Debug.Log($"[MockDecisioni] Accetta proposta {idProposta}");

        public void Ignora(long idProposta) =>
            Debug.Log($"[MockDecisioni] Ignora proposta {idProposta}");

        public void DisattivaSuggerimenti() =>
            Debug.Log("[MockDecisioni] Suggerimenti disattivati per tutta la sessione");

        public void Adattamento(bool abilitato) =>
            Debug.Log($"[MockDecisioni] Adattamento automatico: {abilitato}");

        public void EntraManualmente(Scena scena) =>
            Debug.Log($"[MockDecisioni] Ingresso manuale in scena: {scena}");

        public void EsciScena() =>
            Debug.Log("[MockDecisioni] EsciScena");

        public void RegolaManualmente(Scena scena, Parametro parametro, double valore) =>
            Debug.Log($"[MockDecisioni] Regolazione manuale -> {scena} | {parametro} = {valore:F2}");
    }
}