namespace MultiAgentGraph.LLM
{
    public class ActionDescriptor
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public List<ParameterDescriptor> Parameters { get; set; } = new();
    }

    public class ParameterDescriptor
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Type { get; set; } = "string";
        public bool Required { get; set; }
    }

    public class LlmFunctionDefinition
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Dictionary<string, object> Parameters { get; set; }

        public static LlmFunctionDefinition FromAction(ActionDescriptor action)
        {
            var properties = new Dictionary<string, object>();
            var required = new List<string>();

            foreach (var param in action.Parameters)
            {
                properties[param.Name] = new Dictionary<string, string>
                {
                    ["type"] = param.Type,
                    ["description"] = param.Description
                };
                if (param.Required)
                    required.Add(param.Name);
            }

            return new LlmFunctionDefinition
            {
                Name = action.Name,
                Description = action.Description,
                Parameters = new Dictionary<string, object>
                {
                    ["type"] = "object",
                    ["properties"] = properties,
                    ["required"] = required
                }
            };
        }

        public Dictionary<string, object> ToOpenAiTool() => new()
        {
            ["type"] = "function",
            ["function"] = new Dictionary<string, object>
            {
                ["name"] = Name,
                ["description"] = Description,
                ["parameters"] = Parameters
            }
        };
    }

    public class LlmToolCallResult
    {
        public List<LlmToolCall> ToolCalls { get; set; } = new();
        public string Content { get; set; }
        public bool HasToolCalls => ToolCalls.Count > 0;
    }

    public class LlmToolCall
    {
        public string Id { get; set; }
        public string FunctionName { get; set; }
        public Dictionary<string, string> Arguments { get; set; } = new();
    }

}
