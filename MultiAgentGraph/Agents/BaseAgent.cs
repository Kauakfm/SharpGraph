using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Skills;

namespace MultiAgentGraph.Agents
{
    public abstract class BaseAgent
    {
        public string Name { get; }
        public string Description { get; }
        protected List<ISkill> Skills { get; } = new();
        protected ILlmClient Llm { get; }
        protected SharedMemory Memory { get; }
        protected IEventEmitter Emitter { get; }
        protected RetryPolicy Retry { get; }

        protected BaseAgent(string name, string description, ILlmClient llm, SharedMemory memory, IEventEmitter emitter, RetryPolicy retry = null)
        {
            Name = name;
            Description = description;
            Llm = llm;
            Memory = memory;
            Emitter = emitter;
            Retry = retry ?? new RetryPolicy();
        }

        public abstract Task<GraphState> ExecuteAsync(GraphState state);

        public virtual List<ActionDescriptor> GetActionDescriptors() => new();

        protected ISkill FindSkillForAction(string action)
        {
            return Skills.FirstOrDefault(s => s.CanHandle(action));
        }

        protected Dictionary<string, string> GetParamsFromState(GraphState state)
        {
            var extractedParams = state.Get<Dictionary<string, string>>("extracted_params", null);
            return extractedParams != null ? new Dictionary<string, string>(extractedParams) : new();
        }

        protected void Log(string message)
        {
            Emitter.Emit(Name, message);
            Memory.LogAgentAction(Name, message);
        }
    }

}
