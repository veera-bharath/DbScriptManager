using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Configuration;
using DbScriptManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DbScriptManager.Application.Services.Setup;

public class BootstrapAdminServices(
    IUnitOfWork unitOfWork,
    IPasswordHashingServices passwordHashing,
    IOptions<BootstrapAdminConfig> config,
    ILogger<BootstrapAdminServices> logger) : IBootstrapAdminServices
{
    private const string DisplayName = "Administrator";

    public async Task EnsureCreatedAsync(CancellationToken ct)
    {
        if (await unitOfWork.GetRepository<User>().TableNoTracking.AnyAsync(ct))
        {
            return;
        }

        var settings = config.Value;
        if (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrWhiteSpace(settings.Password))
        {
            logger.LogWarning("No users exist and {Section} is not configured; nobody can sign in until it is set.",
                BootstrapAdminConfig.SectionName);
            return;
        }

        if (settings.Password.Length < FieldLimits.PasswordMin)
        {
            throw new InvalidOperationException(
                $"{BootstrapAdminConfig.SectionName}:Password must be at least {FieldLimits.PasswordMin} characters.");
        }

        var admin = new User { UserName = settings.UserName.Trim(), DisplayName = DisplayName };
        admin.ChangeRole(UserRole.Admin);
        admin.SetPassword(passwordHashing.Hash(settings.Password), mustChangeOnNextLogin: true);
        unitOfWork.GetRepository<User>().Add(admin);
        await unitOfWork.SaveAsync(ct);

        logger.LogInformation("Created bootstrap admin '{UserName}'; password must be changed at first sign-in.", admin.UserName);
    }
}
