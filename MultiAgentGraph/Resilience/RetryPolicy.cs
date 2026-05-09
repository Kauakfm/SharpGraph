namespace MultiAgentGraph.Resilience
{
    public class RetryPolicy
    {
        public int MaxRetries { get; }
        public TimeSpan InitialDelay { get; }
        public double BackoffMultiplier { get; }

        public RetryPolicy(int maxRetries = 3, int initialDelayMs = 200, double backoffMultiplier = 2.0)
        {
            MaxRetries = maxRetries;
            InitialDelay = TimeSpan.FromMilliseconds(initialDelayMs);
            BackoffMultiplier = backoffMultiplier;
        }

        public async Task<T> ExecuteAsync<T>(Func<Task<T>> action, string operationName = "operation")
        {
            var delay = InitialDelay;
            Exception lastException = null;

            for (int attempt = 0; attempt <= MaxRetries; attempt++)
            {
                try
                {
                    return await action();
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    if (attempt < MaxRetries)
                    {
                        Console.WriteLine($"  [Retry] {operationName} falhou (tentativa {attempt + 1}/{MaxRetries}): {ex.Message}");
                        await Task.Delay(delay);
                        delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * BackoffMultiplier);
                    }
                }
            }

            throw new RetryExhaustedException($"Todas as {MaxRetries} tentativas falharam para '{operationName}'.", lastException);
        }
    }

    public class RetryExhaustedException : Exception
    {
        public RetryExhaustedException(string message, Exception inner) : base(message, inner) { }
    }

}
