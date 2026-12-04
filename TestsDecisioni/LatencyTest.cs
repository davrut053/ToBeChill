using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ToBeChill.Decisioni;

namespace ToBeChill.Tests
{
    public static class LatencyTest
    {
        private const int PacchettiAttesi = 53;
        private const long LimiteMs = 500;
        private const double SogliaPercentuale = 95.0;

        public static int Run()
        {
            Console.WriteLine(
                "=== TEST LATENZA UDP ===");

            // Memorizzazione dei datagrammi ricevuti
            var campioni =
                new List<(byte[] dati, long ricezione)>();

            object sync = new object();

            using (UdpReceiver receiver = new UdpReceiver())
            {
                // Registra tutti i datagrammi,
                // anche quelli successivamente scartati
                receiver.DatagrammaRicevuto +=
                    (dati, ricezione) =>
                    {
                        lock (sync)
                        {
                            campioni.Add((dati, ricezione));
                        }
                    };

                receiver.Start(5055);

                Console.WriteLine(
                    "Ricevitore UDP avviato.");

                Console.WriteLine(
                    "Avviare il simulatore Python.");

                Stopwatch clock = Stopwatch.StartNew();

                // Attesa dei 53 pacchetti del simulatore
                while (clock.ElapsedMilliseconds < 60000)
                {
                    lock (sync)
                    {
                        if (campioni.Count >= PacchettiAttesi)
                            break;
                    }

                    if (receiver.LastError != null)
                    {
                        Console.WriteLine(
                            receiver.LastError);

                        return 1;
                    }

                    Thread.Sleep(10);
                }

                receiver.Stop();
            }

            // Elaborazione dei risultati
            List<long> latenze = new List<long>();

            HashSet<long> sequenze = new HashSet<long>();

            int entroLimite = 0;
            int nonMisurabili = 0;
            int duplicati = 0;

            foreach (var campione in campioni)
            {
                try
                {
                    JObject p = JObject.Parse(
                        Encoding.UTF8.GetString(
                            campione.dati));

                    JToken id = p["sequence_id"];

                    JToken acquisizione =
                        p["capture_timestamp_unix_ms"];

                    if (id == null ||
                        id.Type != JTokenType.Integer ||
                        acquisizione == null ||
                        acquisizione.Type != JTokenType.Integer)
                    {
                        nonMisurabili++;
                        continue;
                    }

                    long sequenza = id.Value<long>();

                    if (sequenza < 1 ||
                        sequenza > PacchettiAttesi)
                    {
                        nonMisurabili++;
                        continue;
                    }

                    if (!sequenze.Add(sequenza))
                    {
                        duplicati++;
                        continue;
                    }

                    long timestamp =
                        acquisizione.Value<long>();

                    long latenza =
                        campione.ricezione - timestamp;

                    // Timestamp non utilizzabile
                    if (timestamp <= 0 || latenza < 0)
                    {
                        nonMisurabili++;
                        continue;
                    }

                    latenze.Add(latenza);

                    if (latenza <= LimiteMs)
                        entroLimite++;

                    Console.WriteLine(
                        $"Pacchetto {sequenza}: " +
                        $"{latenza} ms");
                }
                catch (Exception ex) when (
                    ex is JsonException ||
                    ex is OverflowException ||
                    ex is FormatException)
                {
                    nonMisurabili++;
                }
            }

            if (latenze.Count == 0)
            {
                Console.WriteLine(
                    "Nessuna latenza misurabile.");

                return 1;
            }

            // Statistiche delle latenze
            double minima = latenze.Min();
            double media = latenze.Average();
            double massima = latenze.Max();

            latenze.Sort();

            int indiceP95 =
                (int)Math.Ceiling(0.95 * latenze.Count) - 1;

            long percentile95 = latenze[indiceP95];

            double percentuale =
                100.0 * entroLimite / latenze.Count;

            // Verifica della completezza del test
            int mancanti =
                PacchettiAttesi - sequenze.Count;

            bool completo =
                mancanti == 0 &&
                duplicati == 0 &&
                nonMisurabili == 0;

            bool superato =
                completo &&
                percentuale >= SogliaPercentuale;

            // Stampa dei risultati
            Console.WriteLine();
            Console.WriteLine("=== RISULTATI LATENZA ===");

            Console.WriteLine(
                $"Pacchetti attesi: {PacchettiAttesi}");

            Console.WriteLine(
                $"Datagrammi ricevuti: {campioni.Count}");

            Console.WriteLine(
                $"Pacchetti misurabili: {latenze.Count}");

            Console.WriteLine(
                $"Pacchetti mancanti: {mancanti}");

            Console.WriteLine(
                $"Pacchetti duplicati: {duplicati}");

            Console.WriteLine(
                $"Pacchetti non misurabili: {nonMisurabili}");

            Console.WriteLine(
                $"Latenza minima: {minima:F2} ms");

            Console.WriteLine(
                $"Latenza media: {media:F2} ms");

            Console.WriteLine(
                $"Latenza massima: {massima:F2} ms");

            Console.WriteLine(
                $"95esimo percentile: {percentile95} ms");

            Console.WriteLine(
                $"Pacchetti entro 500 ms: {entroLimite}");

            Console.WriteLine(
                $"Percentuale entro limite: " +
                $"{percentuale:F2}%");

            Console.WriteLine();

            Console.ForegroundColor =
                superato
                ? ConsoleColor.Green
                : ConsoleColor.Red;

            Console.WriteLine(
                superato
                ? "TEST LATENZA SUPERATO"
                : "TEST LATENZA NON SUPERATO");

            Console.ResetColor();

            return superato ? 0 : 1;
        }
    }
}
