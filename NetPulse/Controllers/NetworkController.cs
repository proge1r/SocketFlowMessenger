using SocketFlow.Client.Models;
using SocketFlow.Client.Services;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace SocketFlow.Client.Controllers
{
    public class NetworkController
    {
        private UdpClient _udpClient;
        private TcpClient? _tcpClient;
        private const string MulticastAddress = "239.0.0.1";
        private const int Port = 5000;
        private const int ServerTcpPort = 6000;

        public event Action<ChatMessage>? OnMessageReceived;
        public event Action<List<string>>? OnUsersUpdated;

        public NetworkController()
        {
            _udpClient = new UdpClient();
            _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
            _udpClient.JoinMulticastGroup(IPAddress.Parse(MulticastAddress));
        }

        public async Task StartListeningAsync()
        {
            while (true)
            {
                try
                {
                    var result = await _udpClient.ReceiveAsync();
                    string json = Encoding.UTF8.GetString(result.Buffer);
                    var message = JsonProvider.Deserialize<ChatMessage>(json);

                    if (message != null)
                        OnMessageReceived?.Invoke(message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ERR] Произошла ошибка: {ex.Message}");
                }
            }
        }

        public async Task SendBroadcastAsync(string name, string text)
        {
            var msg = new ChatMessage { Name = name, Msg = text, Type = "Public" };
            string json = JsonProvider.Serialize(msg);

            byte[] data = Encoding.UTF8.GetBytes(json);
            await _udpClient.SendAsync(data, data.Length, MulticastAddress, Port);

            if (_tcpClient != null && _tcpClient.Connected)
            {
                var stream = _tcpClient.GetStream();
                var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
                await writer.WriteLineAsync(json);
            }
        }

        public async Task ConnectToServerAsync(string name)
        {
            _tcpClient = new TcpClient();
            await _tcpClient.ConnectAsync("127.0.0.1", ServerTcpPort);

            var writer = new StreamWriter(_tcpClient.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
            await writer.WriteLineAsync(name);

            _ = Task.Run(async () => {
                var reader = new StreamReader(_tcpClient.GetStream(), Encoding.UTF8);
                while (_tcpClient != null && _tcpClient.Connected)
                {
                    var line = await reader.ReadLineAsync();
                    if (line != null)
                    {
                        var users = JsonProvider.Deserialize<List<string>>(line);
                        if (users != null) OnUsersUpdated?.Invoke(users);
                    }
                }
            });
        }

        public async Task SendPrivateMessageAsync(string targetName, string senderName, string text)
        {
            var msg = new ChatMessage
            {
                Name = senderName,
                Msg = text,
                Type = $"Private:{targetName}"
            };

            string json = JsonProvider.Serialize(msg);
            if (_tcpClient != null && _tcpClient.Connected)
            {
                var stream = _tcpClient.GetStream();
                using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
                await writer.WriteLineAsync(json);
            }
        }
    }
}
