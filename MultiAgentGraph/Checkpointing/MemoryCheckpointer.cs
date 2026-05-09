using MultiAgentGraph.Core;

namespace MultiAgentGraph.Checkpointing
{
    public class MemoryCheckpointer : ICheckpointer
    {
        private readonly Dictionary<string, GraphState> _snapshots = new();

        public Task SaveAsync(string checkpointId, GraphState state)
        {
            _snapshots[checkpointId] = state.Clone();
            return Task.CompletedTask;
        }

        public Task<GraphState> LoadAsync(string checkpointId)
        {
            _snapshots.TryGetValue(checkpointId, out var state);
            return Task.FromResult(state?.Clone());
        }

        public Task<IReadOnlyList<string>> ListCheckpointsAsync()
        {
            IReadOnlyList<string> keys = _snapshots.Keys.ToList();
            return Task.FromResult(keys);
        }

        public Task ClearAsync()
        {
            _snapshots.Clear();
            return Task.CompletedTask;
        }
    }
}
