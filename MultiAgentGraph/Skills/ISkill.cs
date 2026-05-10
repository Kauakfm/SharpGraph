using MultiAgentGraph.Core;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Skills
{
    public interface ISkill
    {
        string Name { get; }
        string Description { get; }
        List<string> SupportedActions { get; }
        bool CanHandle(string action);
        Task<SkillExecutionResult> ExecuteAsync(GraphState state, string action, Dictionary<string, string> parameters);
    }

    public class SkillExecutionResult
    {
        public bool Success { get; set; }
        public bool NeedsUserInput { get; set; }
        public string UserQuestion { get; set; }
        public string MissingParam { get; set; }
        public List<ToolResult> ToolResults { get; set; } = new();
        public string Summary { get; set; }
        public Dictionary<string, object> OutputData { get; set; } = new();
        public bool RequiresFollowUp { get; set; }
        public string FollowUpAgent { get; set; }
        public string FollowUpAction { get; set; }
        public Dictionary<string, string> FollowUpParams { get; set; } = new();

        public static SkillExecutionResult AskUser(string question, string missingParam)
            => new() { NeedsUserInput = true, UserQuestion = question, MissingParam = missingParam };

        public static SkillExecutionResult Done(string summary, List<ToolResult> results, Dictionary<string, object> data = null)
            => new() { Success = true, Summary = summary, ToolResults = results, OutputData = data ?? new() };

        public static SkillExecutionResult Fail(string reason)
            => new() { Success = false, Summary = reason };

        public static SkillExecutionResult WithFollowUp(string summary, List<ToolResult> results, string agent, string action, Dictionary<string, string> followUpParams)
            => new() { Success = true, Summary = summary, ToolResults = results, RequiresFollowUp = true, FollowUpAgent = agent, FollowUpAction = action, FollowUpParams = followUpParams };
    }

}
