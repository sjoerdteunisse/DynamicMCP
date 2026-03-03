using System.Text.Json;
using ToolAPI.Services;

namespace ToolAPI.Tests.Unit;

public class CallToolHandlerTests
{
    // --- ExtractStringValue ---

    [Fact]
    public void ExtractStringValue_String_ReturnsStringContent()
    {
        var el = JsonDocument.Parse("\"hello\"").RootElement;
        Assert.Equal("hello", CallToolHandler.ExtractStringValue(el));
    }

    [Fact]
    public void ExtractStringValue_Number_ReturnsDoubleString()
    {
        var el = JsonDocument.Parse("52.5").RootElement;
        Assert.Equal("52.5", CallToolHandler.ExtractStringValue(el));
    }

    [Fact]
    public void ExtractStringValue_True_ReturnsTrueString()
    {
        var el = JsonDocument.Parse("true").RootElement;
        Assert.Equal("true", CallToolHandler.ExtractStringValue(el));
    }

    [Fact]
    public void ExtractStringValue_False_ReturnsFalseString()
    {
        var el = JsonDocument.Parse("false").RootElement;
        Assert.Equal("false", CallToolHandler.ExtractStringValue(el));
    }

    // --- IsEmptyInputSchema ---

    [Fact]
    public void IsEmptyInputSchema_EmptyProperties_ReturnsTrue()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{}}").RootElement;
        Assert.True(CallToolHandler.IsEmptyInputSchema(schema));
    }

    [Fact]
    public void IsEmptyInputSchema_WithProperties_ReturnsFalse()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"lat\":{\"type\":\"number\"}}}").RootElement;
        Assert.False(CallToolHandler.IsEmptyInputSchema(schema));
    }

    [Fact]
    public void IsEmptyInputSchema_MissingPropertiesKey_ReturnsTrue()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\"}").RootElement;
        Assert.True(CallToolHandler.IsEmptyInputSchema(schema));
    }

    // --- BuildUrlWithSubstitutions ---

    [Fact]
    public void BuildUrlWithSubstitutions_ReplacesPlaceholderInUrl()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"latitude\":{\"type\":\"number\"}}}").RootElement;
        var inputs = new Dictionary<string, JsonElement>
        {
            ["latitude"] = JsonDocument.Parse("52.52").RootElement
        };

        var (url, queryParams) = CallToolHandler.BuildUrlWithSubstitutions(
            "https://api.example.com/forecast?lat={latitude}", schema, inputs);

        Assert.Equal("https://api.example.com/forecast?lat=52.52", url);
        Assert.Empty(queryParams);
    }

    [Fact]
    public void BuildUrlWithSubstitutions_UnmatchedParamBecomesQueryString()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"units\":{\"type\":\"string\"}}}").RootElement;
        var inputs = new Dictionary<string, JsonElement>
        {
            ["units"] = JsonDocument.Parse("\"celsius\"").RootElement
        };

        var (url, queryParams) = CallToolHandler.BuildUrlWithSubstitutions(
            "https://api.example.com/forecast?lat=52", schema, inputs);

        Assert.Equal("https://api.example.com/forecast?lat=52", url);
        Assert.Equal("celsius", queryParams["units"]);
    }

    [Fact]
    public void BuildUrlWithSubstitutions_NullInputs_ReturnsOriginalUrl()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"lat\":{\"type\":\"number\"}}}").RootElement;

        var (url, queryParams) = CallToolHandler.BuildUrlWithSubstitutions(
            "https://api.example.com/data?lat={lat}", schema, null);

        Assert.Equal("https://api.example.com/data?lat={lat}", url);
        Assert.Empty(queryParams);
    }

    [Fact]
    public void BuildUrlWithSubstitutions_SpecialCharsAreEncoded()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"city\":{\"type\":\"string\"}}}").RootElement;
        var inputs = new Dictionary<string, JsonElement>
        {
            ["city"] = JsonDocument.Parse("\"New York\"").RootElement
        };

        var (url, _) = CallToolHandler.BuildUrlWithSubstitutions(
            "https://api.example.com/weather/{city}", schema, inputs);

        Assert.Equal("https://api.example.com/weather/New%20York", url);
    }

    [Fact]
    public void BuildUrlWithSubstitutions_MultipleParams_AllSubstituted()
    {
        var schema = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"lat\":{\"type\":\"number\"},\"lon\":{\"type\":\"number\"}}}").RootElement;
        var inputs = new Dictionary<string, JsonElement>
        {
            ["lat"] = JsonDocument.Parse("52.52").RootElement,
            ["lon"] = JsonDocument.Parse("13.41").RootElement
        };

        var (url, queryParams) = CallToolHandler.BuildUrlWithSubstitutions(
            "https://api.example.com/forecast?lat={lat}&lon={lon}", schema, inputs);

        Assert.Equal("https://api.example.com/forecast?lat=52.52&lon=13.41", url);
        Assert.Empty(queryParams);
    }
}
