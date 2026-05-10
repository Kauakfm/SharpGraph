using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Skills;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Agents
{
    public class PedidoAgent : BaseAgent
    {
        public PedidoAgent(ILlmClient llm, SharedMemory memory, ToolRegistry tools, IEventEmitter emitter, RetryPolicy retry = null)
            : base("pedido_agent", "Agente de pedidos", llm, memory, emitter, retry)
        {
            Skills.Add(new PedidoSkill(tools, llm, emitter, retry));
        }

        public override List<ActionDescriptor> GetActionDescriptors() => new()
    {
        new()
        {
            Name = "consultar_pedido",
            Description = "Consulta status e detalhes de um pedido existente",
            Parameters = new()
            {
                new() { Name = "pedido_id", Description = "ID do pedido (ex: 123, PED-456)", Required = true }
            }
        },
        new()
        {
            Name = "criar_pedido",
            Description = "Cria um novo pedido de produto",
            Parameters = new()
            {
                new() { Name = "produto", Description = "Nome do produto a ser pedido", Required = true },
                new() { Name = "quantidade", Description = "Quantidade do produto", Required = false }
            }
        },
        new()
        {
            Name = "cancelar_pedido",
            Description = "Cancela um pedido existente e processa reembolso automaticamente",
            Parameters = new()
            {
                new() { Name = "pedido_id", Description = "ID do pedido a ser cancelado", Required = true },
                new() { Name = "motivo", Description = "Motivo do cancelamento", Required = false }
            }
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
                state.Set("skill_summary", "Não foi possível processar sua solicitação de pedido.");
                state.Set("agent_success", false);
                return state;
            }

            var result = await skill.ExecuteAsync(state, action, parameters);
            ApplyResult(state, result);
            return state;
        }

        private void ApplyResult(GraphState state, SkillExecutionResult result)
        {
            if (result.NeedsUserInput)
            {
                Log($"Informação necessária: {result.UserQuestion}");
                state.Set("needs_user_input", true);
                state.Set("missing_param", result.MissingParam);
                state.Set("missing_param_question", result.UserQuestion);
                return;
            }

            state.Set("skill_summary", result.Summary);
            state.Set("agent_success", result.Success);

            foreach (var kvp in result.OutputData)
                state.Set(kvp.Key, kvp.Value);

            if (result.RequiresFollowUp)
            {
                Log($"Follow-up necessário: {result.FollowUpAgent}/{result.FollowUpAction}");
                state.Set("has_follow_up", true);
                state.Set("target_agent", result.FollowUpAgent);
                state.Set("target_action", result.FollowUpAction);

                var currentParams = state.Get<Dictionary<string, string>>("extracted_params", new());
                foreach (var kvp in result.FollowUpParams)
                    currentParams[kvp.Key] = kvp.Value;
                state.Set("extracted_params", currentParams);

                var accumulated = state.Get<List<string>>("accumulated_results", new List<string>());
                accumulated.Add(result.Summary);
                state.Set("accumulated_results", accumulated);
            }

            Log($"Resultado: {(result.Success ? "OK" : "FALHA")} - {result.Summary}");
        }
    }
}
