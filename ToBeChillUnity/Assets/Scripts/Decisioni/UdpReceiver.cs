
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;
using ToBeChill.Contracts;

namespace ToBeChill.Decisioni
{
    // Pacchetto validato con i relativi tempi di ricezione
    public sealed class CampioneRicevuto
    {
        public PacchettoAI Pacchetto { get; }
        public long TimestampRicezione { get; }
        public long TempoMonotono { get; }

        public CampioneRicevuto(
            PacchettoAI pacchetto,
            long timestampRicezione,
            long tempoMonotono)
        {
            Pacchetto = pacchetto;
            TimestampRicezione = timestampRicezione;
            TempoMonotono = tempoMonotono;
        }
    }

    public sealed class UdpReceiver : IDisposable
    {
        private UdpClient client;
        private Thread receiveThread;

        private volatile bool running;

        private readonly object dataLock = new object();

        private readonly PacketValidator validator =
            new PacketValidator();

        private readonly Stopwatch clock =
            Stopwatch.StartNew();

        // Coda contenente soltanto l'ultimo campione valido
        private CampioneRicevuto latestPacket;

        // Segnalazione separata di invalidita'
        private CampioneRicevuto invalidPacket;

        private readonly DecisionEngine engine = new DecisionEngine();
        private Fascia? ultimaFascia;
        private bool cambioFascia;
        private long? ultimoFrame;
        private string lastError;

        public long TempoMs => clock.ElapsedMilliseconds;
        // Evento diagnostico per misurare la latenza
        internal event Action<byte[], long> DatagrammaRicevuto;

        // Avvio del ricevitore
        public void Start(int port = 5055)
        {
            if (receiveThread != null)
                return;

            validator.Reset();

            lock (dataLock)
            {
                latestPacket = null;
                invalidPacket = null;
                ultimoFrame = null;
                lastError = null;
                ultimaFascia = null;
                cambioFascia = false;
            }

            client = new UdpClient(
                new IPEndPoint(IPAddress.Loopback, port));

            running = true;

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }

        // Thread dedicato alla ricezione
        private void ReceiveLoop()
        {
            IPEndPoint sender =
                new IPEndPoint(IPAddress.Any, 0);

            try
            {
                while (running)
                {
                    byte[] data = client.Receive(ref sender);
                    // Close può sbloccare Receive con un buffer vuoto durante Stop.
                    if (!running)
                        break;

                    long timestamp =
                        DateTimeOffset.UtcNow
                        .ToUnixTimeMilliseconds();

                    long tempoMonotono = TempoMs;
                    // Registra il datagramma prima della validazione
                    DatagrammaRicevuto?.Invoke(data, timestamp);

                    // Validazione prima dell'inserimento in coda
                    if (!validator.TryValidate(
                        data,
                        timestamp,
                        out PacchettoAI pacchetto,
                        out string causa))
                    {
                        continue;
                    }

                    CampioneRicevuto campione =
                        new CampioneRicevuto(
                            pacchetto,
                            timestamp,
                            tempoMonotono);

                    RegistraCampione(campione);
                }
            }
            catch (Exception ex)
            {
                if (running)
                {
                    lock (dataLock)
                    {
                        lastError = ex.Message;
                    }
                }
            }
            finally
            {
                running = false;
            }
        }

        // Solo il thread ricevente inserisce campioni in produzione.
        // Il metodo interno consente anche prove deterministiche della coda.
        internal void RegistraCampione(CampioneRicevuto campione)
        {
            PacchettoAI pacchetto = campione.Pacchetto;

            lock (dataLock)
            {
                long? frame = pacchetto.capture_timestamp_unix_ms;

                if (!pacchetto.tracking_valid || !pacchetto.metrics_valid)
                {
                    invalidPacket = campione;
                    latestPacket = null;
                    ultimaFascia = null;
                    cambioFascia = false;

                    if (frame.HasValue &&
                        (!ultimoFrame.HasValue || frame.Value > ultimoFrame.Value))
                        ultimoFrame = frame.Value;

                    return;
                }

                if (!frame.HasValue ||
                    (ultimoFrame.HasValue && frame.Value <= ultimoFrame.Value))
                    return;

                ultimoFrame = frame.Value;
                Fascia fascia = engine.Classifica(pacchetto);

                // Memorizza anche i cambi di fascia dei campioni sovrascritti.
                if (ultimaFascia.HasValue && ultimaFascia.Value != fascia)
                    cambioFascia = true;

                ultimaFascia = fascia;
                latestPacket = campione;
            }
        }

        // Trasferimento dei dati al thread principale
        public bool TryTakeLatest(
            out CampioneRicevuto valido,
            out CampioneRicevuto invalido,
            out bool fasciaCambiata)
        {
            lock (dataLock)
            {
                valido = latestPacket;
                invalido = invalidPacket;
                fasciaCambiata = cambioFascia;

                latestPacket = null;
                invalidPacket = null;
                cambioFascia = false;

                return valido != null || invalido != null;
            }
        }

        // Eventuali errori del ricevitore
        public string LastError
        {
            get
            {
                lock (dataLock)
                {
                    return lastError;
                }
            }
        }

        // Arresto del ricevitore
        public void Stop()
        {
            running = false;

            client?.Close();
            receiveThread?.Join();

            receiveThread = null;
            client = null;

            lock (dataLock)
            {
                latestPacket = null;
                invalidPacket = null;
                ultimoFrame = null;
                ultimaFascia = null;
                cambioFascia = false;
            }

            validator.Reset();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
