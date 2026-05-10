namespace MultiAgentGraph.Tools
{
    public class ToolRegistry
    {
        private readonly Dictionary<string, ITool> _tools = new();

        public ToolRegistry Register(ITool tool)
        {
            _tools[tool.Name] = tool;
            return this;
        }

        public ITool Get(string name) =>
            _tools.TryGetValue(name, out var tool) ? tool : null;

        public List<string> GetToolNames() => _tools.Keys.ToList();

        public List<ITool> GetAll() => _tools.Values.ToList();

        public List<string> GetToolNamesForDomain(string domain) =>
            _tools.Values.Where(t => t.Name.StartsWith(domain) || t.GetType().Namespace?.Contains(domain, StringComparison.OrdinalIgnoreCase) == true)
                  .Select(t => t.Name).ToList();

        public string Describe()
        {
            return string.Join("\n", _tools.Values.Select(t =>
                $"- {t.Name}: {t.Description} (params: {string.Join(", ", t.RequiredParams)})"));
        }
    }
}
