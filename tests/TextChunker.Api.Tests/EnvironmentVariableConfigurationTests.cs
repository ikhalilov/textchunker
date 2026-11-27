using System.Net;
using System.Text.Json;

namespace TextChunker.Api.Tests;

/// <summary>Tests for configuration read from TEXTCHUNKER_* environment variables.</summary>
public sealed class EnvironmentVariableConfigurationTests
{
    [Fact]
    public async Task EnvVarOverridesJsonDocsEnabled()
    {
        await using ApiServer server = await ApiServer.StartAsync(
            new Dictionary<string, string> { ["TEXTCHUNKER_APIDOCS__ENABLED"] = "false" });

        using HttpResponseMessage scalar = await server.Client.GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.NotFound, scalar.StatusCode);
    }

    [Fact]
    public async Task EnvVarOverridesJsonMaxTextChars()
    {
        await using ApiServer server = await ApiServer.StartAsync(
            new Dictionary<string, string> { ["TEXTCHUNKER_CHUNKING__MAXTEXTCHARS"] = "10" });

        using HttpResponseMessage response = await server.Client.PostAsJsonAsync(
            "/api/v1/chunk", new { text = new string('a', 11) });

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task EnvVarTitleIsApplied()
    {
        await using ApiServer server = await ApiServer.StartAsync(
            new Dictionary<string, string> { ["TEXTCHUNKER_APIDOCS__TITLE"] = "Custom Title" });

        using HttpResponseMessage response = await server.Client.GetAsync("/openapi/v1.json");
        JsonElement document = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

        Assert.Equal("Custom Title", document.GetProperty("info").GetProperty("title").GetString());
    }
}
