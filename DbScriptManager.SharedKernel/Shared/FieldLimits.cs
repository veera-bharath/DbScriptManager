namespace DbScriptManager.SharedKernel.Shared;

/// <summary>Maximum lengths shared by request validation and the database columns.</summary>
public static class FieldLimits
{
    public const int Name = 200;
    public const int Description = 2000;
    public const int UserName = 100;
    public const int DisplayName = 200;
    public const int Environment = 50;
    public const int ApiKeyName = 100;
    public const int PasswordMin = 10;
    public const int PasswordMax = 128;
}
