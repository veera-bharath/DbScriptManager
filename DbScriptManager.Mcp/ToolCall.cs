using DbScriptManager.Domain.Exception;
using ModelContextProtocol;

namespace DbScriptManager.Mcp;

/// <summary>
/// Runs a tool's work and turns domain errors (not found, completed release, stale version, invalid input)
/// into <see cref="McpException"/>s, whose message the MCP client shows to the LLM so it can correct itself.
/// Other exceptions stay hidden behind the SDK's generic error.
/// </summary>
internal static class ToolCall
{
    public static async Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        try
        {
            return await work();
        }
        catch (DomainBadRequestsException error) when (error.Errors.Count > 0)
        {
            var details = error.Errors.SelectMany(field => field.Value.Select(message => $"{field.Key}: {message}"));
            throw new McpException($"{error.Message} {string.Join(" ", details)}");
        }
        catch (DomainException error)
        {
            throw new McpException(error.Message);
        }
    }

    public static Task<string> RunAsync(Func<Task> work, string doneMessage) =>
        RunAsync(async () =>
        {
            await work();
            return doneMessage;
        });
}
