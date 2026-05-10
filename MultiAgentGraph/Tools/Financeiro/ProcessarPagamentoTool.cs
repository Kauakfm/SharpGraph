namespace MultiAgentGraph.Tools.Financeiro
{
    public class ProcessarPagamentoTool : ITool
    {
        public string Name => "processar_pagamento";
        public string Description => "Processa um pagamento ou reembolso";
        public List<string> RequiredParams => new() { "valor" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            if (!decimal.TryParse(parameters.GetValueOrDefault("valor", "0"), out var valor) || valor <= 0)
                return Task.FromResult(ToolResult.Fail("Valor do pagamento inválido ou não informado."));

            var metodo = parameters.GetValueOrDefault("metodo", "PIX");
            var txnId = $"TXN-{DateTime.Now:yyyyMMddHHmmss}-{new Random().Next(1000, 9999)}";

            return Task.FromResult(ToolResult.Ok($"Pagamento de R$ {valor:F2} via {metodo} processado.", new Dictionary<string, object>
            {
                ["transacao_id"] = txnId,
                ["valor"] = valor,
                ["metodo"] = metodo,
                ["status"] = "Aprovado",
                ["data"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")
            }));
        }
    }
}
