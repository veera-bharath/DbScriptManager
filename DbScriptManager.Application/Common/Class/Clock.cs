namespace DbScriptManager.Application.Common.Class;

internal static class Clock
{
    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;
}
