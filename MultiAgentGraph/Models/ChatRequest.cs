namespace MultiAgentGraph.Models
{
    public class ChatRequest
    {
        public string Message { get; set; }
        public string SessionId { get; set; }
        public string ClienteId { get; set; } = "CLI-001";
        public string ClienteNome { get; set; } = "João Silva";
    }
}
