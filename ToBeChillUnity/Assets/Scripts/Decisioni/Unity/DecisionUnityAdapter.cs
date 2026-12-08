using System;
using System.Collections.Generic;
using UnityEngine;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    public sealed class DecisionUnityAdapter :
        MonoBehaviour,
        IAzioniSessione,
        IEventiAmbiente
    {
        // Riferimenti ai Blocchi 3 e 4
        // Configurabili nell'Inspector di Unity

        [SerializeField]
        private MonoBehaviour notificheUI;

        [SerializeField]
        private MonoBehaviour gestoreAmbiente;

        private DecisionRuntime runtime;

        // ==========================================
        // 1. CONFIGURAZIONE
        // ==========================================

        public void Configura(
            INotificheUI ui,
            IAmbiente ambiente)
        {
            if (runtime != null)
            {
                throw new InvalidOperationException(
                    "Runtime gia' configurato");
            }

            runtime = new DecisionRuntime(ui, ambiente);
        }

        private DecisionRuntime OttieniRuntime()
        {
            if (runtime != null)
                return runtime;

            INotificheUI ui =
                notificheUI as INotificheUI;

            IAmbiente ambiente =
                gestoreAmbiente as IAmbiente;

            if (ui == null || ambiente == null)
            {
                throw new InvalidOperationException(
                    "Configurare i Blocchi 3 e 4");
            }

            Configura(ui, ambiente);

            return runtime;
        }

        private DecisionController Controller
        {
            get
            {
                return OttieniRuntime().Controller;
            }
        }

        // ==========================================
        // 2. GESTIONE DELLA SESSIONE
        // ==========================================

        public void IniziaSessione(
            bool consenso,
            int porta = 5055)
        {
            OttieniRuntime().IniziaSessione(
                consenso,
                porta);
        }

        public void FineSessione()
        {
            runtime?.FineSessione();
        }

        // Unity richiama Update a ogni frame.
        // Le decisioni vengono elaborate
        // sul thread principale.

        private void Update()
        {
            runtime?.Aggiorna();
        }

        private void OnDisable()
        {
            FineSessione();
        }

        private void OnDestroy()
        {
            runtime?.Dispose();
            runtime = null;
        }

        // ==========================================
        // 3. COMANDI DAL BLOCCO 3
        // ==========================================

        public void Preferenze(
            Scena[] sceneEscluse,
            string[] stimoliEsclusi)
        {
            Controller.Preferenze(
                sceneEscluse,
                stimoliEsclusi);
        }

        public void Accetta(long idProposta)
        {
            Controller.Accetta(idProposta);
        }

        public void Ignora(long idProposta)
        {
            Controller.Ignora(idProposta);
        }

        public void DisattivaSuggerimenti()
        {
            Controller.DisattivaSuggerimenti();
        }

        public void Adattamento(bool abilitato)
        {
            Controller.Adattamento(abilitato);
        }

        public Scena? ScenaDaRipristinare => runtime?.Controller.ScenaDaRipristinare;

        public void EsciScena()
        {
            Controller.EsciScena();
        }

        public void EntraManualmente(Scena scena)
        {
            Controller.EntraManualmente(scena);
        }

        public void RegolaManualmente(
            Scena scena,
            Parametro parametro,
            double valore)
        {
            Controller.RegolaManualmente(
                scena,
                parametro,
                valore);
        }

        // ==========================================
        // 4. COMUNICAZIONI DAL BLOCCO 4
        // ==========================================

        public void StatoAmbiente(
            Scena scena,
            IReadOnlyDictionary<Parametro, double> parametri)
        {
            Controller.StatoAmbiente(
                scena,
                parametri);
        }

        public void ModificaApplicata(
            long tempoUnixMs,
            Scena scena,
            Parametro parametro,
            double prima,
            double dopo,
            Origine origine,
            string motivo,
            Esito esito,
            PacchettoAI indicatori)
        {
            Controller.ModificaApplicata(
                tempoUnixMs,
                scena,
                parametro,
                prima,
                dopo,
                origine,
                motivo,
                esito,
                indicatori);
        }
    }
}
