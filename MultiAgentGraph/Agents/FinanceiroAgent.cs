using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Skills;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Agents
{
    public class FinanceiroAgent : BaseAgent
    {
        public FinanceiroAgent(ILlmClient llm, SharedMemory memory, ToolRegistry tools, IEventEmitter emitter, RetryPolicy retry = null)
            : base("financeiro_agent", "Agente financeiro", llm, memory, emitter, retry)
        {
            Skills.Add(new FinanceiroSkill(tools, llm, emitter, retry));
        }

        public override List<ActionDescriptor> GetActionDescriptors() => new()
    {
        new()
        {
            Name = "consultar_saldo",
            Description = "Consulta o saldo disponível da conta do cliente",
            Parameters = new()
        },
        new()
        {
            Name = "consultar_gastos",
            Description = "Consulta os gastos e detalhes financeiros de um pedido específico",
            Parameters = new()
            {
                new() { Name = "pedido_id", Description = "ID do pedido para consultar gastos", Required = true }
            }
        },
        new()
        {
            Name = "processar_pagamento",
            Description = "Processa um pagamento ou reembolso",
            Parameters = new()
            {
                new() { Name = "valor", Description = "Valor do pagamento em reais", Required = true },
                new() { Name = "metodo", Description = "Método de pagamento (PIX, cartão, boleto)", Required = false }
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
                state.Set("skill_summary", "Não foi possível processar sua solicitação financeira.");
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
