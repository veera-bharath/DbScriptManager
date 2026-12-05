using DbScriptManager.Application.Services.Imports;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Imports;

public class LegacyImportServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly LegacyImportServices _sut;

    public LegacyImportServicesTests()
    {
        _sut = new LegacyImportServices(_unitOfWork, TestUsers.Alice(), TimeProvider.System);
    }

    private static LegacyBackupRequest Backup(params string[] projectNames) => new()
    {
        Version = 1,
        Data = new LegacyBackupData
        {
            Projects = projectNames.Select((name, i) => new LegacyProject { Id = $"p{i}", Name = name }).ToList(),
            Releases = [new LegacyRelease { Id = "r1", ProjectId = "p0", Name = "Sprint 1" }],
            Databases = [new LegacyDatabase { Id = "d1", ReleaseId = "r1", Name = "AuthDB" }],
            Scripts =
            [
                new LegacyScript { Id = "s2", DbId = "d1", Name = "Second", Content = "SELECT 2;", Order = 2 },
                new LegacyScript { Id = "s1", DbId = "d1", Name = "First", Content = "SELECT 1;", Order = 1 }
            ]
        }
    };

    [Fact]
    public async Task ImportLegacyBackupAsync_ImportsTheTreeKeepingScriptOrder()
    {
        var result = await _sut.ImportLegacyBackupAsync(Backup("Shop"), CancellationToken.None);

        Assert.Equal((1, 1, 1, 2), (result.Projects, result.Releases, result.Databases, result.Scripts));
        var scripts = _unitOfWork.Repository<Script>().Items.OrderBy(s => s.SortOrder).Select(s => s.Name);
        Assert.Equal(["First", "Second"], scripts);
        Assert.Equal(2, _unitOfWork.Repository<ScriptRevision>().Items.Count);
    }

    [Fact]
    public async Task ImportLegacyBackupAsync_SkipsProjectsThatAlreadyExist()
    {
        _unitOfWork.AddProject("Shop");

        var result = await _sut.ImportLegacyBackupAsync(Backup("shop", "Billing"), CancellationToken.None);

        Assert.Equal(["shop"], result.SkippedProjects);
        Assert.Equal(1, result.Projects);
    }

    [Fact]
    public async Task ImportLegacyBackupAsync_RenamesDuplicateProjectsInsideTheBackup()
    {
        await _sut.ImportLegacyBackupAsync(Backup("Shop", "Shop"), CancellationToken.None);

        var names = _unitOfWork.Repository<Project>().Items.Select(p => p.Name).Order();
        Assert.Equal(["Shop", "Shop (2)"], names);
    }
}
