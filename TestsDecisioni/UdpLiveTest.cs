
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;

namespace ToBeChill.Tests
{
    // Interfaccia simulata per il test UDP
    public class LiveUI : INotificheUI
    {
        public readonly List<long> Proposte =
            new List<long>();

        public readonly List<long> Ritiri =
            new List<long>();

        public bool VoltoAssente;
        public bool SegnaleRipristinato;
        public bool TimeoutFinale;

        public void StatoSegnale(
            Segnale stato,
            string causa)
        {
            Console.WriteLine(
                $"[SEGNALE] {stato} - {causa}");

            if (stato == Segnale.perso &&
                causa == "face_missing")
            {
                VoltoAssente = true;
            }

            if (stato == Segnale.valido &&
                VoltoAssente)
            {
                SegnaleRipristinato = true;
            }

            if (stato == Segnale.perso &&
                causa == "timeout" &&
                SegnaleRipristinato)
            {
                TimeoutFinale = true;
            }
        }

        public void Proposta(
            long idProposta,
            Scena scena,
            string motivo)
        {
            Proposte.Add(idProposta);

            Console.WriteLine(
                $"[PROPOSTA] ID={idProposta}, " +
                $"scena={scena}, motivo={motivo}");
        }

        public void RitiraProposta(long idProposta)
        {
            Ritiri.Add(idProposta);

            Console.WriteLine(
                $"[PROPOSTA RITIRATA] ID={idProposta}");
        }
    }

    public static class UdpLiveTest
    {
        public static int Run()
        {
            Console.WriteLine(
                "=== TEST COMUNICAZIONE UDP ===");

            LiveUI ui = new LiveUI();

            MockAmbiente ambiente = new MockAmbiente();

            using (DecisionRuntime runtime =
                new DecisionRuntime(ui, ambiente))
            {
                // Avvia il ricevitore sulla porta 5055
                runtime.IniziaSessione(true, 5055);

                runtime.Controller.Preferenze(
                    new Scena[0],
                    new string[0]);

                Console.WriteLine(
                    "Ricevitore UDP avviato.");

                Console.WriteLine(
                    "Indirizzo: 127.0.0.1:5055");

                Console.WriteLine(
                    "Avviare python contracts/v12/simula.py invia nel secondo terminale.");

                Stopwatch clock = Stopwatch.StartNew();

                // Aggiornamento continuo della logica
                while (clock.ElapsedMilliseconds < 180000)
                {
                    runtime.Aggiorna();

                    if (runtime.UltimoErrore != null)
                    {
                        Console.WriteLine(
                            "[ERRORE UDP] " +
                            runtime.UltimoErrore);

                        return 1;
                    }

                    if (ui.TimeoutFinale)
                        break;

                    Thread.Sleep(10);
                }

                Console.WriteLine();
                Console.WriteLine("=== RISULTATI ===");

                int errori = 0;

                if (!Verifica(
                    ui.Proposte.Count == 2 &&
                    ui.Proposte[0] == 1 &&
                    ui.Proposte[1] == 2,
                    "Due proposte in due episodi distinti"))
                    errori++;

                if (!Verifica(
                    ui.VoltoAssente,
                    "Rilevamento della perdita del volto"))
                    errori++;

                if (!Verifica(
                    ui.SegnaleRipristinato,
                    "Ripristino del segnale"))
                    errori++;

                if (!Verifica(
                    ui.TimeoutFinale,
                    "Rilevamento del timeout finale"))
                    errori++;

                if (!Verifica(
                    ui.Ritiri.Contains(1) &&
                    ui.Ritiri.Contains(2),
                    "Ritiro delle proposte"))
                    errori++;

                if (!Verifica(
                    ambiente.NumeroSospensioni >= 2,
                    "Sospensione degli automatismi"))
                    errori++;

                if (!Verifica(
                    ambiente.NumeroIngressi == 0,
                    "Nessun ingresso senza accettazione"))
                    errori++;

                runtime.FineSessione();

                Console.WriteLine();

                if (errori == 0)
                {
                    Console.WriteLine(
                        "TEST UDP SUPERATO");
                }
                else
                {
                    Console.WriteLine(
                        $"TEST UDP FALLITO: {errori} errori");
                }

                return errori == 0 ? 0 : 1;
            }
        }

        private static bool Verifica(
            bool condizione,
            string descrizione)
        {
            Console.ForegroundColor =
                condizione
                ? ConsoleColor.Green
                : ConsoleColor.Red;

            Console.WriteLine(
                (condizione ? "[PASS] " : "[FAIL] ") +
                descrizione);

            Console.ResetColor();

            return condizione;
        }
    }
}
