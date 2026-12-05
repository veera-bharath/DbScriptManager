using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Services.Common;
using DbScriptManager.Application.Services.Releases;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Releases;

public class ReleaseServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ReleaseServices _sut;

    public ReleaseServicesTests()
    {
        _sut = new ReleaseServices(_unitOfWork, new ContentDeletionServices(_unitOfWork), TestUsers.Alice(), TimeProvider.System, TestUsers.FullProjectAccess(_unitOfWork));
    }

    [Fact]
    public async Task CompleteReleaseAsync_RecordsWhoCompletedIt()
    {
        var release = _unitOfWork.AddRelease(_unitOfWork.AddProject());

        var result = await _sut.CompleteReleaseAsync(new IdRequest { Id = release.ID }, CancellationToken.None);

        Assert.Equal(ReleaseStatus.Completed, result.Status);
        Assert.Equal(TestUsers.UserName, result.CompletedBy);
    }

    [Fact]
    public async Task UpdateReleaseAsync_WhenCompleted_IsRejected()
    {
        var release = _unitOfWork.AddRelease(_unitOfWork.AddProject());
        release.Complete("bob", DateTime.UtcNow);

        await Assert.ThrowsAsync<ReleaseCompletedException>(() => _sut.UpdateReleaseAsync(
            new UpdateReleaseRequest { Id = release.ID, Name = "R2", Version = VersionToken.Encode(TestData.Version) },
            CancellationToken.None));
    }

    [Fact]
    public async Task ReopenReleaseAsync_MakesItEditableAgain()
    {
        var release = _unitOfWork.AddRelease(_unitOfWork.AddProject());
        release.Complete("bob", DateTime.UtcNow);

        var result = await _sut.ReopenReleaseAsync(new IdRequest { Id = release.ID }, CancellationToken.None);

        Assert.Equal(ReleaseStatus.Draft, result.Status);
        Assert.Null(result.CompletedBy);
    }

    [Fact]
    public async Task CreateReleaseAsync_WithNameTakenInSameProject_IsAConflict()
    {
        var project = _unitOfWork.AddProject();
        _unitOfWork.AddRelease(project, "R1");

        await Assert.ThrowsAsync<DomainConflictException>(() => _sut.CreateReleaseAsync(
            new CreateReleaseRequest { ProjectId = project.ID, Name = "R1" }, CancellationToken.None));
    }

    [Fact]
    public async Task GetReleasesByProjectAsync_ForUnknownProject_IsNotFound()
    {
        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            _sut.GetReleasesByProjectAsync(new IdRequest { Id = Guid.NewGuid() }, CancellationToken.None));
    }
}
