namespace DbScriptManager.Application.Services.Setup;

/// <summary>Creates the first Admin on an empty database so someone can sign in and add users.</summary>
public interface IBootstrapAdminServices
{
    Task EnsureCreatedAsync(CancellationToken ct);
}
