using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Tools;

namespace MultiAgentGraph.Skills
{
    public class PedidoSkill : SkillBase
    {
        public override string Name => "pedido_skill";
        public override string Description => "Gerencia todo o fluxo de pedidos: criar, consultar e cancelar";
        public override List<string> SupportedActions => new() { "criar_pedido", "consultar_pedido", "cancelar_pedido" };

        public PedidoSkill(ToolRegistry tools, ILlmClient llm, IEventEmitter emitter, RetryPolicy retry = null)
            : base(tools, llm, emitter, retry) { }

        public override async Task<SkillExecutionResult> ExecuteAsync(GraphState state, string action, Dictionary<string, string> parameters)
        {
            return action switch
            {
                "consultar_pedido" => await ConsultarPedidoFlow(state, parameters),
                "criar_pedido" => await CriarPedidoFlow(state, parameters),
                "cancelar_pedido" => await CancelarPedidoFlow(state, parameters),
                _ => SkillExecutionResult.Fail($"Ação '{action}' não suportada pelo PedidoSkill.")
            };
        }

        private async Task<SkillExecutionResult> ConsultarPedidoFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var check = CheckRequiredParam(parameters, "pedido_id", "Qual o número do pedido que deseja consultar?");
            if (check != null) return check;

            Log($"Buscando pedido {parameters["pedido_id"]}...");
            var result = await CallToolAsync("buscar_pedido", parameters);

            if (!result.Success)
                return SkillExecutionResult.Fail(result.Message);

            return SkillExecutionResult.Done(
                $"Pedido {parameters["pedido_id"]} encontrado.",
                new List<ToolResult> { result },
                result.Data
            );
        }

        private async Task<SkillExecutionResult> CriarPedidoFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var check = CheckRequiredParam(parameters, "produto", "Qual produto deseja pedir?");
            if (check != null) return check;

            if (!parameters.ContainsKey("cliente_id"))
                parameters["cliente_id"] = state.Get<string>("cliente_id", "CLI-001");

            Log($"Criando pedido para '{parameters["produto"]}'...");
            var result = await CallToolAsync("criar_pedido", parameters);

            if (!result.Success)
                return SkillExecutionResult.Fail(result.Message);

            return SkillExecutionResult.Done(
                $"Pedido criado com sucesso!",
                new List<ToolResult> { result },
                result.Data
            );
        }

        private async Task<SkillExecutionResult> CancelarPedidoFlow(GraphState state, Dictionary<string, string> parameters)
        {
            var check = CheckRequiredParam(parameters, "pedido_id", "Qual o número do pedido que deseja cancelar?");
            if (check != null) return check;

            Log($"Buscando pedido {parameters["pedido_id"]} antes de cancelar...");
            var busca = await CallToolAsync("buscar_pedido", parameters);

            if (!busca.Success)
                return SkillExecutionResult.Fail($"Pedido {parameters["pedido_id"]} não encontrado.");

            Log($"Cancelando pedido {parameters["pedido_id"]}...");
            var cancelamento = await CallToolAsync("cancelar_pedido", parameters);

            if (!cancelamento.Success)
                return SkillExecutionResult.Fail(cancelamento.Message);

            var valorReembolso = busca.Data.ContainsKey("valor_total") ? busca.Data["valor_total"].ToString() : "0";

            Log($"Pedido cancelado. Reembolso de R$ {valorReembolso} será processado.");

            return SkillExecutionResult.WithFollowUp(
                $"Pedido {parameters["pedido_id"]} cancelado. Reembolso de R$ {valorReembolso} será processado.",
                new List<ToolResult> { busca, cancelamento },
                "financeiro_agent",
                "processar_pagamento",
                new Dictionary<string, string>
                {
                    ["valor"] = valorReembolso,
                    ["metodo"] = "Reembolso",
                    ["referencia_pedido"] = parameters["pedido_id"]
                }
            );
        }
    }
}
