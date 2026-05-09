using MultiAgentGraph.Agents;
using MultiAgentGraph.Events;
using MultiAgentGraph.LLM;
using MultiAgentGraph.Memory;
using MultiAgentGraph.Service;
using MultiAgentGraph.Sessions;
using MultiAgentGraph.Tools.Financeiro;
using MultiAgentGraph.Tools.Pedido;
using MultiAgentGraph.Tools.Usuario;
using MultiAgentGraph.Tools;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var apiKey = builder.Configuration["OpenAI:ApiKey"]
    ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

if (string.IsNullOrEmpty(apiKey))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("OPENAI_API_KEY não configurada.");
    Console.ResetColor();
    Console.WriteLine("Configure via env var ou appsettings.json (OpenAI:ApiKey)");
    return;
}

var model = builder.Configuration["OpenAI:Model"]
    ?? Environment.GetEnvironmentVariable("OPENAI_MODEL")
    ?? "gpt-4o-mini";

var endpoint = builder.Configuration["OpenAI:Endpoint"]
    ?? Environment.GetEnvironmentVariable("OPENAI_ENDPOINT")
    ?? "https://api.openai.com/v1/chat/completions";

builder.Services.AddSingleton<ILlmClient>(new OpenAiClient(apiKey, model, endpoint));

builder.Services.AddSingleton<ToolRegistry>(_ =>
    new ToolRegistry()
        .Register(new BuscarPedidoTool())
        .Register(new CriarPedidoTool())
        .Register(new CancelarPedidoTool())
        .Register(new ConsultarSaldoTool())
        .Register(new ConsultarGastosTool())
        .Register(new ProcessarPagamentoTool())
        .Register(new BuscarUsuarioTool())
        .Register(new AtualizarCadastroTool())
        .Register(new ResetarSenhaTool()));

builder.Services.AddSingleton<AgentRegistry>(sp =>
{
    var llm = sp.GetRequiredService<ILlmClient>();
    var tools = sp.GetRequiredService<ToolRegistry>();
    var noop = new NoOpEventEmitter();
    var memory = new SharedMemory();

    return new AgentRegistry()
        .Register(new PedidoAgent(llm, memory, tools, noop))
        .Register(new FinanceiroAgent(llm, memory, tools, noop))
        .Register(new UsuarioAgent(llm, memory, tools, noop));
});

builder.Services.AddSingleton<SessionManager>();
builder.Services.AddScoped<IChatService, ChatService>();


// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.UseAuthorization();

app.MapControllers();

app.Run();
