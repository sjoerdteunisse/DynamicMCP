using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ToolAPI.Models;

namespace ToolAPI.Tests.Integration;

public class ToolControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ToolControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    private static AddToolRequest WeatherTool(string name = "weather_berlin") => new()
    {
        Name = name,
        Description = "Berlin weather",
        InputSchemaJson = "{\"type\":\"object\",\"properties\":{}}",
        EndpointUrl = "https://api.open-meteo.com/v1/forecast?latitude=52.52&longitude=13.41"
    };

    // --- POST /api/tool ---

    [Fact]
    public async Task PostTool_ValidRequest_Returns200()
    {
        var response = await _client.PostAsJsonAsync("/api/tool", WeatherTool("post_valid"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PostTool_MissingName_Returns400()
    {
        var request = WeatherTool();
        request.Name = "";

        var response = await _client.PostAsJsonAsync("/api/tool", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTool_MissingEndpointUrl_Returns400()
    {
        var request = WeatherTool();
        request.EndpointUrl = "";

        var response = await _client.PostAsJsonAsync("/api/tool", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTool_InvalidUrl_Returns400()
    {
        var request = WeatherTool();
        request.EndpointUrl = "not-a-valid-url";

        var response = await _client.PostAsJsonAsync("/api/tool", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTool_InvalidInputSchemaJson_Returns400()
    {
        var request = WeatherTool();
        request.InputSchemaJson = "this is not json";

        var response = await _client.PostAsJsonAsync("/api/tool", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTool_DuplicateName_Returns409()
    {
        var name = $"dup_{Guid.NewGuid():N}";
        await _client.PostAsJsonAsync("/api/tool", WeatherTool(name));

        var response = await _client.PostAsJsonAsync("/api/tool", WeatherTool(name));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // --- GET /api/tool ---

    [Fact]
    public async Task GetTools_ReturnsOkWithList()
    {
        var response = await _client.GetAsync("/api/tool");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tools = await response.Content.ReadFromJsonAsync<List<JsonElement>>();
        Assert.NotNull(tools);
    }

    [Fact]
    public async Task GetTools_AfterRegister_ContainsNewTool()
    {
        var name = $"list_{Guid.NewGuid():N}";
        await _client.PostAsJsonAsync("/api/tool", WeatherTool(name));

        var response = await _client.GetAsync("/api/tool");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(name, body);
    }

    // --- DELETE /api/tool/{name} ---

    [Fact]
    public async Task DeleteTool_ExistingTool_Returns200()
    {
        var name = $"del_{Guid.NewGuid():N}";
        await _client.PostAsJsonAsync("/api/tool", WeatherTool(name));

        var response = await _client.DeleteAsync($"/api/tool/{name}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTool_NonExistentTool_Returns404()
    {
        var response = await _client.DeleteAsync("/api/tool/does_not_exist");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTool_ToolNoLongerListedAfterDeletion()
    {
        var name = $"gone_{Guid.NewGuid():N}";
        await _client.PostAsJsonAsync("/api/tool", WeatherTool(name));
        await _client.DeleteAsync($"/api/tool/{name}");

        var response = await _client.GetAsync("/api/tool");
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(name, body);
    }

    // --- Health check ---

    [Fact]
    public async Task HealthCheck_Returns200()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
