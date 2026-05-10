namespace MultiAgentGraph.Tools
{
    public class ToolResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public Dictionary<string, object> Data { get; set; } = new();

        public static ToolResult Ok(string message, Dictionary<string, object> data = null)
            => new() { Success = true, Message = message, Data = data ?? new() };

        public static ToolResult Fail(string message)
            => new() { Success = false, Message = message };

        public string Summarize()
        {
            var parts = new List<string> { Message };
            foreach (var kvp in Data)
                parts.Add($"  {kvp.Key}: {kvp.Value}");
            return string.Join("\n", parts);
        }
    }
}
