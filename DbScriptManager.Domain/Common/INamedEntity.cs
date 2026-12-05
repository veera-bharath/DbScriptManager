namespace DbScriptManager.Domain.Common;

/// <summary>An entity people recognise by a name; the audit log records it with every change.</summary>
public interface INamedEntity
{
    string Name { get; }
}
