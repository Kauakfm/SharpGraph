using System.Collections.Concurrent;

namespace MultiAgentGraph.Memory
{
    public class SharedMemory
    {
        private readonly ConcurrentDictionary<string, object> _store = new();
        private readonly ConcurrentDictionary<string, List<string>> _agentLogs = new();

        public void Set(string key, object value) => _store[key] = value;

        public T Get<T>(string key, T defaultValue = default)
        {
            if (_store.TryGetValue(key, out var value) && value is T typed)
                return typed;
            return defaultValue;
        }

        public bool Has(string key) => _store.ContainsKey(key);

        public void Remove(string key) => _store.TryRemove(key, out _);

        public void LogAgentAction(string agentName, string action)
        {
            _agentLogs.GetOrAdd(agentName, _ => new List<string>()).Add($"[{DateTime.UtcNow:HH:mm:ss}] {action}");
        }

        public IReadOnlyList<string> GetAgentLog(string agentName)
        {
            return _agentLogs.TryGetValue(agentName, out var logs) ? logs : Array.Empty<string>();
        }

        public IReadOnlyDictionary<string, object> GetAll() => _store;

        public void Clear()
        {
            _store.Clear();
            _agentLogs.Clear();
        }
    }
}
