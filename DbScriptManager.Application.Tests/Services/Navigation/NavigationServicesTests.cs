using DbScriptManager.Application.Services.Navigation;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Navigation;

public class ContentPathServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ContentPathServices _sut;

    public ContentPathServicesTests()
    {
        _sut = new ContentPathServices(_unitOfWork, TestUsers.FullProjectAccess(_unitOfWork));
        _unitOfWork.AddDatabaseWithScripts("Create table", "Seed");
    }

    private Task<SharedKernel.Model.Response.ContentPathResponse> ResolveAsync(string path) =>
        _sut.ResolvePathAsync(new ContentPathRequest { Path = path }, CancellationToken.None);

    [Fact]
    public async Task ResolvePathAsync_ResolvesEveryLevel()
    {
        var result = await ResolveAsync(" Shop / R1 / AuthDB / Seed ");

        Assert.Equal(("Shop", "R1", "AuthDB", "Seed"), (result.ProjectName, result.ReleaseName, result.DatabaseName, result.ScriptName));
        Assert.NotNull(result.ScriptId);
    }

    [Fact]
    public async Task ResolvePathAsync_StopsAtTheLevelGiven()
    {
        var result = await ResolveAsync("Shop/R1");

        Assert.NotNull(result.ReleaseId);
        Assert.Null(result.DatabaseId);
    }

    [Fact]
    public async Task ResolvePathAsync_WithUnknownName_ListsTheNamesThatExist()
    {
        var error = await Assert.ThrowsAsync<DomainBadRequestsException>(() => ResolveAsync("Shop/R1/Nope"));

        Assert.Contains("'Nope'", error.Message);
        Assert.Contains("AuthDB", error.Message);
    }

    [Fact]
    public async Task ResolvePathAsync_WithTooManyParts_IsRejected()
    {
        await Assert.ThrowsAsync<DomainBadRequestsException>(() => ResolveAsync("a/b/c/d/e"));
    }
}

public class ScriptSearchServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ScriptSearchServices _sut;

    public ScriptSearchServicesTests()
    {
        _sut = new ScriptSearchServices(_unitOfWork, TestUsers.FullProjectAccess(_unitOfWork));
    }

    [Fact]
    public async Task SearchScriptsAsync_MatchesSqlAndReportsWhereTheScriptLives()
    {
        var database = _unitOfWork.AddDatabaseWithScripts("Create table", "Seed");
        database.Scripts[1].Content = "INSERT INTO Customers VALUES (1);";

        var results = await _sut.SearchScriptsAsync(new SearchScriptsRequest { Query = "Customers" }, CancellationToken.None);

        var hit = Assert.Single(results);
        Assert.Equal(("Seed", "AuthDB", "R1", "Shop"), (hit.ScriptName, hit.DatabaseName, hit.ReleaseName, hit.ProjectName));
    }

    [Fact]
    public async Task SearchScriptsAsync_RespectsMaxResults()
    {
        _unitOfWork.AddDatabaseWithScripts("a1", "a2", "a3");

        var results = await _sut.SearchScriptsAsync(new SearchScriptsRequest { Query = "a", MaxResults = 2 }, CancellationToken.None);

        Assert.Equal(2, results.Count);
    }
}
