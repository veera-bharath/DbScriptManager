using System.ComponentModel.DataAnnotations;

namespace DbScriptManager.SharedKernel.Attributes;

/// <summary>Requires a Guid that is present and not <see cref="Guid.Empty"/>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotEmptyGuidAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is Guid id && id != Guid.Empty
            ? ValidationResult.Success
            : new ValidationResult($"{validationContext.MemberName} is required.", [validationContext.MemberName!]);
}
