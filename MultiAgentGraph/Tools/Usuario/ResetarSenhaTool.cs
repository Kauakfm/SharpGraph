namespace MultiAgentGraph.Tools.Usuario
{
    public class ResetarSenhaTool : ITool
    {
        public string Name => "resetar_senha";
        public string Description => "Envia link de redefinição de senha";
        public List<string> RequiredParams => new() { "cliente_id" };

        public Task<ToolResult> ExecuteAsync(Dictionary<string, string> parameters)
        {
            var clienteId = parameters.GetValueOrDefault("cliente_id", "CLI-001");
            var email = parameters.GetValueOrDefault("email", "usuario@email.com");

            return Task.FromResult(ToolResult.Ok($"Link de redefinição enviado para {email}.", new Dictionary<string, object>
            {
                ["cliente_id"] = clienteId,
                ["email_enviado"] = email,
                ["token_expira_em"] = "30 minutos",
                ["data_solicitacao"] = DateTime.Now.ToString("dd/MM/yyyy HH:mm")
            }));
        }
    }

}
