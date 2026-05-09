namespace MultiAgentGraph.Core
{
    public class StateGraph
    {
        private readonly Dictionary<string, Func<GraphState, Task<GraphState>>> _nodes = new();
        private readonly Dictionary<string, string> _directEdges = new();
        private readonly Dictionary<string, Func<GraphState, string>> _conditionalEdges = new();
        private string _entryPoint;
        private readonly HashSet<string> _finishPoints = new();

        public StateGraph AddNode(string name, Func<GraphState, Task<GraphState>> action)
        {
            if (name == Constants.START || name == Constants.END)
                throw new ArgumentException($"Cannot use reserved name: {name}");
            _nodes[name] = action;
            return this;
        }

        public StateGraph AddEdge(string from, string to)
        {
            _directEdges[from] = to;
            return this;
        }

        public StateGraph AddConditionalEdge(string from, Func<GraphState, string> router)
        {
            _conditionalEdges[from] = router;
            return this;
        }

        public StateGraph SetEntryPoint(string name)
        {
            _entryPoint = name;
            return this;
        }

        public StateGraph SetFinishPoint(string name)
        {
            _finishPoints.Add(name);
            return this;
        }

        public CompiledGraph Compile(Checkpointing.ICheckpointer checkpointer = null)
        {
            if (_entryPoint == null)
                throw new InvalidOperationException("Entry point not set.");
            if (!_nodes.ContainsKey(_entryPoint))
                throw new InvalidOperationException($"Entry point '{_entryPoint}' not found in nodes.");

            return new CompiledGraph(_nodes, _directEdges, _conditionalEdges, _entryPoint, _finishPoints, checkpointer);
        }
    }
}
