namespace MultiAgentGraph.Resilience
{
    public class CircuitBreaker
    {
        private readonly int _failureThreshold;
        private readonly TimeSpan _resetTimeout;
        private int _failureCount;
        private DateTime _lastFailureTime;
        private CircuitState _state;

        public CircuitBreaker(int failureThreshold = 5, int resetTimeoutSeconds = 30)
        {
            _failureThreshold = failureThreshold;
            _resetTimeout = TimeSpan.FromSeconds(resetTimeoutSeconds);
            _state = CircuitState.Closed;
        }

        public CircuitState State => _state;

        public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
        {
            if (_state == CircuitState.Open)
            {
                if (DateTime.UtcNow - _lastFailureTime >= _resetTimeout)
                    _state = CircuitState.HalfOpen;
                else
                    throw new CircuitBreakerOpenException("Circuit breaker está aberto. Operação bloqueada.");
            }

            try
            {
                var result = await action();
                if (_state == CircuitState.HalfOpen)
                {
                    _state = CircuitState.Closed;
                    _failureCount = 0;
                }
                return result;
            }
            catch (Exception)
            {
                _failureCount++;
                _lastFailureTime = DateTime.UtcNow;
                if (_failureCount >= _failureThreshold)
                    _state = CircuitState.Open;
                throw;
            }
        }

        public void Reset()
        {
            _state = CircuitState.Closed;
            _failureCount = 0;
        }
    }

    public enum CircuitState { Closed, Open, HalfOpen }

    public class CircuitBreakerOpenException : Exception
    {
        public CircuitBreakerOpenException(string message) : base(message) { }
    }
}
