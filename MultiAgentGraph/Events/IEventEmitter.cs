namespace MultiAgentGraph.Events
{
    public interface IEventEmitter
    {
        void Emit(string agent, string content, string type = "thinking");
    }

    public class NoOpEventEmitter : IEventEmitter
    {
        public void Emit(string agent, string content, string type = "thinking") { }
    }
}
