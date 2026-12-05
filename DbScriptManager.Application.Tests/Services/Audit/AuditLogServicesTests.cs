using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Services.Audit;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Audit;

public class AuditLogServicesTests
{
    private static readonly DateTime Start = new(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc);

    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly AuditLogServices _sut;

    public AuditLogServicesTests()
    {
        _sut = new AuditLogServices(_unitOfWork);
    }

    private void Add(int minutesAfterStart, string actor, string entityName, ChangeSource source = ChangeSource.Ui,
        AuditAction action = AuditAction.Updated, string entityType = nameof(Script)) =>
        _unitOfWork.Repository<AuditLog>().Add(new AuditLog
        {
            At = Start.AddMinutes(minutesAfterStart),
            Actor = actor,
            EntityName = entityName,
            EntityType = entityType,
            Source = source,
            Action = action,
            Details = AuditDetails.Serialize(["Content"])
        });

    [Fact]
    public async Task GetAuditLogAsync_PagesNewestFirstWithTotal()
    {
        for (var i = 0; i < 5; i++)
        {
            Add(i, "alice", $"script {i}");
        }

        var page = await _sut.GetAuditLogAsync(new AuditLogRequest { Page = 2, PageSize = 2 }, CancellationToken.None);

        Assert.Equal(5, page.TotalCount);
        Assert.Equal(["script 2", "script 1"], page.Items.Select(e => e.EntityName));
        Assert.Equal(["Content"], page.Items[0].Changed);
    }

    [Fact]
    public async Task GetAuditLogAsync_SearchMatchesActorOrItemName()
    {
        Add(0, "alice", "Add Email column");
        Add(1, "bob", "Seed roles");
        Add(2, "carol", "Remove Email column");

        var page = await _sut.GetAuditLogAsync(new AuditLogRequest { Search = "Email" }, CancellationToken.None);

        Assert.Equal(["Remove Email column", "Add Email column"], page.Items.Select(e => e.EntityName));
        page = await _sut.GetAuditLogAsync(new AuditLogRequest { Search = "bob" }, CancellationToken.None);
        Assert.Equal(["Seed roles"], page.Items.Select(e => e.EntityName));
    }

    [Fact]
    public async Task GetAuditLogAsync_CombinesFilters()
    {
        Add(0, "alice", "a", ChangeSource.Mcp, AuditAction.Deleted);
        Add(10, "alice", "b", ChangeSource.Mcp, AuditAction.Deleted);
        Add(20, "alice", "c", ChangeSource.Ui, AuditAction.Deleted);
        Add(30, "alice", "d", ChangeSource.Mcp, AuditAction.Updated);
        Add(40, "alice", "R1", ChangeSource.Mcp, AuditAction.Deleted, nameof(Release));

        var page = await _sut.GetAuditLogAsync(new AuditLogRequest
        {
            EntityType = nameof(Script),
            Source = ChangeSource.Mcp,
            Action = AuditAction.Deleted,
            From = Start.AddMinutes(5),
            To = Start.AddHours(1)
        }, CancellationToken.None);

        Assert.Equal(["b"], page.Items.Select(e => e.EntityName));
    }

    [Fact]
    public async Task GetAuditLogAsync_PageSizeAboveLimit_IsRejected()
    {
        await Assert.ThrowsAsync<DomainBadRequestsException>(() => _sut.GetAuditLogAsync(
            new AuditLogRequest { PageSize = AuditLogRequest.MaxPageSize + 1 }, CancellationToken.None));
    }

    [Fact]
    public void ChangedProperties_UnreadableDetails_IsEmpty()
    {
        Assert.Empty(AuditDetails.ChangedProperties("not json"));
    }
}
