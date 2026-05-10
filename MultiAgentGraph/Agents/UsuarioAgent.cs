using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Skills;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Agents
{
    public class UsuarioAgent : BaseAgent
    {
        public UsuarioAgent(ILlmClient llm, SharedMemory memory, ToolRegistry tools, IEventEmitter emitter, RetryPolicy retry = null)
            : base("usuario_agent", "Agente de usuário", llm, memory, emitter, retry)
        {
            Skills.Add(new UsuarioSkill(tools, llm, emitter, retry));
        }

        public override List<ActionDescriptor> GetActionDescriptors() => new()
    {
        new()
        {
            Name = "consultar_usuario",
            Description = "Consulta dados cadastrais do usuário (nome, email, telefone, endereço)",
            Parameters = new()
        },
        new()
        {
            Name = "atualizar_cadastro",
            Description = "Atualiza dados cadastrais do usuário (email, telefone, endereço)",
            Parameters = new()
            {
                new() { Name = "campo_atualizar", Description = "Campo a ser atualizado (email, telefone, endereço)", Required = true },
                new() { Name = "novo_valor", Description = "Novo valor para o campo", Required = true }
            }
        },
        new()
        {
            Name = "resetar_senha",
            Description = "Envia link de redefinição de senha para o email do cliente",
            Parameters = new()
        }
    };

        public override async Task<GraphState> ExecuteAsync(GraphState state)
        {
            var action = state.Get<string>("target_action", "");
            var parameters = GetParamsFromState(state);
            Log($"Ação: {action} | Params: {string.Join(", ", parameters.Select(p => $"{p.Key}={p.Value}"))}");

            var skill = FindSkillForAction(action);
            if (skill == null)
            {
                Log("Nenhuma skill encontrada.");
                state.Set("skill_summary", "Não foi possível processar sua solicitação de usuário.");
                state.Set("agent_success", false);
                return state;
            }

            var result = await skill.ExecuteAsync(state, action, parameters);

            if (result.NeedsUserInput)
            {
                Log($"Informação necessária: {result.UserQuestion}");
                state.Set("needs_user_input", true);
                state.Set("missing_param", result.MissingParam);
                state.Set("missing_param_question", result.UserQuestion);
                return state;
            }

            state.Set("skill_summary", result.Summary);
            state.Set("agent_success", result.Success);
            foreach (var kvp in result.OutputData)
                state.Set(kvp.Key, kvp.Value);

            Log($"Resultado: {(result.Success ? "OK" : "FALHA")} - {result.Summary}");
            return state;
        }
    }
}
