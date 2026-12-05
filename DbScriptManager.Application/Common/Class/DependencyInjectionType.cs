using DbScriptManager.Domain.Constants;

namespace DbScriptManager.Application.Common.Class;

/// <summary>Overrides the default Scoped lifetime of an auto-registered *Services class.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DependencyInjectionType(GeneralConstants.DependencyInjectionTypes lifetime) : Attribute
{
    public GeneralConstants.DependencyInjectionTypes Lifetime { get; } = lifetime;
}
