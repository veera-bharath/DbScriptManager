namespace DbScriptManager.Domain.Constants;

public static class GeneralConstants
{
    public const string DefaultConnectionStringKey = "ConnectionStrings:DefaultConnection";
    /// <summary>Where the MCP server is mounted; requests here are recorded with source Mcp.</summary>
    public const string McpPath = "/mcp";

    public const string SystemActor = "system";
    public const string AnonymousActor = "anonymous";

    public const string Success = "Success";
    public const string SomethingWentWrong = "Something went wrong. Please try again later.";
    public const string ValidationFailed = "One or more validation errors occurred.";
    public const string ConcurrencyConflict = "This item changed since you read it (edited by someone, or renumbered by a reorder). Read it again and retry.";
    public const string DuplicateName = "An item with the same name already exists.";
    public const string InvalidCredentials = "Invalid user name or password.";
    public const string AccountLocked = "Account is temporarily locked. Try again later.";
    public const string SessionExpired = "Session expired. Please sign in again.";

    /// <summary>Role names as they appear in access tokens and [Authorize(Roles = …)].</summary>
    public static class Roles
    {
        public const string User = nameof(UserRole.User);
        public const string ReleaseManager = nameof(UserRole.ReleaseManager);
        public const string Admin = nameof(UserRole.Admin);

        /// <summary>Who may complete and reopen releases.</summary>
        public const string ReleaseManagers = ReleaseManager + "," + Admin;
    }

    /// <summary>Claim names inside access tokens (inbound claim mapping is off, so they arrive unchanged).</summary>
    public static class ClaimTypes
    {
        public const string UserId = "sub";
        public const string UserName = "name";
        public const string DisplayName = "display_name";
        public const string Role = "role";

        /// <summary>The user's security stamp at issue time; compared with the database on every request.</summary>
        public const string SecurityStamp = "stamp";

        /// <summary>Present while the user still has a temporary password.</summary>
        public const string PasswordChangeRequired = "pwd_change_required";
    }

    public static class Policies
    {
        /// <summary>Signed in, even with a temporary password. Only for the password-change flow.</summary>
        public const string PasswordChangeAllowed = nameof(PasswordChangeAllowed);
    }

    public enum DependencyInjectionTypes
    {
        Scoped,
        Singleton,
        Transient
    }

    public enum ResponseErrorCode
    {
        BadRequest = 400,
        Unauthorized = 401,
        Forbidden = 403,
        NotFound = 404,
        Conflict = 409,
        TooManyRequests = 429,
        SomethingWentWrong = 500
    }
}
