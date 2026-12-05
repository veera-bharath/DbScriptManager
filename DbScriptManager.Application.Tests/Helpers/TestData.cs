using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Tests.Helpers;

/// <summary>Builds a Project → Release → Database → Scripts tree inside an <see cref="InMemoryUnitOfWork"/>.</summary>
public static class TestData
{
    public static readonly byte[] Version = [1, 0, 0, 0, 0, 0, 0, 1];

    public static Project AddProject(this InMemoryUnitOfWork unitOfWork, string name = "Shop")
    {
        var project = new Project { Name = name, RowVersion = Version };
        unitOfWork.Repository<Project>().Add(project);
        return project;
    }

    public static Release AddRelease(this InMemoryUnitOfWork unitOfWork, Project project, string name = "R1")
    {
        var release = new Release { ProjectID = project.ID, Project = project, Name = name, RowVersion = Version };
        project.Releases.Add(release);
        unitOfWork.Repository<Release>().Add(release);
        return release;
    }

    public static TargetDatabase AddDatabase(this InMemoryUnitOfWork unitOfWork, Release release, string name = "AuthDB")
    {
        var database = new TargetDatabase { ReleaseID = release.ID, Release = release, Name = name, RowVersion = Version };
        release.Databases.Add(database);
        unitOfWork.Repository<TargetDatabase>().Add(database);
        return database;
    }

    public static Script AddScript(this InMemoryUnitOfWork unitOfWork, TargetDatabase database, string name)
    {
        var script = new Script
        {
            TargetDatabaseID = database.ID,
            TargetDatabase = database,
            Name = name,
            Content = $"SELECT '{name}';",
            SortOrder = database.Scripts.Count + 1,
            RowVersion = Version
        };
        database.Scripts.Add(script);
        unitOfWork.Repository<Script>().Add(script);
        return script;
    }

    public static ProjectPermission AddPermission(
        this InMemoryUnitOfWork unitOfWork, Guid userId, Project project, ProjectAccess access)
    {
        var permission = new ProjectPermission { UserID = userId, ProjectID = project.ID, Project = project, RowVersion = Version };
        permission.SetAccess(access);
        unitOfWork.Repository<ProjectPermission>().Add(permission);
        return permission;
    }

    /// <summary>Project "Shop" / release "R1" / database "AuthDB" with the given scripts in order.</summary>
    public static TargetDatabase AddDatabaseWithScripts(this InMemoryUnitOfWork unitOfWork, params string[] scriptNames)
    {
        var database = unitOfWork.AddDatabase(unitOfWork.AddRelease(unitOfWork.AddProject()));
        foreach (var name in scriptNames)
        {
            unitOfWork.AddScript(database, name);
        }

        return database;
    }
}
