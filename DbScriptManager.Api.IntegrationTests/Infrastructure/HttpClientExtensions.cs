using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DbScriptManager.SharedKernel.Model.Response;

namespace DbScriptManager.Api.IntegrationTests.Infrastructure;

/// <summary>Every endpoint is a POST that answers with a ResponseModel envelope.</summary>
internal static class HttpClientExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object? body = null) =>
        client.PostAsJsonAsync(url, body ?? new { }, Json);

    /// <summary>Calls the endpoint and returns <c>output</c>, failing with status and body when it wasn't successful.</summary>
    public static async Task<T> CallAsync<T>(this HttpClient client, string url, object? body = null) =>
        await (await client.PostJsonAsync(url, body)).ReadOutputAsync<T>();

    public static async Task<T> ReadOutputAsync<T>(this HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"{(int)response.StatusCode} {response.RequestMessage?.RequestUri}: {text}");
        }

        var envelope = JsonSerializer.Deserialize<ResponseModel<T>>(text, Json)!;
        return envelope.Output!;
    }

    public static async Task<ResponseModel> ReadFailureAsync(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ResponseModel>(Json))!;
}
