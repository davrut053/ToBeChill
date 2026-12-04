using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    public sealed class PacketValidator
    {
        private const long MaxAgeMs = 500;
        private const double TolleranzaS = 0.0002;

        private long ultimaSequenza = 0;

        // Campi obbligatori del protocollo JSON 1.1
        private static readonly string[] CampiObbligatori =
        {
            "schema_version",
            "sequence_id",
            "capture_timestamp_unix_ms",
            "sent_timestamp_unix_ms",
            "tracking_valid",
            "metrics_valid",
            "quality_flag",
            "dominant_expression",
            "valence",
            "arousal",
            "altered_state_score",
            "max_model_probability"
        };

        // Classi emotive riconosciute dal modello AI
        private static readonly string[] ClassiAmmesse =
        {
            "neutral", "happiness", "surprise", "sadness",
            "anger", "disgust", "fear", "contempt"
        };

        public bool TryValidate(
            byte[] data,
            long timestampRicezione,
            out PacchettoAI pacchetto,
            out string causa)
        {
            pacchetto = null;
            causa = null;

            if (data == null || data.Length == 0)
                return Rifiuta("pacchetto_vuoto", out causa);

            try
            {
                // Conversione dei byte in testo UTF-8
                string json = new UTF8Encoding(false, true)
                    .GetString(data);

                // Newtonsoft accetta alcune estensioni non JSON:
                // controlliamo prima la grammatica standard.
                if (!JsonSintassi.Valida(json))
                    return Rifiuta("json_non_valido", out causa);

                // Lettura del JSON
                JObject obj;

                using (var reader = new JsonTextReader(
                    new StringReader(json)))
                {
                    reader.DateParseHandling =
                        DateParseHandling.None;

                    obj = JObject.Load(reader,
                        new JsonLoadSettings
                        {
                            DuplicatePropertyNameHandling =
                                DuplicatePropertyNameHandling.Error
                        });

                    if (reader.Read())
                        return Rifiuta("json_extra", out causa);
                }

                // 1. Controllo dei campi obbligatori
                foreach (string campo in CampiObbligatori)
                {
                    if (obj.Property(campo) == null)
                        return Rifiuta(
                            "campo_mancante_" + campo,
                            out causa);
                }

                // 2. Controllo dei tipi di dato
                if (!Tipo(obj["schema_version"], JTokenType.String) ||
                    !Tipo(obj["sequence_id"], JTokenType.Integer) ||
                    !Tipo(obj["sent_timestamp_unix_ms"], JTokenType.Integer) ||
                    !Tipo(obj["tracking_valid"], JTokenType.Boolean) ||
                    !Tipo(obj["metrics_valid"], JTokenType.Boolean) ||
                    !Tipo(obj["quality_flag"], JTokenType.String))
                {
                    return Rifiuta("tipo_errato", out causa);
                }

                if (!TipoNullable(
                        obj["capture_timestamp_unix_ms"],
                        JTokenType.Integer) ||
                    !TipoNullable(
                        obj["dominant_expression"],
                        JTokenType.String))
                {
                    return Rifiuta("tipo_errato", out causa);
                }

                if (!NumeroNullable(obj["valence"]) ||
                    !NumeroNullable(obj["arousal"]) ||
                    !NumeroNullable(obj["altered_state_score"]) ||
                    !NumeroNullable(obj["max_model_probability"]))
                {
                    return Rifiuta(
                        "tipo_numerico_errato", out causa);
                }

                // 3. Conversione nella classe condivisa PacchettoAI
                PacchettoAI p = obj.ToObject<PacchettoAI>();

                // 4. Controllo della versione del protocollo
                if (p.schema_version != "1.1")
                    return Rifiuta("versione_errata", out causa);

                // 5. Controllo della sequenza
                if (p.sequence_id <= ultimaSequenza)
                    return Rifiuta(
                        "sequenza_non_valida", out causa);

                // 6. Controllo dei timestamp
                if (p.sent_timestamp_unix_ms <= 0 ||
                    p.sent_timestamp_unix_ms > timestampRicezione)
                {
                    return Rifiuta(
                        "timestamp_non_valido", out causa);
                }

                if (p.capture_timestamp_unix_ms.HasValue)
                {
                    long capture =
                        p.capture_timestamp_unix_ms.Value;

                    if (capture <= 0 ||
                        capture > p.sent_timestamp_unix_ms)
                    {
                        return Rifiuta(
                            "timestamp_non_valido", out causa);
                    }
                }

                // Se manca il frame, si usa il tempo di invio
                long timestampRiferimento =
                    p.capture_timestamp_unix_ms ??
                    p.sent_timestamp_unix_ms;

                long latenza =
                    timestampRicezione - timestampRiferimento;

                // Scarto dei pacchetti troppo vecchi
                if (latenza > MaxAgeMs)
                    return Rifiuta("stale", out causa);

                // 7. Coerenza dello stato del frame
                bool frameAssente =
                    p.quality_flag == "frame_unavailable";

                if (frameAssente ==
                    p.capture_timestamp_unix_ms.HasValue)
                {
                    return Rifiuta(
                        "timestamp_incoerente", out causa);
                }

                // 8. Coerenza degli indicatori AI
                if (!ControllaIndicatori(p))
                    return Rifiuta(
                        "indicatori_incoerenti", out causa);

                // Il pacchetto rispetta il protocollo
                ultimaSequenza = p.sequence_id;
                pacchetto = p;
                causa = p.quality_flag;

                return true;
            }
            catch (Exception ex) when (
                ex is JsonException ||
                ex is DecoderFallbackException ||
                ex is FormatException ||
                ex is OverflowException ||
                ex is InvalidCastException ||
                ex is ArgumentException)
            {
                return Rifiuta("json_non_valido", out causa);
            }
        }

        // Controllo della coerenza tra flag e indicatori
        private bool ControllaIndicatori(PacchettoAI p)
        {
            bool tuttiNull =
                p.valence == null &&
                p.arousal == null &&
                p.altered_state_score == null &&
                p.max_model_probability == null &&
                p.dominant_expression == null;

            switch (p.quality_flag)
            {
                case "ok":

                    if (!p.tracking_valid || !p.metrics_valid)
                        return false;

                    // Controllo degli intervalli numerici
                    if (!InRange(p.valence, -1, 1) ||
                        !InRange(p.arousal, -1, 1) ||
                        !InRange(p.altered_state_score, 0, 1) ||
                        !InRange(p.max_model_probability, 0, 1))
                    {
                        return false;
                    }

                    // Controllo della classe emotiva
                    if (Array.IndexOf(
                        ClassiAmmesse,
                        p.dominant_expression) < 0)
                    {
                        return false;
                    }

                    // Verifica della formula condivisa di S
                    double sAtteso =
                        2.0 *
                        Math.Max(0, -p.valence.Value) *
                        Math.Max(0, p.arousal.Value);

                    return Math.Abs(
                        p.altered_state_score.Value -
                        sAtteso) <= TolleranzaS;

                case "low_quality":
                case "invalid_metrics":

                    return p.tracking_valid &&
                           !p.metrics_valid &&
                           tuttiNull;

                case "face_missing":
                case "multiple_faces":
                case "stale":
                case "frame_unavailable":

                    return !p.tracking_valid &&
                           !p.metrics_valid &&
                           tuttiNull;

                default:
                    return false;
            }
        }

        // Controllo del tipo JSON
        private static bool Tipo(
            JToken token, JTokenType tipo)
        {
            return token != null && token.Type == tipo;
        }

        // Controllo dei tipi che ammettono null
        private static bool TipoNullable(
            JToken token, JTokenType tipo)
        {
            return token != null &&
                   (token.Type == tipo ||
                    token.Type == JTokenType.Null);
        }

        // Controllo dei valori numerici
        private static bool NumeroNullable(JToken token)
        {
            return token != null &&
                   (token.Type == JTokenType.Float ||
                    token.Type == JTokenType.Integer ||
                    token.Type == JTokenType.Null);
        }

        // Controllo degli intervalli numerici
        private static bool InRange(
            double? valore, double min, double max)
        {
            return valore.HasValue &&
                   !double.IsNaN(valore.Value) &&
                   !double.IsInfinity(valore.Value) &&
                   valore.Value >= min &&
                   valore.Value <= max;
        }

        // Gestione dei pacchetti scartati
        private static bool Rifiuta(
            string motivo, out string causa)
        {
            causa = motivo;
            return false;
        }

        // Azzeramento all'inizio di una nuova sessione
        public void Reset()
        {
            ultimaSequenza = 0;
        }
    }
}
