using System.Text.Json;
using ModelContextProtocol.Protocol.Types;
using ModelContextProtocol.Server;
using ToolAPI.Models;

namespace ToolAPI.Services;

public class CallToolHandler
{
    private readonly IToolRegistry _toolRegistry;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CallToolHandler> _logger;

    public CallToolHandler(IToolRegistry toolRegistry, IHttpClientFactory httpClientFactory, ILogger<CallToolHandler> logger)
    {
        _toolRegistry = toolRegistry;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async ValueTask<ModelContextProtocol.Protocol.Types.CallToolResponse> Handler(
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken)
    {
        var toolName = context.Params?.Name;
        if (string.IsNullOrEmpty(toolName))
            return ErrorResponse("Tool name is required.");

        if (!_toolRegistry.TryGet(toolName, out var tool) || tool is null)
        {
            _logger.LogWarning("Tool '{ToolName}' not found in registry.", toolName);
            return ErrorResponse($"Tool '{toolName}' not found.");
        }

        _logger.LogInformation("Calling tool '{ToolName}' at {EndpointUrl}", tool.Name, tool.EndpointUrl);

        try
        {
            var responseContent = await InvokeToolAsync(tool, context.Params?.Arguments, cancellationToken);
            var text = JsonSerializer.Serialize(responseContent);
            return new ModelContextProtocol.Protocol.Types.CallToolResponse
            {
                IsError = false,
                Content = [new Content { Type = "text", Text = text }]
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed for tool '{ToolName}'.", tool.Name);
            return ErrorResponse($"HTTP request failed: {ex.Message}");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Request timed out for tool '{ToolName}'.", tool.Name);
            return ErrorResponse("Request timed out.");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse response for tool '{ToolName}'.", tool.Name);
            return ErrorResponse($"Invalid JSON response from tool endpoint: {ex.Message}");
        }
    }

    public async Task<JsonElement> InvokeToolAsync(
        ToolDefinition tool,
        IReadOnlyDictionary<string, JsonElement>? inputs,
        CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient("ToolClient");

        if (tool.EndpointUrl.Contains('{'))
            return await GetWithPlaceholdersAsync(httpClient, tool, inputs, cancellationToken);

        if (IsEmptyInputSchema(tool.InputSchema))
            return await GetAsync(httpClient, tool.EndpointUrl, cancellationToken);

        return await PostAsync(httpClient, tool.EndpointUrl, inputs, cancellationToken);
    }

    private async Task<JsonElement> GetWithPlaceholdersAsync(
        HttpClient httpClient,
        ToolDefinition tool,
        IReadOnlyDictionary<string, JsonElement>? inputs,
        CancellationToken cancellationToken)
    {
        var (url, queryParams) = BuildUrlWithSubstitutions(tool.EndpointUrl, tool.InputSchema, inputs);

        if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            throw new InvalidOperationException($"Invalid URL after placeholder substitution: {url}");

        if (queryParams.Count > 0)
        {
            var qs = string.Join("&", queryParams.Select(kvp =>
                $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));
            url += url.Contains('?') ? "&" : "?";
            url += qs;
        }

        return await GetAsync(httpClient, url, cancellationToken);
    }

    public static (string Url, Dictionary<string, string> QueryParams) BuildUrlWithSubstitutions(
        string endpointUrl,
        JsonElement inputSchema,
        IReadOnlyDictionary<string, JsonElement>? inputs)
    {
        var url = endpointUrl;
        var queryParams = new Dictionary<string, string>(StringComparer.Ordinal);

        if (inputs is null || !inputSchema.TryGetProperty("properties", out var properties))
            return (url, queryParams);

        foreach (var prop in properties.EnumerateObject())
        {
            if (!inputs.TryGetValue(prop.Name, out var inputValue))
                continue;

            var value = ExtractStringValue(inputValue);
            var placeholder = $"{{{prop.Name}}}";

            if (url.Contains(placeholder))
                url = url.Replace(placeholder, Uri.EscapeDataString(value));
            else
                queryParams[prop.Name] = value;
        }

        return (url, queryParams);
    }

    private static async Task<JsonElement> GetAsync(HttpClient httpClient, string url, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken) ?? default;
    }

    private static async Task<JsonElement> PostAsync(
        HttpClient httpClient,
        string url,
        IReadOnlyDictionary<string, JsonElement>? body,
        CancellationToken cancellationToken)
    {
        var response = await httpClient.PostAsJsonAsync(url, body, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken) ?? default;
    }

    public static bool IsEmptyInputSchema(JsonElement inputSchema) =>
        !inputSchema.TryGetProperty("properties", out var props) ||
        !props.EnumerateObject().Any();

    public static string ExtractStringValue(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? string.Empty,
        JsonValueKind.Number => element.GetDouble().ToString(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => element.ToString()
    };

    private static ModelContextProtocol.Protocol.Types.CallToolResponse ErrorResponse(string message) =>
        new()
        {
            IsError = true,
            Content = [new Content { Type = "text", Text = JsonSerializer.Serialize(new { error = message }) }]
        };
}
