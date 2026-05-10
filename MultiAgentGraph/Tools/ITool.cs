namespace MultiAgentGraph.Tools
{
    public interface ITool
    {
        string Name { get; }
        string Description { get; }
        List<string> RequiredParams { get; }
        Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters);
    }
}
