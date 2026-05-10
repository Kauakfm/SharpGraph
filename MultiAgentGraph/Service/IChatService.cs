using MultiAgentGraph.Events;
using MultiAgentGraph.Models;
using System.Threading.Channels;

namespace MultiAgentGraph.Service
{
    public interface IChatService
    {
        Task ProcessAsync(ChatRequest request, ChannelWriter<AgentEvent> writer, CancellationToken ct);
    }
}
