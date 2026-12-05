using System.ComponentModel.DataAnnotations;
using DbScriptManager.SharedKernel.Attributes;
using DbScriptManager.SharedKernel.Shared;

namespace DbScriptManager.SharedKernel.Model.Request;

public class CreateApiKeyRequest
{
    /// <summary>What the key is for, e.g. "Claude Code – laptop".</summary>
    [RequiredText(FieldLimits.ApiKeyName)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Days until the key stops working; never expires when omitted.</summary>
    [Range(1, 3650)]
    public int? ExpiresInDays { get; init; }
}
