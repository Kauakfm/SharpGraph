namespace MultiAgentGraph.LLM
{
    public class LlmMessage
    {
        public string Role { get; set; }
        public string Content { get; set; }

        public static LlmMessage System(string content) => new() { Role = "system", Content = content };
        public static LlmMessage User(string content) => new() { Role = "user", Content = content };
        public static LlmMessage Assistant(string content) => new() { Role = "assistant", Content = content };
    }
}
