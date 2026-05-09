namespace MultiAgentGraph.LLM
{
    public interface ILlmClient
    {
        Task<string> CompleteAsync(List<LlmMessage> messages);
        Task<LlmToolCallResult> CompleteWithToolsAsync(List<LlmMessage> messages, List<LlmFunctionDefinition> tools);
        Task<string> GenerateResponseAsync(string context, List<string> results);
    }
}
