namespace MultiAgentGraph.Tools.Financeiro
{
    public class ConsultarGastosTool : ITool
    {
        public string Name => "consultar_gastos";
        public string Description => "Consulta gastos de um pedido específico";
        public List<string> RequiredParams => new() { "pedido_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("pedido_id", out var pedidoId))
                return Task.FromResult(ToolResult.Fail("Parâmetro 'pedido_id' é obrigatório."));

            var rng = new Random(pedidoId.GetHashCode());
            var subtotal = Math.Round((decimal)(rng.NextDouble() * 3000 + 50), 2);
            var frete = Math.Round((decimal)(rng.NextDouble() * 50 + 10), 2);
            var desconto = Math.Round((decimal)(rng.NextDouble() * 100), 2);

            return Task.FromResult(ToolResult.Ok($"Gastos do pedido {pedidoId}.", new Dictionary<string, object>
            {
                ["pedido_id"] = pedidoId,
                ["subtotal"] = subtotal,
                ["frete"] = frete,
                ["desconto"] = desconto,
                ["total"] = subtotal + frete - desconto,
                ["metodo_pagamento"] = rng.Next(2) == 0 ? "PIX" : "Cartão de Crédito",
                ["parcelas"] = rng.Next(1, 12),
                ["data_pagamento"] = DateTime.Now.AddDays(-rng.Next(1, 30)).ToString("dd/MM/yyyy")
            }));
        }
    }

}
