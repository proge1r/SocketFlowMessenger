using System.Text.Json;

namespace SocketFlow.Client.Services
{
    public static class JsonProvider
    {
        private static readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        public static string Serialize<T>(T obj) => JsonSerializer.Serialize(obj, _options);

        public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, _options);
    }
}
