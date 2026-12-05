using System.ComponentModel.DataAnnotations;

namespace DbScriptManager.SharedKernel.Attributes;

/// <summary>Required, not only whitespace, and at most <paramref name="maxLength"/> characters after trimming.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredTextAttribute(int maxLength) : ValidationAttribute
{
    public int MaxLength { get; } = maxLength;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var text = (value as string)?.Trim() ?? string.Empty;
        var field = validationContext.MemberName!;

        if (text.Length == 0)
        {
            return new ValidationResult($"{field} is required.", [field]);
        }

        return text.Length <= MaxLength
            ? ValidationResult.Success
            : new ValidationResult($"{field} must be at most {MaxLength} characters.", [field]);
    }
}
