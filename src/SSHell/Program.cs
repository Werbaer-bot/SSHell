using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;


namespace SSHell;

internal class Program
{
 
    internal record Options
    {
        public int Port { get; set; }
        public int MinDelay { get; set; }
        public int MaxDelay { get; set; }
        public bool Verbose { get; set; }
        public required string HubUrl { get; set; }
    }

    private static TimeSpan totalWastedTime = new();
    private static int totalClientsHandled = 0;

    private static readonly object statsLock = new();
    private static readonly object consoleLock = new();

    private static readonly ConcurrentDictionary<Task, byte> clientTasks = new();

    static async Task<int> Main()
    {
        var options = new Options
        {
            Port = int.TryParse(Environment.GetEnvironmentVariable("SSHELL_PORT"), out var port) ? port : 2222,
            MinDelay = int.TryParse(Environment.GetEnvironmentVariable("SSHELL_MIN_DELAY"), out var min) ? min : 1000,
            MaxDelay = int.TryParse(Environment.GetEnvironmentVariable("SSHELL_MAX_DELAY"), out var max) ? max : 5000,
            Verbose = !bool.TryParse(Environment.GetEnvironmentVariable("SSHELL_VERBOSE"), out var verbose) || verbose,
            HubUrl = Environment.GetEnvironmentVariable("SSHELL_HUBURL")?.TrimEnd('/') ?? ""
        };

        if (options.Port is < 1 or > 65535 || options.MinDelay < 0 ||
            options.MaxDelay < options.MinDelay || options.MaxDelay == int.MaxValue)
        {
            Console.Error.WriteLine("Invalid port or delay range.");
            return 1;
        }

        if (options.HubUrl.Length > 0)
            await AttackNotifier.InitAsync(options.HubUrl + "/attackhub");

        using var shutdown = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            shutdown.Cancel();
        };

