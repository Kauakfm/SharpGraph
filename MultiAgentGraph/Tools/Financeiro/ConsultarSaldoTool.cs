namespace MultiAgentGraph.Tools.Financeiro
{
    public class ConsultarSaldoTool : ITool
    {
        public string Name => "consultar_saldo";
        public string Description => "Consulta o saldo financeiro do cliente";
        public List<string> RequiredParams => new() { "cliente_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            var clienteId = parameters.GetValueOrDefault("cliente_id", "CLI-001");
            var rng = new Random(clienteId.GetHashCode());

            return Task.FromResult(ToolResult.Ok($"Saldo do cliente {clienteId}.", new Dictionary<string, object>
            {
                ["cliente_id"] = clienteId,
                ["saldo_disponivel"] = Math.Round((decimal)(rng.NextDouble() * 10000), 2),
                ["saldo_bloqueado"] = Math.Round((decimal)(rng.NextDouble() * 500), 2),
                ["ultima_movimentacao"] = DateTime.Now.AddDays(-rng.Next(0, 5)).ToString("dd/MM/yyyy"),
                ["moeda"] = "BRL"
            }));
        }
    }

}
