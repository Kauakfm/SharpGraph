using MultiAgentGraph.Core;
using System.Collections.Concurrent;

namespace MultiAgentGraph.Sessions
{
    public class SessionManager
    {
        private readonly ConcurrentDictionary<string, GraphState> _sessions = new();

        public void Save(string sessionId, GraphState state) => _sessions[sessionId] = state.Clone();

        public GraphState Restore(string sessionId)
        {
            _sessions.TryRemove(sessionId, out var state);
            return state;
        }
            
        public bool HasSession(string sessionId) => _sessions.ContainsKey(sessionId);
    }
}
