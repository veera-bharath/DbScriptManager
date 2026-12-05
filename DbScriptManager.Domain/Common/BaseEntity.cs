namespace DbScriptManager.Domain.Common;

public abstract class BaseEntity
{
    public Guid ID { get; init; } = Guid.CreateVersion7();
}
