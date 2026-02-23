using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text;
using SocketFlow.Server.Models;

string storageDir = "Storage";
string historyPath = Path.Combine(storageDir, "ChatHistory.json");

if (!Directory.Exists(storageDir)) Directory.CreateDirectory(storageDir);

var clients = new Dictionary<string, TcpClient>();

TcpListener server = new TcpListener(IPAddress.Any, 6000);
server.Start();
Console.WriteLine(">>> SocketFlow TCP Server started on port 6000...");

while (true)
{
    var client = await server.AcceptTcpClientAsync();

    _ = Task.Run(async () =>
    {
        string? currentUserName = null;
        try
        {
            using var reader = new StreamReader(client.GetStream(), new UTF8Encoding(false));

            currentUserName = await reader.ReadLineAsync();

            if (!string.IsNullOrEmpty(currentUserName))
            {
                lock (clients) clients[currentUserName] = client;
                Console.WriteLine($"[REG] {currentUserName} connected from {client.Client.RemoteEndPoint}");

                await BroadcastUserList(clients);

                while (client.Connected)
                {
                    var line = await reader.ReadLineAsync();
                    if (line == null) break;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    await File.AppendAllTextAsync(historyPath, line + Environment.NewLine);

                    try
                    {
                        var message = JsonSerializer.Deserialize<ChatMessage>(line);
                        if (message != null)
                        {
                            Console.WriteLine($"[SAVED] {message.Name}: {message.Msg}");

                            if (message.Type.StartsWith("Private:"))
                            {
                                string targetName = message.Type.Replace("Private:", "");
                                await SendToSpecificClient(targetName, line, clients);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[ERR] JSON Error: {ex.Message} | Data: {line}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERR] Connection error with {currentUserName ?? "Unknown"}: {ex.Message}");
        }
        finally
        {
            if (!string.IsNullOrEmpty(currentUserName))
            {
                lock (clients) clients.Remove(currentUserName);
                Console.WriteLine($"[DISCONNECT] {currentUserName} left.");
                await BroadcastUserList(clients);
            }
        }
    });
}

async Task BroadcastUserList(Dictionary<string, TcpClient> currentClients)
{
    var userListJson = JsonSerializer.Serialize(currentClients.Keys.ToList());
    foreach (var name in currentClients.Keys.ToList())
    {
        await SendToSpecificClient(name, userListJson, currentClients);
    }
}

async Task SendToSpecificClient(string targetName, string data, Dictionary<string, TcpClient> currentClients)
{
    TcpClient? targetClient;
    lock (currentClients) currentClients.TryGetValue(targetName, out targetClient);

    if (targetClient != null && targetClient.Connected)
    {
        try
        {
            var writer = new StreamWriter(targetClient.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
            await writer.WriteLineAsync(data);
        }
        catch { }
    }
}