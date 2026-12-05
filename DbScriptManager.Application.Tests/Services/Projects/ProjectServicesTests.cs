using DbScriptManager.Application.Services.Common;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Projects;

public class ProjectServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ProjectServices _sut;

    public ProjectServicesTests()
    {
        _sut = new ProjectServices(_unitOfWork, new ContentDeletionServices(_unitOfWork), TestUsers.FullProjectAccess(_unitOfWork));
    }

    [Fact]
    public async Task CreateProjectAsync_WithBlankName_ReturnsFieldError()
    {
        var error = await Assert.ThrowsAsync<DomainBadRequestsException>(() =>
            _sut.CreateProjectAsync(new CreateProjectRequest { Name = "  " }, CancellationToken.None));

        Assert.Contains("Name", error.Errors.Keys);
    }

    [Fact]
    public async Task CreateProjectAsync_WithTakenName_IsAConflict()
    {
        _unitOfWork.AddProject("Shop");

        await Assert.ThrowsAsync<DomainConflictException>(() =>
            _sut.CreateProjectAsync(new CreateProjectRequest { Name = "Shop" }, CancellationToken.None));
    }

    [Fact]
    public async Task GetAllProjectsAsync_FiltersBySearchTerm()
    {
        _unitOfWork.AddProject("Shop");
        _unitOfWork.AddProject("Billing");

        var result = await _sut.GetAllProjectsAsync(new SearchRequest { Search = "Bill" }, CancellationToken.None);

        Assert.Equal(["Billing"], result.Select(p => p.Name));
    }

    [Fact]
    public async Task DeleteProjectAsync_SoftDeletesEverythingBeneath()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a");
        var project = database.Release.Project;

        await _sut.DeleteProjectAsync(new IdRequest { Id = project.ID }, CancellationToken.None);

        Assert.True(project.IsDeleted);
        Assert.True(database.Release.IsDeleted);
        Assert.True(database.IsDeleted);
        Assert.True(database.Scripts[0].IsDeleted);
    }

    [Fact]
    public async Task DeleteProjectAsync_WithCompletedRelease_IsRejectedWithoutSaving()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("a");
        database.Release.Complete("bob", DateTime.UtcNow);

        await Assert.ThrowsAsync<ReleaseCompletedException>(() =>
            _sut.DeleteProjectAsync(new IdRequest { Id = database.Release.ProjectID }, CancellationToken.None));
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
