using Microsoft.VisualBasic;
using MultiAgentGraph.Core;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Resilience;

namespace MultiAgentGraph.Agents
{
    public class OrchestratorAgent : BaseAgent
    {
        private readonly AgentRegistry _registry;

        private const string SystemPrompt =
            "Você é um assistente de atendimento ao cliente. " +
            "Analise o que o cliente deseja e chame as funções apropriadas. " +
            "Se o cliente quer múltiplas coisas, chame múltiplas funções. " +
            "Se precisar de mais informações para executar uma ação, pergunte ao cliente em texto.";

        public OrchestratorAgent(ILlmClient llm, SharedMemory memory, AgentRegistry registry, IEventEmitter emitter, RetryPolicy retry = null)
            : base("orchestrator", "Orquestra agentes via function calling", llm, memory, emitter, retry)
        {
            _registry = registry;
        }

        public override async Task<GraphState> ExecuteAsync(GraphState state)
        {
            var input = state.Get<string>("user_input", "");
            Log($"Analisando: \"{input}\"");

            var pendingAnswer = state.Get<string>("pending_user_answer", null);
            if (pendingAnswer != null)
            {
                HandlePendingAnswer(state, pendingAnswer);
                return state;
            }

            var messages = new List<LlmMessage>
        {
            LlmMessage.System(SystemPrompt),
            LlmMessage.User(input)
        };

            var result = await Llm.CompleteWithToolsAsync(messages, _registry.GetFunctionDefinitions());

            if (!result.HasToolCalls)
            {
                Log("Nenhuma função chamada pelo LLM.");
                state.Set("target_agent", "unknown");
                state.Set("response", result.Content ?? "Desculpe, não entendi sua solicitação. Como posso ajudar?");
                return state;
            }

            var primary = result.ToolCalls[0];
            var agentName = _registry.GetAgentForAction(primary.FunctionName);
            Log($"Function call: {primary.FunctionName} -> {agentName}");

            if (primary.Arguments.Count > 0)
                Log($"Parâmetros: {string.Join(", ", primary.Arguments.Select(p => $"{p.Key}={p.Value}"))}");

            state.Set("target_agent", agentName);
            state.Set("target_action", primary.FunctionName);
            state.Set("extracted_params", primary.Arguments);

            if (result.ToolCalls.Count > 1)
            {
                var queue = result.ToolCalls.Skip(1).Select(tc => new PendingIntent
                {
                    Agent = _registry.GetAgentForAction(tc.FunctionName),
                    Action = tc.FunctionName,
                    Params = tc.Arguments
                }).ToList();
                state.Set("intent_queue", queue);
                Log($"Funções adicionais na fila: {string.Join(", ", queue.Select(q => q.Action))}");
            }

            Memory.Set("last_intent", primary.FunctionName);
            Memory.Set("last_agent", agentName);

            return state;
        }

        private void HandlePendingAnswer(GraphState state, string answer)
        {
            var missingParam = state.Get<string>("missing_param", "");
            var extractedParams = state.Get<Dictionary<string, string>>("extracted_params", new());

            Log($"Resposta recebida para '{missingParam}': {answer}");

            extractedParams[missingParam] = answer;
            state.Set("extracted_params", extractedParams);
            state.Remove("pending_user_answer");
            state.Remove("needs_user_input");
            state.Remove("missing_param");
            state.Remove("missing_param_question");
        }

        public static string RouteAfterOrchestrator(GraphState state)
        {
            if (state.Get<bool>("needs_user_input", false))
                return "human_input";

            var target = state.Get<string>("target_agent", "");
            return string.IsNullOrEmpty(target) || target == "unknown" ? MultiAgentGraph.Core.Constants.END : target;
        }

        public static string RouteAfterAgent(GraphState state)
        {
            if (state.Get<bool>("needs_user_input", false))
                return "human_input";

            if (state.Get<bool>("has_follow_up", false))
            {
                state.Remove("has_follow_up");
                var agent = state.Get<string>("target_agent", "");
                return string.IsNullOrEmpty(agent) ? "response_builder" : agent;
            }

            var queue = state.Get<List<PendingIntent>>("intent_queue", null);
            if (queue != null && queue.Count > 0)
            {
                var next = queue[0];
                queue.RemoveAt(0);
                state.Set("intent_queue", queue);
                state.Set("target_agent", next.Agent);
                state.Set("target_action", next.Action);

                var currentParams = state.Get<Dictionary<string, string>>("extracted_params", new());
                foreach (var kvp in next.Params)
                    currentParams[kvp.Key] = kvp.Value;
                state.Set("extracted_params", currentParams);

                var prevSummary = state.Get<string>("skill_summary", "");
                if (!string.IsNullOrEmpty(prevSummary))
                {
                    var accumulated = state.Get<List<string>>("accumulated_results", new List<string>());
                    accumulated.Add(prevSummary);
                    state.Set("accumulated_results", accumulated);
                }

                return string.IsNullOrEmpty(next.Agent) ? "response_builder" : next.Agent;
            }

            return "response_builder";
        }

        public static string RouteAfterHumanInput(GraphState state)
        {
            if (state.Get<bool>("awaiting_input", false))
                return MultiAgentGraph.Core.Constants.END;

            var target = state.Get<string>("target_agent", "");
            return string.IsNullOrEmpty(target) ? "orchestrator" : target;
        }
    }

    public class PendingIntent
    {
        public string Agent { get; set; }
        public string Action { get; set; }
        public Dictionary<string, string> Params { get; set; } = new();
    }

}
