namespace MultiAgentGraph.Memory
{
    public class ConversationMemory
    {
        private readonly List<ConversationTurn> _turns = new();
        private readonly int _maxTurns;

        public ConversationMemory(int maxTurns = 50)
        {
            _maxTurns = maxTurns;
        }

        public void AddTurn(string role, string content)
        {
            _turns.Add(new ConversationTurn(role, content, DateTime.UtcNow));
            if (_turns.Count > _maxTurns)
                _turns.RemoveAt(0);
        }

        public IReadOnlyList<ConversationTurn> GetHistory() => _turns;

        public IReadOnlyList<ConversationTurn> GetLastN(int n) =>
            _turns.Skip(Math.Max(0, _turns.Count - n)).ToList();

        public string GetFormattedHistory()
        {
            return string.Join("\n", _turns.Select(t => $"[{t.Role}]: {t.Content}"));
        }

        public void Clear() => _turns.Clear();
    }

    public record ConversationTurn(string Role, string Content, DateTime Timestamp);
}