        return await RunTarpit(options, shutdown.Token);
    }

    static async Task<int> RunTarpit(Options options, CancellationToken cancellationToken)
    {
        TcpListener listener = new(IPAddress.Parse(Environment.GetEnvironmentVariable("SSHELL_BIND") ?? "127.0.0.1"), options.Port);

        try
        {
            listener.Start();
            WriteColored($"[=] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SSHell running on port {options.Port}...", ConsoleColor.Yellow);

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var client = await listener.AcceptTcpClientAsync(cancellationToken);
                    var task = HandleClientAsync(client, options);
                    clientTasks.TryAdd(task, 0);
                    _ = task.ContinueWith(t => clientTasks.TryRemove(t, out _), TaskScheduler.Default);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            WriteColored($"[!] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SSHell error: {ex.Message}", ConsoleColor.Red);
            return 69;
        }
        finally
        {
            listener.Stop();

            WriteColored($"[=] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SSHell shutting down, waiting for client tasks...", ConsoleColor.Yellow);

            try
            {
                await Task.WhenAny(Task.WhenAll(clientTasks.Keys), Task.Delay(5000));
            }
            catch (Exception ex)
            {
                WriteColored($"[!] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error during client shutdown: {ex}", ConsoleColor.Red);
            }

            WriteColored($"[=] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SSHell cleanly stopped. Bye!", ConsoleColor.Yellow);
        }

        return 0;
    }


    static async Task HandleClientAsync(TcpClient client, Options options)
    {
        Stopwatch stopwatch = new();
        var clientIp = ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();

        stopwatch.Start();
        WriteColored($"[+] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] CONNECT    | {clientIp,-15} ", ConsoleColor.Green);

        try
        {
            var stream = client.GetStream();
            await SendBanner(stream, options);
            await SendRealKexInitAsync(stream, options);
        }
        catch (Exception ex) when (ex is SocketException || ex is IOException)
        {
        }
        catch (Exception ex)
        {
            if (options.Verbose)
                WriteColored($"[!] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] SSHell Error: {ex}", ConsoleColor.Red);
        }
        finally
        {
            stopwatch.Stop();
            lock (statsLock)
            {
                totalWastedTime += stopwatch.Elapsed;
                totalClientsHandled++;
            }

            var formattedTime = string.Format("{0:D2}:{1:D2}:{2:D2}:{3:D2}", totalWastedTime.Days, totalWastedTime.Hours, totalWastedTime.Minutes, totalWastedTime.Seconds);

            WriteColored($"[-] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] DISCONNECT | {clientIp,-15} | Session Time: {stopwatch.Elapsed:mm\\:ss}", ConsoleColor.Red);
            WriteColored($"[=] [{DateTime.Now:yyyy-MM-dd HH:mm:ss}] TOTAL TIME WASTED: {formattedTime} | TOTAL CLIENTS: {totalClientsHandled}", ConsoleColor.Yellow);
            client.Close();
            if (options.HubUrl.Length > 0)
                await AttackNotifier.SendAttackAsync(clientIp, stopwatch.Elapsed);
        }
    }

    internal static async Task SendBanner(Stream stream, Options options)
    {
        string banner = "SSH-2.0-OpenSSH_8.2p1 Debian-4\r\n";

        int chunkSize = Random.Shared.Next(1, 5);
        ReadOnlyMemory<byte> buffer;

        for (int i = 0; i < banner.Length; i += chunkSize)
        {
            int remaining = banner.Length - i;
            int currentChunkSize = remaining < chunkSize ? remaining : chunkSize;
            string bannerChunk = banner.Substring(i, currentChunkSize);

            buffer = Encoding.ASCII.GetBytes(bannerChunk);
            await stream.WriteAsync(buffer);
            await stream.FlushAsync();

            int delay = Random.Shared.Next(options.MinDelay, options.MaxDelay + 1);
            await Task.Delay(delay);
        }
    }

    internal static async Task SendRealKexInitAsync(Stream stream, Options options)
    {
        using var payload = new MemoryStream();
        using var payloadWriter = new BinaryWriter(payload);

        byte messageNumber = 0x14; // SSH_MSG_KEXINIT
        payloadWriter.Write(messageNumber);

        // Cookie: 16 random bytes
        byte[] cookie = new byte[16];
        RandomNumberGenerator.Fill(cookie);
        payloadWriter.Write(cookie);

        // Helper to write SSH name-lists
        void WriteNameList(params string[] items)
        {
            string csv = string.Join(",", items);
            var data = Encoding.ASCII.GetBytes(csv);
            payloadWriter.Write(IPAddress.HostToNetworkOrder(data.Length));
            payloadWriter.Write(data);
        }

        // Name-lists (should be comma-separated, even if just one item)
        WriteNameList("diffie-hellman-group14-sha256", "diffie-hellman-group14-sha1"); // kex_algorithms
        WriteNameList("ecdsa-sha2-nistp256", "ssh-ed25519", "ssh-rsa");                     // server_host_key_algorithms
        WriteNameList("aes128-ctr");                  // encryption_algorithms_client_to_server
        WriteNameList("aes128-ctr");                  // encryption_algorithms_server_to_client
        WriteNameList("hmac-sha2-256", "hmac-sha1", "umac-64@openssh.com", "hmac-sha2-256-etm@openssh.com", "hmac-sha1-etm@openssh.com");
        WriteNameList("hmac-sha2-256", "hmac-sha1", "umac-64@openssh.com", "hmac-sha2-256-etm@openssh.com", "hmac-sha1-etm@openssh.com");
        WriteNameList("none");                        // compression_algorithms_client_to_server
        WriteNameList("none");                        // compression_algorithms_server_to_client
        WriteNameList("");                            // languages_client_to_server
        WriteNameList("");                            // languages_server_to_client

        payloadWriter.Write((byte)0);                 // first_kex_packet_follows = false
        payloadWriter.Write(0);                       // reserved (uint32)

        byte[] payloadBytes = payload.ToArray();

        // Compute padding
        int blockSize = 8;
        int paddingLength = blockSize - ((payloadBytes.Length + 5) % blockSize);
        if (paddingLength < 4)
            paddingLength += blockSize;

        int packetLength = payloadBytes.Length + paddingLength + 1;

        using var packet = new MemoryStream();
        using var writer = new BinaryWriter(packet);

        writer.Write(IPAddress.HostToNetworkOrder(packetLength));
        writer.Write((byte)paddingLength);
        writer.Write(payloadBytes);

        byte[] padding = new byte[paddingLength];
        RandomNumberGenerator.Fill(padding);
        writer.Write(padding);

        byte[] finalPacket = packet.ToArray();

        // Slowly send the message with optional min/max delays
        foreach (byte b in finalPacket)
        {
            await stream.WriteAsync(new byte[] { b });
            await stream.FlushAsync();

            int delay = Random.Shared.Next(options.MinDelay, options.MaxDelay + 1);
            await Task.Delay(delay);
        }
    }

    internal static void WriteColored(string message, ConsoleColor color)
    {
        lock (consoleLock)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }
    }

}
