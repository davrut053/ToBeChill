using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ToBeChill.Contracts;
using ToBeChill.Decisioni;

namespace ToBeChill.Tests
{
    // Simulazione del Blocco 3 - Interfaccia
    public class MockUI : INotificheUI
    {
        public int NumeroProposte;
        public long UltimoId;
        public Scena? UltimaProposta;
        public string UltimoMotivo;
        public Segnale UltimoStato;

        public void StatoSegnale(
            Segnale stato, string causa)
        {
            UltimoStato = stato;

            Console.WriteLine(
                $"[UI] Segnale: {stato} - {causa}");
        }

        public void Proposta(
            long idProposta,
            Scena scena,
            string motivo)
        {
            NumeroProposte++;
            UltimoId = idProposta;
            UltimaProposta = scena;
            UltimoMotivo = motivo;

            Console.WriteLine(
                $"[UI] Proposta {idProposta}: {scena}");
        }

        public void RitiraProposta(long idProposta)
        {
            Console.WriteLine(
                $"[UI] Ritirata proposta {idProposta}");
        }
    }

    // Simulazione del Blocco 4 - Ambienti
    public class MockAmbiente : IAmbiente
    {
        public Scena? ScenaRichiesta;

        public int NumeroIngressi;
        public int NumeroSospensioni;

        public void Esclusioni(string[] stimoliEsclusi)
        {
            Console.WriteLine(
                "[AMBIENTE] Preferenze ricevute");
        }

        public void EntraScena(Scena scena)
        {
            ScenaRichiesta = scena;
            NumeroIngressi++;

            Console.WriteLine(
                $"[AMBIENTE] Ingresso: {scena}");
        }

        public void EsciScena() => ScenaRichiesta = null;

        public void ApplicaProfilo(
            Scena scena,
            Profilo profilo,
            double durataSec,
            PacchettoAI indicatori)
        {
            Console.WriteLine(
                $"[AMBIENTE] Profilo: {profilo}");
        }

        public void RegolaParametro(
            Scena scena,
            Parametro parametro,
            double valore)
        {
            Console.WriteLine(
                $"[AMBIENTE] {parametro} = {valore}");
        }

        public void SospendiAutomatico()
        {
            NumeroSospensioni++;

            Console.WriteLine(
                "[AMBIENTE] Automatismi sospesi");
        }
    }

    public class Program
    {
        private static int errori = 0;

        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "udp")
{
    Environment.ExitCode = UdpLiveTest.Run();
    return;
}
 // NUOVO TEST FUNZIONALE
    if (args.Length > 0 && args[0] == "funzionali")
    {
        Environment.ExitCode = DecisionTests.Run();
        return;
    }
    if (args.Length > 0 && args[0] == "pacchetti")
{
    Environment.ExitCode = PacketValidatorTests.Run();
    return;
}
if (args.Length > 0 && args[0] == "latenza")
{
    Environment.ExitCode = LatencyTest.Run();
    return;
}
            Console.WriteLine(
                "=== TEST BLOCCO 2 - TOBECHILL ===");

            TestCasoUfficiale();

            Console.WriteLine();
            Console.WriteLine("==============================");

            if (errori == 0)
                Console.WriteLine("TUTTI I CONTROLLI SUPERATI");
            else
                Console.WriteLine($"ERRORI: {errori}");

            Environment.ExitCode = errori == 0 ? 0 : 1;
        }

        static void TestCasoUfficiale()
        {
            // Lettura del caso di prova originale
            string percorso = Path.Combine(
                AppContext.BaseDirectory,
                "casi.json");

            JObject documento = JObject.Parse(
                File.ReadAllText(percorso));

            JToken caso = documento["blocco2"];

            long inizio = caso["inizio_ms"].Value<long>();

            // Creazione dei blocchi simulati
            MockUI ui = new MockUI();

            MockAmbiente ambiente = new MockAmbiente();

            DecisionController controller =
                new DecisionController(ui, ambiente);

            // Avvio con consenso alla webcam
            controller.IniziaSessione(true, 0);

            controller.Preferenze(
                new Scena[0],
                new string[0]);

            // Riproduzione dei pacchetti originali
            foreach (JToken ingresso in caso["ingressi"])
            {
                long timestamp =
                    ingresso["tempo_ms"].Value<long>();

                long tempoRelativo = timestamp - inizio;

                string json =
                    ingresso["pacchetto"]
                    .ToString(Formatting.None);

                byte[] dati = Encoding.UTF8.GetBytes(json);

                bool accettato = controller.Ricevi(
                    dati,
                    timestamp,
                    tempoRelativo);

                Verifica(
                    accettato,
                    $"Pacchetto accettato a {tempoRelativo} ms");

                // Prima di un secondo:
                // non deve esserci alcuna proposta
                if (tempoRelativo == 900)
                {
                    Verifica(
                        ui.NumeroProposte == 0,
                        "900 ms: nessuna proposta");
                }
            }

            // Risultato atteso a 1000 ms
            JToken atteso =
                caso["atteso_a_1000ms"]["args"];

            long idAtteso = atteso[0].Value<long>();

            Scena scenaAttesa =
                Enum.Parse<Scena>(
                    atteso[1].Value<string>());

            string motivoAtteso =
                atteso[2].Value<string>();

            Verifica(
                ui.NumeroProposte == 1 &&
                ui.UltimoId == idAtteso &&
                ui.UltimaProposta == scenaAttesa &&
                ui.UltimoMotivo == motivoAtteso,
                "1000 ms: proposta corretta");

            Verifica(
                ui.UltimoStato == Segnale.valido,
                "Segnale stabile");

            // Simulazione del click Accetta
            long idAccettato =
                caso["poi"]["args"][0].Value<long>();

            controller.Accetta(idAccettato);

            Scena ingressoAtteso =
                Enum.Parse<Scena>(
                    caso["atteso"]["args"][0]
                        .Value<string>());

            Verifica(
                ambiente.ScenaRichiesta == ingressoAtteso &&
                ambiente.NumeroIngressi == 1,
                "Accettazione: ingresso nella Foresta");

            // Un secondo click non deve avere effetto
            controller.Accetta(idAccettato);

            Verifica(
                ambiente.NumeroIngressi == 1,
                "Proposta gia' accettata: nessun effetto");

            int sospensioniPrecedenti =
                ambiente.NumeroSospensioni;

            // Esattamente 500 ms dall'ultimo frame
            controller.Aggiorna(1500);

            Verifica(
                ui.UltimoStato == Segnale.valido,
                "1500 ms: segnale non ancora scaduto");

            // Superamento del timeout
            controller.Aggiorna(1501);

            Verifica(
                ambiente.NumeroSospensioni >
                sospensioniPrecedenti,
                "1501 ms: automatismi sospesi");

            Verifica(
                ui.UltimoStato == Segnale.perso,
                "1501 ms: segnale perso");

            controller.FineSessione();
        }

        static void Verifica(
            bool condizione,
            string descrizione)
        {
            if (condizione)
            {
                Console.ForegroundColor =
                    ConsoleColor.Green;

                Console.WriteLine(
                    "[PASS] " + descrizione);
            }
            else
            {
                errori++;

                Console.ForegroundColor =
                    ConsoleColor.Red;

                Console.WriteLine(
                    "[FAIL] " + descrizione);
            }

            Console.ResetColor();
        }
    }
}
