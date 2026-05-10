namespace MultiAgentGraph.Tools.Pedido
{
    public class CancelarPedidoTool : ITool
    {
        public string Name => "cancelar_pedido";
        public string Description => "Cancela um pedido existente";
        public List<string> RequiredParams => new() { "pedido_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            if (!parameters.TryGetValue("pedido_id", out var pedidoId))
                return Task.FromResult(ToolResult.Fail("Parâmetro 'pedido_id' é obrigatório."));

            var motivo = parameters.GetValueOrDefault("motivo", "Solicitado pelo cliente");

            return Task.FromResult(ToolResult.Ok($"Pedido {pedidoId} cancelado.", new Dictionary<string, object>
            {
                ["pedido_id"] = pedidoId,
                ["status"] = "Cancelado",
                ["motivo"] = motivo,
                ["data_cancelamento"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                ["reembolso_pendente"] = true
            }));
        }
    }
}
