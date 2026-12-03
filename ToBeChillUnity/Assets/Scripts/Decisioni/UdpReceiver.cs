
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

                    lock (dataLock)
                    {
                        long? frame =
                            pacchetto.capture_timestamp_unix_ms;

                        // Segnale AI invalido
                        if (!pacchetto.tracking_valid ||
                            !pacchetto.metrics_valid)
                        {
                            invalidPacket = campione;

                            // Elimina eventuali dati validi precedenti
                            latestPacket = null;

                            if (frame.HasValue &&
                                (!ultimoFrame.HasValue ||
                                 frame.Value > ultimoFrame.Value))
                            {
                                ultimoFrame = frame.Value;
                            }

                            continue;
                        }

                        // Ignora frame ripetuti o precedenti
                        if (!frame.HasValue ||
                            (ultimoFrame.HasValue &&
                             frame.Value <= ultimoFrame.Value))
                        {
                            continue;
                        }

                        ultimoFrame = frame.Value;

                        // Conserva solamente il campione piu' recente
                        latestPacket = campione;
                    }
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

        // Trasferimento dei dati al thread principale
        public bool TryTakeLatest(
            out CampioneRicevuto valido,
            out CampioneRicevuto invalido)
        {
            lock (dataLock)
            {
                valido = latestPacket;
                invalido = invalidPacket;

                latestPacket = null;
                invalidPacket = null;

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
            }

            validator.Reset();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
