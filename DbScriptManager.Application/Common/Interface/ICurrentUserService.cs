namespace DbScriptManager.Application.Common.Interface;

/// <summary>Who is making the current request, and through which client.</summary>
public interface ICurrentUserService
{
    /// <summary>Null when the app itself acts (startup seeding) or the caller is anonymous.</summary>
    Guid? UserId { get; }

    /// <summary>User name recorded in audit columns and history.</summary>
    string UserName { get; }

    ChangeSource Source { get; }

    /// <summary>Admins may work in every project, whatever their project permissions say.</summary>
    bool IsAdmin { get; }
}
