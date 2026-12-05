using System.ComponentModel.DataAnnotations;

namespace DbScriptManager.Application.Configuration;

/// <summary>Token lifetimes, bound from configuration section "Auth:Tokens".</summary>
public sealed class AuthTokenConfig
{
    public const string SectionName = "Auth:Tokens";

    [Range(1, 24 * 60)]
    public int AccessTokenMinutes { get; init; } = 30;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 7;
}

/// <summary>Credentials for the first Admin, bound from "Auth:BootstrapAdmin". Only used while no users exist.</summary>
public sealed class BootstrapAdminConfig
{
    public const string SectionName = "Auth:BootstrapAdmin";

    public string? UserName { get; init; }
    public string? Password { get; init; }
}
