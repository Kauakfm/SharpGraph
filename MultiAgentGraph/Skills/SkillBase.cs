using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Skills
{
    public abstract class SkillBase : ISkill
    {
        protected readonly ToolRegistry Tools;
        protected readonly ILlmClient Llm;
        protected readonly IEventEmitter Emitter;
        protected readonly RetryPolicy Retry;

        public abstract string Name { get; }
        public abstract string Description { get; }
        public abstract List<string> SupportedActions { get; }

        protected SkillBase(ToolRegistry tools, ILlmClient llm, IEventEmitter emitter, RetryPolicy retry = null)
        {
            Tools = tools;
            Llm = llm;
            Emitter = emitter;
            Retry = retry ?? new RetryPolicy();
        }

        public bool CanHandle(string action) =>
            SupportedActions.Any(a => a.Equals(action, StringComparison.OrdinalIgnoreCase));

        public abstract Task<SkillExecutionResult> ExecuteAsync(GraphState state, string action, Dictionary<string, string> parameters);

        protected async Task<ToolResult> CallToolAsync(string toolName, Dictionary<string, string> parameters)
        {
            var tool = Tools.Get(toolName);
            if (tool == null)
                return ToolResult.Fail($"Tool '{toolName}' não encontrada.");

            return await Retry.ExecuteAsync(() => tool.ExecuteAsync(parameters), toolName);
        }

        protected SkillExecutionResult CheckRequiredParam(Dictionary<string, string> parameters, string paramName, string question)
        {
            if (parameters.ContainsKey(paramName) && !string.IsNullOrEmpty(parameters[paramName]))
                return null;
            return SkillExecutionResult.AskUser(question, paramName);
        }

        protected void Log(string message) => Emitter.Emit(Name, message);
    }
}
