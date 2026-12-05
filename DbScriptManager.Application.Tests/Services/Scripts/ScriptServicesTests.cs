using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Scripts;

public class ScriptServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ScriptServices _sut;

    public ScriptServicesTests()
    {
        _sut = new ScriptServices(_unitOfWork, TestUsers.Alice(), TimeProvider.System, TestUsers.FullProjectAccess(_unitOfWork));
    }

    private List<string> NamesInOrder(Guid databaseId) =>
        _unitOfWork.Repository<Script>().Items
            .Where(s => s.TargetDatabaseID == databaseId && !s.IsDeleted)
            .OrderBy(s => s.SortOrder)
            .Select(s => s.Name)
            .ToList();

    [Fact]
    public async Task CreateScriptAsync_AtPositionOne_PutsItFirstAndRecordsRevision()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a", "b");

        var created = await _sut.CreateScriptAsync(
            new CreateScriptRequest { DatabaseId = database.ID, Name = " first ", Content = "SELECT 1;", Position = 1 },
            CancellationToken.None);

        Assert.Equal("first", created.Name);
        Assert.Equal(["first", "a", "b"], NamesInOrder(database.ID));
        var revision = Assert.Single(_unitOfWork.Repository<ScriptRevision>().Items);
        Assert.Equal((1, TestUsers.UserName, ChangeSource.Ui), (revision.RevisionNumber, revision.ChangedBy, revision.ChangeSource));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateScriptAsync_WithoutContent_IsRejected()
    {
        var database = _unitOfWork.AddDatabaseWithScripts();

        var error = await Assert.ThrowsAsync<DomainBadRequestsException>(() => _sut.CreateScriptAsync(
            new CreateScriptRequest { DatabaseId = database.ID, Name = "a", Content = " " }, CancellationToken.None));

        Assert.Contains("Content", error.Errors.Keys);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateScriptAsync_InCompletedRelease_IsRejected()
    {
        var database = _unitOfWork.AddDatabaseWithScripts();
        database.Release.Complete("bob", DateTime.UtcNow);

        await Assert.ThrowsAsync<ReleaseCompletedException>(() => _sut.CreateScriptAsync(
            new CreateScriptRequest { DatabaseId = database.ID, Name = "a", Content = "SELECT 1;" }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateScriptAsync_WithStaleVersion_IsAConflict()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];

        await Assert.ThrowsAsync<DomainConflictException>(() => _sut.UpdateScriptAsync(
            new UpdateScriptRequest { Id = script.ID, Name = "a", Content = "SELECT 2;", Version = VersionToken.Encode([9]) },
            CancellationToken.None));
    }

    [Fact]
    public async Task UpdateScriptAsync_WithChanges_AddsNextRevision()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];
        _unitOfWork.Repository<ScriptRevision>().Add(new ScriptRevision { ScriptID = script.ID, RevisionNumber = 1 });

        await _sut.UpdateScriptAsync(
            new UpdateScriptRequest { Id = script.ID, Name = "a", Content = "SELECT 2;", Version = VersionToken.Encode(TestData.Version) },
            CancellationToken.None);

        Assert.Equal("SELECT 2;", script.Content);
        Assert.Equal(2, _unitOfWork.Repository<ScriptRevision>().Items.Max(r => r.RevisionNumber));
    }

    [Fact]
    public async Task UpdateScriptAsync_WithoutChanges_DoesNotSave()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];

        await _sut.UpdateScriptAsync(
            new UpdateScriptRequest { Id = script.ID, Name = "a", Content = script.Content, Version = VersionToken.Encode(TestData.Version) },
            CancellationToken.None);

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task DeleteScriptAsync_RenumbersTheRest()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a", "b", "c");

        await _sut.DeleteScriptAsync(new IdRequest { Id = database.Scripts[1].ID }, CancellationToken.None);

        Assert.True(database.Scripts[1].IsDeleted);
        Assert.Equal(["a", "c"], NamesInOrder(database.ID));
        Assert.Equal(2, database.Scripts[2].SortOrder);
    }

    [Fact]
    public async Task ReorderScriptsAsync_AppliesTheGivenOrder()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a", "b", "c");
        var reversed = database.Scripts.Select(s => s.ID).Reverse().ToList();

        var result = await _sut.ReorderScriptsAsync(
            new ReorderScriptsRequest { DatabaseId = database.ID, ScriptIds = reversed }, CancellationToken.None);

        Assert.Equal(["c", "b", "a"], result.Select(s => s.Name));
    }

    [Fact]
    public async Task ReorderScriptsAsync_WithMissingScript_IsRejected()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a", "b");

        await Assert.ThrowsAsync<DomainBadRequestsException>(() => _sut.ReorderScriptsAsync(
            new ReorderScriptsRequest { DatabaseId = database.ID, ScriptIds = [database.Scripts[0].ID] }, CancellationToken.None));
    }

    private void AddRevision(Script script, int number, string content) =>
        _unitOfWork.Repository<ScriptRevision>().Add(new ScriptRevision
        {
            ScriptID = script.ID,
            RevisionNumber = number,
            Name = script.Name,
            Description = "old description",
            Content = content
        });

    [Fact]
    public async Task GetScriptRevisionAsync_ReturnsThatVersionsSql()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];
        AddRevision(script, 1, "SELECT 1;");
        AddRevision(script, 2, "SELECT 2;");

        var revision = await _sut.GetScriptRevisionAsync(
            new ScriptRevisionRequest { ScriptId = script.ID, RevisionNumber = 1 }, CancellationToken.None);

        Assert.Equal(("SELECT 1;", 1), (revision.Content, revision.RevisionNumber));
    }

    [Fact]
    public async Task GetScriptRevisionAsync_UnknownNumber_IsNotFound()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];

        await Assert.ThrowsAsync<DomainNotFoundException>(() => _sut.GetScriptRevisionAsync(
            new ScriptRevisionRequest { ScriptId = script.ID, RevisionNumber = 7 }, CancellationToken.None));
    }

    [Fact]
    public async Task RestoreScriptRevisionAsync_MakesOldVersionCurrentAsANewRevision()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];
        AddRevision(script, 1, "SELECT 1;");
        AddRevision(script, 2, script.Content);

        var restored = await _sut.RestoreScriptRevisionAsync(
            new RestoreScriptRevisionRequest { ScriptId = script.ID, RevisionNumber = 1, Version = VersionToken.Encode(TestData.Version) },
            CancellationToken.None);

        Assert.Equal(("SELECT 1;", "old description"), (restored.Content, restored.Description));
        var newest = _unitOfWork.Repository<ScriptRevision>().Items.MaxBy(r => r.RevisionNumber)!;
        Assert.Equal((3, 1, "SELECT 1;"), (newest.RevisionNumber, newest.RestoredFromRevision, newest.Content));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RestoreScriptRevisionAsync_WithStaleVersion_IsAConflict()
    {
        var script = _unitOfWork.AddDatabaseWithScripts("a").Scripts[0];
        AddRevision(script, 1, "SELECT 1;");

        await Assert.ThrowsAsync<DomainConflictException>(() => _sut.RestoreScriptRevisionAsync(
            new RestoreScriptRevisionRequest { ScriptId = script.ID, RevisionNumber = 1, Version = VersionToken.Encode([9]) },
            CancellationToken.None));
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RestoreScriptRevisionAsync_InCompletedRelease_IsRejected()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a");
        AddRevision(database.Scripts[0], 1, "SELECT 1;");
        database.Release.Complete("bob", DateTime.UtcNow);

        await Assert.ThrowsAsync<ReleaseCompletedException>(() => _sut.RestoreScriptRevisionAsync(
            new RestoreScriptRevisionRequest { ScriptId = database.Scripts[0].ID, RevisionNumber = 1, Version = VersionToken.Encode(TestData.Version) },
            CancellationToken.None));
    }
}
