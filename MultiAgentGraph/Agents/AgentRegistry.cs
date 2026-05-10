using MultiAgentGraph.LLM;

namespace MultiAgentGraph.Agents
{
    public class AgentRegistry
    {
        private readonly Dictionary<string, string> _actionToAgent = new();
        private readonly List<LlmFunctionDefinition> _functionDefs = new();

        public AgentRegistry Register(BaseAgent agent)
        {
            foreach (var action in agent.GetActionDescriptors())
            {
                _actionToAgent[action.Name] = agent.Name;
                _functionDefs.Add(LlmFunctionDefinition.FromAction(action));
            }
            return this;
        }

        public List<LlmFunctionDefinition> GetFunctionDefinitions() => _functionDefs;

        public string GetAgentForAction(string actionName)
        {
            return _actionToAgent.TryGetValue(actionName, out var agent) ? agent : null;
        }

        public bool IsValidAgent(string agentName)
        {
            return _actionToAgent.ContainsValue(agentName);
        }

        public string Describe()
        {
            var lines = new List<string>();
            foreach (var group in _actionToAgent.GroupBy(kvp => kvp.Value))
            {
                lines.Add($"  {group.Key}:");
                foreach (var action in group)
                {
                    var funcDef = _functionDefs.First(f => f.Name == action.Key);
                    lines.Add($"    - {action.Key}: {funcDef.Description}");
                }
            }
            return string.Join("\n", lines);
        }
    }
}
