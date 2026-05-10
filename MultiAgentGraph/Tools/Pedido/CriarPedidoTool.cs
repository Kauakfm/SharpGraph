namespace MultiAgentGraph.Tools.Pedido
{
    public class CriarPedidoTool : ITool
    {
        public string Name => "criar_pedido";
        public string Description => "Cria um novo pedido";
        public List<string> RequiredParams => new() { "produto" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            var produto = parameters.GetValueOrDefault("produto", "Produto Padrão");
            var quantidade = int.TryParse(parameters.GetValueOrDefault("quantidade", "1"), out var q) ? q : 1;
            var valorUnit = decimal.TryParse(parameters.GetValueOrDefault("valor_unitario", "99.90"), out var v) ? v : 99.90m;
            var pedidoId = $"PED-{DateTime.Now:yyyyMMddHHmmss}";

            return Task.FromResult(ToolResult.Ok($"Pedido {pedidoId} criado.", new Dictionary<string, object>
            {
                ["pedido_id"] = pedidoId,
                ["produto"] = produto,
                ["quantidade"] = quantidade,
                ["valor_unitario"] = valorUnit,
                ["valor_total"] = valorUnit * quantidade,
                ["status"] = "Criado",
                ["data_criacao"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            }));
        }
    }
}
