using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Skills
{
    public class FinanceiroSkill : SkillBase
    {
        public override string Name => "financeiro_skill";
        public override string Description => "Gerencia fluxos financeiros: saldo, gastos e pagamentos";
        public override List<string> SupportedActions => new() { "consultar_saldo", "consultar_gastos", "processar_pagamento" };

        public FinanceiroSkill(ToolRegistry tools, ILlmClient llm, IEventEmitter emitter, RetryPolicy retry = null)
            : base(tools, llm, emitter, retry) { }

        public override async Task<SkillExecutionResult> ExecuteAsync(GraphState state, string action, Dictionary<string, string> parameters)
        {
            return action switch
            {
                "consultar_saldo" => await ConsultarSaldoFlow(state, parameters),
                "consultar_gastos" => await ConsultarGastosFlow(state, parameters),
                "processar_pagamento" => await ProcessarPagamentoFlow(state, parameters),
                _ => SkillExecutionResult.Fail($"Ação '{action}' não suportada pelo FinanceiroSkill.")
            };
        }

        private async Task<SkillExecutionResult> ConsultarSaldoFlow(GraphState state, Dictionary<string, string> parameters)
        {
            if (!parameters.ContainsKey("cliente_id"))
                parameters["cliente_id"] = state.Get<string>("cliente_id", "CLI-001");

            Log($"Consultando saldo do cliente {parameters["cliente_id"]}...");
            var result = await CallToolAsync("consultar_saldo", parameters);

            return result.Success
                ? SkillExecutionResult.Done("Saldo consultado.", new List<ToolResult> { result }, result.Data)
                : SkillExecutionResult.Fail(result.Message);
        }

        private async Task<SkillExecutionResult> ConsultarGastosFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var check = CheckRequiredParam(parameters, "pedido_id", "Qual o número do pedido para consultar os gastos?");
            if (check != null) return check;

            Log($"Consultando gastos do pedido {parameters["pedido_id"]}...");
            var result = await CallToolAsync("consultar_gastos", parameters);

            return result.Success
                ? SkillExecutionResult.Done($"Gastos do pedido {parameters["pedido_id"]}.", new List<ToolResult> { result }, result.Data)
                : SkillExecutionResult.Fail(result.Message);
        }

        private async Task<SkillExecutionResult> ProcessarPagamentoFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var check = CheckRequiredParam(parameters, "valor", "Qual o valor do pagamento?");
            if (check != null) return check;

            if (!parameters.ContainsKey("metodo"))
                parameters["metodo"] = "PIX";

            Log($"Processando pagamento de R$ {parameters["valor"]} via {parameters["metodo"]}...");
            var result = await CallToolAsync("processar_pagamento", parameters);

            return result.Success
                ? SkillExecutionResult.Done(result.Message, new List<ToolResult> { result }, result.Data)
                : SkillExecutionResult.Fail(result.Message);
        }
    }

}
