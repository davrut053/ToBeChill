using System;
using System.Collections.Generic;

namespace ToBeChill.Contracts
{
    public enum Scena { foresta, giardino_zen, cielo_stellato, prato_alba }
    public enum Parametro { luminosita, saturazione, volume_secondario, velocita_animazioni }
    public enum Profilo { moderato, minimo }
    public enum Origine { manuale, automatica }
    public enum Esito { completata, interrotta }
    public enum Segnale { disabilitato, attesa, recupero, valido, perso }

    // DTO del JSON 1.2: il parser deve verificare la presenza di tutti i campi
    // prima della conversione. Anche i campi null devono essere presenti.
    public sealed class PacchettoAI {
        public string schema_version;
        public long sequence_id;
        public long? capture_timestamp_unix_ms;
        public long sent_timestamp_unix_ms;
        public bool tracking_valid, metrics_valid;
        public string quality_flag, dominant_expression;
        public double? valence, arousal, altered_state_score, max_model_probability;
    }

    // 3 -> 1: il gestore possiede il processo figlio della sessione.
    public interface IProcessoAI {
        void AvviaAI(string host, int porta);
        void ArrestaAI();
    }

    // 3 -> 2: ogni metodo ammette soltanto i dati della relativa azione.
    public interface IAzioniSessione {
        void Preferenze(Scena[] sceneEscluse, string[] stimoliEsclusi);
        void Accetta(long idProposta);
        void Ignora(long idProposta);
        void DisattivaSuggerimenti();
        void Adattamento(bool abilitato);
        void EntraManualmente(Scena scena);
        void EsciScena();
        void RegolaManualmente(Scena scena, Parametro parametro, double valore);
    }

    // 2 -> 3
    public interface INotificheUI {
        void StatoSegnale(Segnale stato, string causa);
        void Proposta(long idProposta, Scena scena, string motivo);
        void RitiraProposta(long idProposta);
    }

    // 2 -> 4: indicatori = copia del pacchetto valido che motiva il comando.
    public interface IAmbiente {
        void Esclusioni(string[] stimoliEsclusi);
        void EntraScena(Scena scena);
        void EsciScena();
        void ApplicaProfilo(Scena scena, Profilo profilo, double durataSec, PacchettoAI indicatori);
        void RegolaParametro(Scena scena, Parametro parametro, double valore);
        void SospendiAutomatico();
    }

    public interface ISottoscrizioniAmbiente {
        void Registra(IEventiAmbiente ascoltatore);
        void Rimuovi(IEventiAmbiente ascoltatore);
    }

    // 4 -> 2 e 3. Usare copie dei valori, mai riferimenti a oggetti di scena.
    public interface IEventiAmbiente {
        void StatoAmbiente(Scena scena, IReadOnlyDictionary<Parametro,double> parametri);
        void ModificaApplicata(long tempoUnixMs, Scena scena, Parametro parametro,
            double prima, double dopo, Origine origine, string motivo,
            Esito esito, PacchettoAI indicatori);
    }
}
