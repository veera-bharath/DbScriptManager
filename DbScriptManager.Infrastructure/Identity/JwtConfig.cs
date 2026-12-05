using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DbScriptManager.Infrastructure.Identity;

/// <summary>Bound from "Auth:Jwt". The signing key is a secret: IIS environment variable or user-secrets.</summary>
public sealed class JwtConfig
{
    public const string SectionName = "Auth:Jwt";
    public const int MinimumKeyBytes = 32;

    [Required]
    public string Issuer { get; init; } = "DbScriptManager";

    [Required]
    public string Audience { get; init; } = "DbScriptManager";

    /// <summary>Base64-encoded random key of at least <see cref="MinimumKeyBytes"/> bytes.</summary>
    [Required]
    public string SigningKey { get; init; } = string.Empty;

    public SymmetricSecurityKey CreateSecurityKey() => new(Convert.FromBase64String(SigningKey));
}

/// <summary>Stops the app at startup when the signing key is missing or too weak.</summary>
internal sealed class JwtConfigValidator : IValidateOptions<JwtConfig>
{
    public ValidateOptionsResult Validate(string? name, JwtConfig options)
    {
        var keyBytes = TryDecodeBase64(options.SigningKey);
        return keyBytes is { Length: >= JwtConfig.MinimumKeyBytes }
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"{JwtConfig.SectionName}:SigningKey must be base64 for at least {JwtConfig.MinimumKeyBytes} random bytes.");
    }

    private static byte[]? TryDecodeBase64(string value)
    {
        var buffer = new byte[value.Length];
        return Convert.TryFromBase64String(value, buffer, out var written) ? buffer[..written] : null;
    }
}
