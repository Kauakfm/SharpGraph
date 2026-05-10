namespace MultiAgentGraph.Tools.Pedido
{
    public class BuscarPedidoTool : ITool
    {
        public string Name => "buscar_pedido";
        public string Description => "Busca detalhes de um pedido pelo ID";
        public List<string> RequiredParams => new() { "pedido_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("pedido_id", out var pedidoId))
                return Task.FromResult(ToolResult.Fail("Parâmetro 'pedido_id' é obrigatório."));

            var rng = new Random(pedidoId.GetHashCode());
            var statuses = new[] { "Em processamento", "Separação", "Enviado", "Em trânsito", "Entregue" };
            var produtos = new[] { "Notebook Dell", "iPhone 15", "Monitor LG", "Teclado Mecânico", "Mouse Gamer" };
            var valor = Math.Round((decimal)(rng.NextDouble() * 5000 + 100), 2);

            return Task.FromResult(ToolResult.Ok($"Pedido {pedidoId} encontrado.", new Dictionary<string, object>
            {
                ["pedido_id"] = pedidoId,
                ["produto"] = produtos[rng.Next(produtos.Length)],
                ["quantidade"] = rng.Next(1, 5),
                ["valor_total"] = valor,
                ["status"] = statuses[rng.Next(statuses.Length)],
                ["data_criacao"] = DateTime.Now.AddDays(-rng.Next(1, 30)).ToString("dd/MM/yyyy"),
                ["previsao_entrega"] = DateTime.Now.AddDays(rng.Next(1, 10)).ToString("dd/MM/yyyy")
            }));
        }
    }
}
