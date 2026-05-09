using System.Threading.Channels;

namespace MultiAgentGraph.Events
{
    public class ChannelEventEmitter : IEventEmitter
    {
        private readonly ChannelWriter<AgentEvent> _writer;

        public ChannelEventEmitter(ChannelWriter<AgentEvent> writer)
        {
            _writer = writer;
        }

        public void Emit(string agent, string content, string type = "thinking")
        {
            _writer.TryWrite(new AgentEvent
            {
                Type = type,
                Agent = agent,
                Content = content
            });
        }
    }
}
