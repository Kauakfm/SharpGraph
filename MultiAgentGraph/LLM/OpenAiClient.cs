using System.Net.Http.Headers;
using System.Text.Json;
using System.Text;

namespace MultiAgentGraph.LLM
{
    public class OpenAiClient : ILlmClient
    {
        private readonly HttpClient _http;
        private readonly string _model;
        private readonly string _endpoint;

        public OpenAiClient(string apiKey, string model = "gpt-4o-mini", string endpoint = "https://api.openai.com/v1/chat/completions")
        {
            _http = new HttpClient();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            _model = model;
            _endpoint = endpoint;
        }

        public async Task<string> CompleteAsync(List<LlmMessage> messages)
        {
            var body = new Dictionary<string, object>
            {
                ["model"] = _model,
                ["messages"] = messages.Select(m => new Dictionary<string, string> { ["role"] = m.Role, ["content"] = m.Content }).ToList(),
                ["temperature"] = 0.1
            };

            var response = await PostAsync(body);
            using var doc = JsonDocument.Parse(response);
            return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        }

        public async Task<LlmToolCallResult> CompleteWithToolsAsync(List<LlmMessage> messages, List<LlmFunctionDefinition> tools)
        {
            var body = new Dictionary<string, object>
            {
                ["model"] = _model,
                ["messages"] = messages.Select(m => new Dictionary<string, string> { ["role"] = m.Role, ["content"] = m.Content }).ToList(),
                ["temperature"] = 0.1,
                ["tools"] = tools.Select(t => t.ToOpenAiTool()).ToList(),
                ["tool_choice"] = "auto"
            };

            var response = await PostAsync(body);
            using var doc = JsonDocument.Parse(response);
            var message = doc.RootElement.GetProperty("choices")[0].GetProperty("message");

            var result = new LlmToolCallResult();

            if (message.TryGetProperty("content", out var contentProp) && contentProp.ValueKind != JsonValueKind.Null)
                result.Content = contentProp.GetString();

            if (message.TryGetProperty("tool_calls", out var toolCalls))
            {
                foreach (var tc in toolCalls.EnumerateArray())
                {
                    var function = tc.GetProperty("function");
                    var argsJson = function.GetProperty("arguments").GetString();
                    var args = new Dictionary<string, string>();

                    if (!string.IsNullOrEmpty(argsJson))
                    {
                        using var argsDoc = JsonDocument.Parse(argsJson);
                        foreach (var prop in argsDoc.RootElement.EnumerateObject())
                            args[prop.Name] = prop.Value.ToString();
                    }

                    result.ToolCalls.Add(new LlmToolCall
                    {
                        Id = tc.GetProperty("id").GetString(),
                        FunctionName = function.GetProperty("name").GetString(),
                        Arguments = args
                    });
                }
            }

            return result;
        }

        public async Task<string> GenerateResponseAsync(string context, List<string> results)
        {
            var prompt = $"Contexto: {context}\n\nResultados:\n{string.Join("\n", results.Select((r, i) => $"{i + 1}. {r}"))}";
            var messages = new List<LlmMessage>
        {
            LlmMessage.System("Você é um assistente de atendimento ao cliente. Gere uma resposta clara e natural em português. Seja conciso mas informativo."),
            LlmMessage.User(prompt)
        };
            return await CompleteAsync(messages);
        }

        private async Task<string> PostAsync(Dictionary<string, object> body)
        {
            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _http.PostAsync(_endpoint, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"OpenAI API error ({response.StatusCode}): {responseBody}");

            return responseBody;
        }
    }
}
