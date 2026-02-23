namespace SocketFlow.Server.Models
{
    public class ChatMessage
    {
        public string Name { get; set; } = string.Empty;
        public string Msg { get; set; } = string.Empty;
        public string Type { get; set; } = "Public";
        public DateTime Time { get; set; } = DateTime.Now;
    }
}