namespace MultiAgentGraph.Events
{
    public class AgentEvent
    {
        public string Type { get; set; }
        public string Agent { get; set; }
        public string Content { get; set; }
        public string Timestamp { get; set; } = DateTime.UtcNow.ToString("o");
    }
}
