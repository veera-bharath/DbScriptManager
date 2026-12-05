using System.Security.Cryptography;
using System.Text;

namespace DbScriptManager.Application.Common.Class;

/// <summary>Random, URL-safe secrets (refresh tokens, API keys) and the hash stored in their place.</summary>
public static class SecretToken
{
    private const int SecretBytes = 32;

    public static string Create(string prefix = "") =>
        prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(SecretBytes))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>SHA-256 as upper-case hex. Secrets are random and long, so a plain hash is enough.</summary>
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
