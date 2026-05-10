using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Skills
{
    public class UsuarioSkill : SkillBase
    {
        public override string Name => "usuario_skill";
        public override string Description => "Gerencia fluxos de usuário: consulta, atualização e senha";
        public override List<string> SupportedActions => new() { "consultar_usuario", "atualizar_cadastro", "resetar_senha" };

        public UsuarioSkill(ToolRegistry tools, ILlmClient llm, IEventEmitter emitter, RetryPolicy retry = null)
            : base(tools, llm, emitter, retry) { }

        public override async Task<SkillExecutionResult> ExecuteAsync(GraphState state, string action, Dictionary<string, string> parameters)
        {
            return action switch
            {
                "consultar_usuario" => await ConsultarUsuarioFlow(state, parameters),
                "atualizar_cadastro" => await AtualizarCadastroFlow(state, parameters),
                "resetar_senha" => await ResetarSenhaFlow(state, parameters),
                _ => SkillExecutionResult.Fail($"Ação '{action}' não suportada pelo UsuarioSkill.")
            };
        }

        private async Task<SkillExecutionResult> ConsultarUsuarioFlow(GraphState state, Dictionary<string, string> parameters)
        {
            if (!parameters.ContainsKey("cliente_id"))
                parameters["cliente_id"] = state.Get<string>("cliente_id", "CLI-001");
            if (!parameters.ContainsKey("cliente_nome"))
                parameters["cliente_nome"] = state.Get<string>("cliente_nome", "João Silva");

            Log("Buscando dados do usuário...");
            var result = await CallToolAsync("buscar_usuario", parameters);

            return result.Success
                ? SkillExecutionResult.Done("Dados do usuário encontrados.", new List<ToolResult> { result }, result.Data)
                : SkillExecutionResult.Fail(result.Message);
        }

        private async Task<SkillExecutionResult> AtualizarCadastroFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var checkCampo = CheckRequiredParam(parameters, "campo_atualizar", "Qual campo deseja atualizar? (email, telefone, endereço)");
            if (checkCampo != null) return checkCampo;

            var checkValor = CheckRequiredParam(parameters, "novo_valor", $"Qual o novo valor para '{parameters["campo_atualizar"]}'?");
            if (checkValor != null) return checkValor;

            if (!parameters.ContainsKey("cliente_id"))
                parameters["cliente_id"] = state.Get<string>("cliente_id", "CLI-001");

            Log($"Atualizando {parameters["campo_atualizar"]}...");

            var busca = await CallToolAsync("buscar_usuario", parameters);
            var update = await CallToolAsync("atualizar_cadastro", parameters);

            var results = new List<ToolResult> { busca, update };
            return update.Success
                ? SkillExecutionResult.Done($"Campo '{parameters["campo_atualizar"]}' atualizado.", results, update.Data)
                : SkillExecutionResult.Fail(update.Message);
        }

        private async Task<SkillExecutionResult> ResetarSenhaFlow(GraphState state, Dictionary<string, string> parameters)
        {
            if (!parameters.ContainsKey("cliente_id"))
                parameters["cliente_id"] = state.Get<string>("cliente_id", "CLI-001");

            Log("Buscando dados do usuário para envio do link...");
            var busca = await CallToolAsync("buscar_usuario", parameters);

            if (busca.Success && busca.Data.ContainsKey("email"))
                parameters["email"] = busca.Data["email"].ToString();

            Log("Enviando link de redefinição...");
            var reset = await CallToolAsync("resetar_senha", parameters);

            var results = new List<ToolResult> { busca, reset };
            return reset.Success
                ? SkillExecutionResult.Done(reset.Message, results, reset.Data)
                : SkillExecutionResult.Fail(reset.Message);
        }
    }
}
