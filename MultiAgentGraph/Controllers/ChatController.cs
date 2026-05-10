using Microsoft.AspNetCore.Mvc;
using MultiAgentGraph.Events;
using MultiAgentGraph.Models;
using MultiAgentGraph.Service;
using System.Text.Json;
using System.Threading.Channels;

namespace MultiAgentGraph.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
        }

        [HttpPost("stream")]
        public async Task Stream([FromBody] ChatRequest request, CancellationToken ct)
        {
            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["X-Accel-Buffering"] = "no";

            var channel = Channel.CreateUnbounded<AgentEvent>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

            _ = Task.Run(() => _chatService.ProcessAsync(request, channel.Writer, ct), ct);

            await foreach (var evt in channel.Reader.ReadAllAsync(ct))
            {
                var data = JsonSerializer.Serialize(evt, JsonOptions);
                await Response.WriteAsync($"event: {evt.Type}\ndata: {data}\n\n", ct);
                await Response.Body.FlushAsync(ct);
            }
        }
    }
}
