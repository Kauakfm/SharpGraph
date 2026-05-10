namespace MultiAgentGraph.Tools.Usuario
{
    public class BuscarUsuarioTool : ITool
    {
        public string Name => "buscar_usuario";
        public string Description => "Busca dados cadastrais do usuário";
        public List<string> RequiredParams => new() { "cliente_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            var clienteId = parameters.GetValueOrDefault("cliente_id", "CLI-001");
            var nome = parameters.GetValueOrDefault("cliente_nome", "João Silva");

            return Task.FromResult(ToolResult.Ok($"Usuário {nome} encontrado.", new Dictionary<string, object>
            {
                ["cliente_id"] = clienteId,
                ["nome"] = nome,
                ["email"] = $"{nome.ToLower().Replace(" ", ".")}@email.com",
                ["telefone"] = "(11) 99999-0000",
                ["endereco"] = "Rua Exemplo, 123 - São Paulo/SP",
                ["status_conta"] = "Ativa",
                ["membro_desde"] = "01/2023"
            }));
        }
    }
}
