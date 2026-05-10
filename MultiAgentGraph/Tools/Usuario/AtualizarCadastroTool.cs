namespace MultiAgentGraph.Tools.Usuario
{
    public class AtualizarCadastroTool : ITool
    {
        public string Name => "atualizar_cadastro";
        public string Description => "Atualiza um campo do cadastro do usuário";
        public List<string> RequiredParams => new() { "cliente_id", "campo_atualizar", "novo_valor" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            var clienteId = parameters.GetValueOrDefault("cliente_id", "CLI-001");
            var campo = parameters.GetValueOrDefault("campo_atualizar", "email");
            var valor = parameters.GetValueOrDefault("novo_valor", "");

            if (string.IsNullOrEmpty(valor))
                return Task.FromResult(ToolResult.Fail($"Novo valor para '{campo}' não informado."));

            return Task.FromResult(ToolResult.Ok($"Campo '{campo}' atualizado.", new Dictionary<string, object>
            {
                ["cliente_id"] = clienteId,
                ["campo"] = campo,
                ["novo_valor"] = valor,
                ["data_alteracao"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            }));
        }
    }
}
