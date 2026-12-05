using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Domain.Entities;
using DbScriptManager.SharedKernel.Model.Request;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.EntityFrameworkCore;

namespace DbScriptManager.Application.Services.Imports;

public class LegacyImportServices(IUnitOfWork unitOfWork, ICurrentUserService currentUser, TimeProvider timeProvider)
    : ILegacyImportServices
{
    public async Task<ImportResultResponse> ImportLegacyBackupAsync(LegacyBackupRequest request, CancellationToken ct)
    {
        RequestValidation.Validate(request);
        var data = request.Data!;
        var existingNames = await unitOfWork.GetRepository<Project>().TableNoTracking.Select(p => p.Name).ToListAsync(ct);
        var projectNames = new UniqueNames(Project.NameMaxLength);
        existingNames.ForEach(name => projectNames.Claim(name));

        var counter = new ImportCounter();
        var skipped = new List<string>();
        foreach (var legacyProject in data.Projects)
        {
            var requestedName = TextInput.Clean(legacyProject.Name);
            if (existingNames.Contains(requestedName, StringComparer.OrdinalIgnoreCase))
            {
                skipped.Add(requestedName);
                continue;
            }

            var project = new Project
            {
                Name = projectNames.Claim(requestedName),
                Description = Truncate(legacyProject.Description, Project.DescriptionMaxLength)
            };
            unitOfWork.GetRepository<Project>().Add(project);
            counter.Projects++;
            AddReleases(project, legacyProject.Id, data, counter);
        }

        await unitOfWork.SaveAsync(ct);
        return new ImportResultResponse
        {
            Projects = counter.Projects,
            Releases = counter.Releases,
            Databases = counter.Databases,
            Scripts = counter.Scripts,
            SkippedProjects = skipped
        };
    }

    private void AddReleases(Project project, string legacyProjectId, LegacyBackupData data, ImportCounter counter)
    {
        var names = new UniqueNames(Release.NameMaxLength);
        foreach (var legacyRelease in data.Releases.Where(r => r.ProjectId == legacyProjectId))
        {
            var release = new Release
            {
                ProjectID = project.ID,
                Project = project,
                Name = names.Claim(legacyRelease.Name),
                Description = Truncate(legacyRelease.Description, Release.DescriptionMaxLength)
            };
            unitOfWork.GetRepository<Release>().Add(release);
            counter.Releases++;
            AddDatabases(release, legacyRelease.Id, data, counter);
        }
    }

    private void AddDatabases(Release release, string legacyReleaseId, LegacyBackupData data, ImportCounter counter)
    {
        var names = new UniqueNames(TargetDatabase.NameMaxLength);
        foreach (var legacyDatabase in data.Databases.Where(d => d.ReleaseId == legacyReleaseId))
        {
            var database = new TargetDatabase
            {
                ReleaseID = release.ID,
                Release = release,
                Name = names.Claim(legacyDatabase.Name),
                Description = Truncate(legacyDatabase.Description, TargetDatabase.DescriptionMaxLength)
            };
            unitOfWork.GetRepository<TargetDatabase>().Add(database);
            counter.Databases++;
            AddScripts(database, legacyDatabase.Id, data, counter);
        }
    }

    private void AddScripts(TargetDatabase database, string legacyDatabaseId, LegacyBackupData data, ImportCounter counter)
    {
        var orderedScripts = data.Scripts
            .Where(s => s.DbId == legacyDatabaseId)
            .OrderBy(s => s.Order ?? int.MaxValue);

        var sortOrder = 0;
        foreach (var legacyScript in orderedScripts)
        {
            var name = string.IsNullOrWhiteSpace(legacyScript.Name) ? "Untitled Script" : legacyScript.Name;
            var script = new Script
            {
                TargetDatabaseID = database.ID,
                TargetDatabase = database,
                Name = Truncate(name, Script.NameMaxLength),
                Description = Truncate(legacyScript.Description, Script.DescriptionMaxLength),
                Content = legacyScript.Content ?? string.Empty,
                SortOrder = ++sortOrder
            };
            unitOfWork.GetRepository<Script>().Add(script);
            unitOfWork.GetRepository<ScriptRevision>().Add(FirstRevision(script));
            counter.Scripts++;
        }
    }

    private ScriptRevision FirstRevision(Script script) => new()
    {
        ScriptID = script.ID,
        RevisionNumber = 1,
        Name = script.Name,
        Description = script.Description,
        Content = script.Content,
        ChangedBy = currentUser.UserName,
        ChangedAt = timeProvider.UtcNow(),
        ChangeSource = currentUser.Source
    };

    private static string Truncate(string? value, int maxLength)
    {
        var trimmed = TextInput.Clean(value);
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private sealed class ImportCounter
    {
        public int Projects { get; set; }
        public int Releases { get; set; }
        public int Databases { get; set; }
        public int Scripts { get; set; }
    }
}
