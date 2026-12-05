using DbScriptManager.Application.Services.Common;
using DbScriptManager.Application.Services.Navigation;
using DbScriptManager.Application.Services.Projects;
using DbScriptManager.Application.Services.Scripts;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.Projects;

/// <summary>Alice is a regular user; what she may do comes from her project permissions only.</summary>
public class ProjectAccessServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ProjectAccessServices _aliceAccess;
    private readonly Project _shop;
    private readonly Project _billing;

    public ProjectAccessServicesTests()
    {
        _aliceAccess = new ProjectAccessServices(_unitOfWork, TestUsers.Alice());
        _shop = _unitOfWork.AddProject("Shop");
        _billing = _unitOfWork.AddProject("Billing");
    }

    [Fact]
    public async Task User_sees_only_projects_with_read_access()
    {
        _unitOfWork.AddPermission(TestUsers.AliceId, _shop, ProjectAccess.Read);
        _unitOfWork.AddPermission(TestUsers.AliceId, _billing, ProjectAccess.None);
        _unitOfWork.AddPermission(Guid.NewGuid(), _billing, ProjectAccess.Full);
        var projects = new ProjectServices(_unitOfWork, new ContentDeletionServices(_unitOfWork), _aliceAccess);

        var visible = await projects.GetAllProjectsAsync(new SearchRequest(), CancellationToken.None);

        var shop = Assert.Single(visible);
        Assert.Equal("Shop", shop.Name);
        Assert.Equal((false, true, false, false), (shop.Access.CanCreate, shop.Access.CanRead, shop.Access.CanUpdate, shop.Access.CanDelete));
    }

    [Fact]
    public async Task Admin_sees_every_project_with_every_right()
    {
        var adminAccess = new ProjectAccessServices(_unitOfWork, TestUsers.Admin());
        var projects = new ProjectServices(_unitOfWork, new ContentDeletionServices(_unitOfWork), adminAccess);

        var visible = await projects.GetAllProjectsAsync(new SearchRequest(), CancellationToken.None);

        Assert.Equal(["Billing", "Shop"], visible.Select(p => p.Name));
        Assert.All(visible, p => Assert.True(p.Access.CanDelete));
    }

    [Fact]
    public async Task A_project_without_read_access_is_not_found()
    {
        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            _aliceAccess.EnsureAsync(_shop.ID, ProjectAccess.Read, CancellationToken.None));
    }

    [Fact]
    public async Task A_missing_right_is_forbidden_and_names_the_project()
    {
        _unitOfWork.AddPermission(TestUsers.AliceId, _shop, ProjectAccess.Read);

        var error = await Assert.ThrowsAsync<DomainForbiddenException>(() =>
            _aliceAccess.EnsureAsync(_shop.ID, ProjectAccess.Update, CancellationToken.None));

        Assert.Contains("change items in project 'Shop'", error.Message);
    }

    [Fact]
    public async Task A_granted_right_is_allowed()
    {
        _unitOfWork.AddPermission(TestUsers.AliceId, _shop, ProjectAccess.Read | ProjectAccess.Update);

        var access = await _aliceAccess.EnsureAsync(_shop.ID, ProjectAccess.Update, CancellationToken.None);

        Assert.Equal(ProjectAccess.Read | ProjectAccess.Update, access);
    }

    [Fact]
    public void Any_right_to_change_includes_read()
    {
        var permission = new ProjectPermission();

        permission.SetAccess(ProjectAccess.Delete);

        Assert.Equal(ProjectAccess.Read | ProjectAccess.Delete, permission.Access);
    }

    [Fact]
    public async Task Creator_of_a_project_gets_every_right_in_it()
    {
        _unitOfWork.Repository<User>().Add(new User { ID = TestUsers.AliceId, UserName = TestUsers.UserName });
        var projects = new ProjectServices(_unitOfWork, new ContentDeletionServices(_unitOfWork), _aliceAccess);

        var created = await projects.CreateProjectAsync(new CreateProjectRequest { Name = "Payroll" }, CancellationToken.None);

        var permission = Assert.Single(_unitOfWork.Repository<ProjectPermission>().Items);
        Assert.Equal((TestUsers.AliceId, created.Id, ProjectAccess.Full), (permission.UserID, permission.ProjectID, permission.Access));
        Assert.True(created.Access.CanDelete);
    }

    [Fact]
    public async Task Read_only_user_cannot_edit_scripts()
    {
        var database = _unitOfWork.AddDatabase(_unitOfWork.AddRelease(_shop));
        var script = _unitOfWork.AddScript(database, "a");
        _unitOfWork.AddPermission(TestUsers.AliceId, _shop, ProjectAccess.Read);
        var scripts = new ScriptServices(_unitOfWork, TestUsers.Alice(), TimeProvider.System, _aliceAccess);

        await scripts.GetScriptByIdAsync(new IdRequest { Id = script.ID }, CancellationToken.None);
        await Assert.ThrowsAsync<DomainForbiddenException>(() => scripts.DeleteScriptAsync(
            new IdRequest { Id = script.ID }, CancellationToken.None));
        Assert.False(script.IsDeleted);
    }

    [Fact]
    public async Task Script_search_skips_hidden_projects()
    {
        _unitOfWork.AddScript(_unitOfWork.AddDatabase(_unitOfWork.AddRelease(_shop)), "create orders");
        _unitOfWork.AddScript(_unitOfWork.AddDatabase(_unitOfWork.AddRelease(_billing)), "create invoices");
        _unitOfWork.AddPermission(TestUsers.AliceId, _billing, ProjectAccess.Read);
        var search = new ScriptSearchServices(_unitOfWork, _aliceAccess);

        var results = await search.SearchScriptsAsync(new SearchScriptsRequest { Query = "create" }, CancellationToken.None);

        Assert.Equal(["create invoices"], results.Select(r => r.ScriptName));
    }
}
