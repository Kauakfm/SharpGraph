using MultiAgentGraph.Agents;
using MultiAgentGraph.Checkpointing;
using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Models;
using MultiAgentGraph.Resilience;
using MultiAgentGraph.Sessions;
using MultiAgentGraph.Tools;
using System.Threading.Channels;

namespace MultiAgentGraph.Service
{
    public class ChatService : IChatService
    {
        private readonly ILlmClient _llm;
        private readonly ToolRegistry _toolRegistry;
        private readonly AgentRegistry _agentRegistry;
        private readonly SessionManager _sessions;
        private readonly RetryPolicy _retryPolicy;

        public ChatService(
            ILlmClient llm,
            ToolRegistry toolRegistry,
            AgentRegistry agentRegistry,
            SessionManager sessions)
        {
            _llm = llm;
            _toolRegistry = toolRegistry;
            _agentRegistry = agentRegistry;
            _sessions = sessions;
            _retryPolicy = new RetryPolicy(maxRetries: 3, initialDelayMs: 100);
        }

        public async Task ProcessAsync(ChatRequest request, ChannelWriter<AgentEvent> writer, CancellationToken ct)
        {
            var emitter = new ChannelEventEmitter(writer);

            try
            {
                var memory = new SharedMemory();
                var sessionId = request.SessionId ?? Guid.NewGuid().ToString("N")[..8];

                var pedidoAgent = new PedidoAgent(_llm, memory, _toolRegistry, emitter, _retryPolicy);
                var financeiroAgent = new FinanceiroAgent(_llm, memory, _toolRegistry, emitter, _retryPolicy);
                var usuarioAgent = new UsuarioAgent(_llm, memory, _toolRegistry, emitter, _retryPolicy);
                var orchestrator = new OrchestratorAgent(_llm, memory, _agentRegistry, emitter, _retryPolicy);

                var state = BuildState(request, sessionId, emitter);

                Func<GraphState, Task<GraphState>> humanInputNode = (s) =>
                {
                    var question = s.Get<string>("missing_param_question", "Preciso de mais informações:");
                    emitter.Emit("system", question, "needs_input");
                    _sessions.Save(sessionId, s);
                    s.Set("awaiting_input", true);
                    s.Set("needs_user_input", false);
                    return Task.FromResult(s);
                };

                var graph = new StateGraph()
                    .AddNode("orchestrator", orchestrator.ExecuteAsync)
                    .AddNode("pedido_agent", pedidoAgent.ExecuteAsync)
                    .AddNode("financeiro_agent", financeiroAgent.ExecuteAsync)
                    .AddNode("usuario_agent", usuarioAgent.ExecuteAsync)
                    .AddNode("human_input", humanInputNode)
                    .AddNode("response_builder", BuildResponse)
                    .SetEntryPoint("orchestrator")
                    .AddConditionalEdge("orchestrator", OrchestratorAgent.RouteAfterOrchestrator)
                    .AddConditionalEdge("pedido_agent", OrchestratorAgent.RouteAfterAgent)
                    .AddConditionalEdge("financeiro_agent", OrchestratorAgent.RouteAfterAgent)
                    .AddConditionalEdge("usuario_agent", OrchestratorAgent.RouteAfterAgent)
                    .AddConditionalEdge("human_input", OrchestratorAgent.RouteAfterHumanInput)
                    .SetFinishPoint("response_builder")
                    .Compile(new MemoryCheckpointer());

                var result = await graph.InvokeAsync(state);

                if (!string.IsNullOrEmpty(result.Error))
                {
                    emitter.Emit("system", result.Error, "error");
                }
                else if (result.Get<bool>("awaiting_input", false))
                {
                    emitter.Emit("system", sessionId, "session_id");
                }
                else
                {
                    var finalResponse = result.Get<string>("final_response", result.Get<string>("response", "Sem resposta."));
                    emitter.Emit("system", finalResponse, "response");

                    var path = string.Join(" -> ", result.ExecutionPath);
                    emitter.Emit("system", $"{path} ({result.Iterations} iterações)", "metadata");
                }
            }
            catch (Exception ex)
            {
                emitter.Emit("system", ex.Message, "error");
            }
            finally
            {
                writer.Complete();
            }
        }

        private GraphState BuildState(ChatRequest request, string sessionId, IEventEmitter emitter)
        {
            if (!string.IsNullOrEmpty(request.SessionId) && _sessions.HasSession(request.SessionId))
            {
                var state = _sessions.Restore(request.SessionId);
                state.Set("pending_user_answer", request.Message);
                state.Remove("awaiting_input");
                state.IsCompleted = false;
                emitter.Emit("system", $"Retomando sessão {sessionId}");
                return state;
            }

            var newState = new GraphState();
            newState.Set("user_input", request.Message);
            newState.Set("cliente_id", request.ClienteId);
            newState.Set("cliente_nome", request.ClienteNome);
            newState.Set("session_id", sessionId);
            return newState;
        }

        private static Task<GraphState> BuildResponse(GraphState state)
        {
            if (state.Has("response"))
            {
                state.Set("final_response", state.Get<string>("response", ""));
                return Task.FromResult(state);
            }

            var parts = new List<string>();

            var accumulated = state.Get<List<string>>("accumulated_results", null);
            if (accumulated != null)
                parts.AddRange(accumulated);

            var summary = state.Get<string>("skill_summary", "");
            if (!string.IsNullOrEmpty(summary))
                parts.Add(summary);

            var allData = state.GetAll();
            var displayKeys = new HashSet<string> { "pedido_id", "produto", "quantidade", "valor_total", "status",
            "data_criacao", "previsao_entrega", "saldo_disponivel", "saldo_bloqueado", "moeda",
            "subtotal", "frete", "desconto", "total", "metodo_pagamento", "parcelas",
            "transacao_id", "nome", "email", "telefone", "endereco", "status_conta",
            "data_cancelamento", "motivo", "reembolso_pendente", "data_pagamento", "metodo" };

            var details = allData.Where(kvp => displayKeys.Contains(kvp.Key)).ToList();
            if (details.Count > 0)
            {
                parts.Add("Detalhes:");
                foreach (var kvp in details)
                    parts.Add($"  {kvp.Key}: {kvp.Value}");
            }

            state.Set("final_response", string.Join("\n", parts));
            return Task.FromResult(state);
        }
    }
}
