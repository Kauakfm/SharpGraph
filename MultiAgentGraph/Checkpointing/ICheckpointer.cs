using MultiAgentGraph.Core;

namespace MultiAgentGraph.Checkpointing
{

    public interface ICheckpointer
    {
        Task SaveAsync(string checkpointId, GraphState state);
        Task<GraphState> LoadAsync(string checkpointId);
        Task<IReadOnlyList<string>> ListCheckpointsAsync();
        Task ClearAsync();
    }
}
