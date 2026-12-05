using System.Text.Json;
using DbScriptManager.SharedKernel.Model.Response;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace DbScriptManager.Api.IntegrationTests.Infrastructure;

/// <summary>Connects to the API's /mcp endpoint the way Claude Code would: HTTP with an X-Api-Key header.</summary>
internal static class McpTestClient
{
    public static async Task<string> CreateApiKeyAsync(HttpClient signedInClient, string name = "tests") =>
        (await signedInClient.CallAsync<CreatedApiKeyResponse>("/v1/ApiKeys/CreateApiKey", new { name })).Key;

    public static Task<McpClient> ConnectAsync(ApiFactory factory, string apiKey)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri("https://localhost/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = apiKey }
            },
            factory.CreateHttpsClient(),
            loggerFactory: null,
            ownsHttpClient: true);
        return McpClient.CreateAsync(transport);
    }

    public static async Task<T> CallAsync<T>(this McpClient client, string tool, object arguments)
    {
        var result = await client.CallToolAsync(tool, ToDictionary(arguments));
        if (result.IsError == true)
        {
            throw new InvalidOperationException($"{tool} failed: {TextOf(result)}");
        }

        return JsonSerializer.Deserialize<T>(TextOf(result), HttpClientExtensions.Json)!;
    }

    /// <summary>Calls a tool that is expected to fail and returns the error text the LLM would see.</summary>
    public static async Task<string> CallExpectingErrorAsync(this McpClient client, string tool, object arguments)
    {
        var result = await client.CallToolAsync(tool, ToDictionary(arguments));
        Assert.True(result.IsError, $"{tool} unexpectedly succeeded: {TextOf(result)}");
        return TextOf(result);
    }

    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    private static Dictionary<string, object?> ToDictionary(object arguments) =>
        JsonSerializer.Deserialize<Dictionary<string, object?>>(JsonSerializer.Serialize(arguments, HttpClientExtensions.Json))!;
}
