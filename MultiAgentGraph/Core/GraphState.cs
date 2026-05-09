namespace MultiAgentGraph.Core
{
    public class GraphState
    {
        private readonly Dictionary<string, object> _data = new();

        public string CurrentNode { get; set; } = string.Empty;
        public List<string> ExecutionPath { get; } = new();
        public bool IsCompleted { get; set; }
        public string Error { get; set; }
        public int Iterations { get; set; }

        public T Get<T>(string key, T defaultValue = default)
        {
            if (_data.TryGetValue(key, out var value) && value is T typed)
                return typed;
            return defaultValue;
        }

        public void Set(string key, object value) => _data[key] = value;

        public bool Has(string key) => _data.ContainsKey(key);

        public void Remove(string key) => _data.Remove(key);

        public IReadOnlyDictionary<string, object> GetAll() => _data;

        public GraphState Clone()
        {
            var clone = new GraphState
            {
                CurrentNode = CurrentNode,
                IsCompleted = IsCompleted,
                Error = Error,
                Iterations = Iterations
            };
            foreach (var kvp in _data)
                clone._data[kvp.Key] = kvp.Value;
            foreach (var path in ExecutionPath)
                clone.ExecutionPath.Add(path);
            return clone;
        }

        public void Merge(GraphState other)
        {
            foreach (var kvp in other._data)
                _data[kvp.Key] = kvp.Value;
        }
    }
}
