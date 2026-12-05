using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace DbScriptManager.Infrastructure.Security;

/// <summary>PBKDF2 hashing via ASP.NET Core Identity's hasher (salted, versioned format).</summary>
internal sealed class PasswordHashingServices : IPasswordHashingServices
{
    private static readonly User HashContext = new();
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(string password) => _inner.HashPassword(HashContext, password);

    public bool Verify(string passwordHash, string password) =>
        _inner.VerifyHashedPassword(HashContext, passwordHash, password) != PasswordVerificationResult.Failed;
}
