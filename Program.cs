using Microsoft.OpenApi.Models;
using ToolAPI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Tool registry - thread-safe, singleton lifetime
builder.Services.AddSingleton<IToolRegistry, ToolRegistry>();
builder.Services.AddSingleton<CallToolHandler>();

// Typed HTTP client with a default 30-second timeout
builder.Services.AddHttpClient("ToolClient", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DynamicMCP",
        Version = "v1",
        Description = "Register external APIs as MCP tools at runtime and expose them to any MCP client."
    });
});

builder.Services.AddHealthChecks();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithListToolsHandler((context, cancellationToken) =>
    {
        var registry = context.Services.GetRequiredService<IToolRegistry>();
        var tools = registry.GetAll().Select(t => new ModelContextProtocol.Protocol.Types.Tool
        {
            Name = t.Name,
            Description = t.Description,
            InputSchema = t.InputSchema,
            Annotations = t.Annotations
        }).ToList();
        return ValueTask.FromResult(new ModelContextProtocol.Protocol.Types.ListToolsResult { Tools = tools });
    })
    .WithCallToolHandler((context, cancellationToken) =>
        context.Services.GetRequiredService<CallToolHandler>().Handler(context, cancellationToken));

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapMcp();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DynamicMCP v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseRouting();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Exposed for WebApplicationFactory in integration tests
public partial class Program { }
