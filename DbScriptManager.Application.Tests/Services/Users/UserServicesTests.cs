using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Services.Users;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using Moq;

namespace DbScriptManager.Application.Tests.Services.Users;

public class UserServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly UserServices _sut;

    public UserServicesTests()
    {
        var passwordHashing = new Mock<IPasswordHashingServices>();
        passwordHashing.Setup(h => h.Hash(It.IsAny<string>())).Returns("hash");
        _sut = new UserServices(_unitOfWork, passwordHashing.Object, TimeProvider.System);
    }

    private User AddUser(string userName, UserRole role)
    {
        var user = new User { UserName = userName, DisplayName = userName, RowVersion = TestData.Version };
        user.ChangeRole(role);
        _unitOfWork.Repository<User>().Add(user);
        return user;
    }

    private Task<SharedKernel.Model.Response.UserResponse> UpdateAsync(User user, UserRole role, bool isActive) =>
        _sut.UpdateUserAsync(new UpdateUserRequest
        {
            Id = user.ID,
            DisplayName = user.DisplayName,
            Role = role,
            IsActive = isActive,
            Version = VersionToken.Encode(TestData.Version)
        }, CancellationToken.None);

    [Fact]
    public async Task CreateUserAsync_RequiresPasswordChangeAtFirstLogin()
    {
        var user = await _sut.CreateUserAsync(new CreateUserRequest
        {
            UserName = "bob",
            DisplayName = "Bob",
            Role = UserRole.ReleaseManager,
            TemporaryPassword = "temporary-1"
        }, CancellationToken.None);

        Assert.True(user.MustChangePassword);
        Assert.Equal(UserRole.ReleaseManager, user.Role);
    }

    [Fact]
    public async Task CreateUserAsync_WithInvalidUserName_ReturnsFieldError()
    {
        var error = await Assert.ThrowsAsync<DomainBadRequestsException>(() => _sut.CreateUserAsync(new CreateUserRequest
        {
            UserName = "bob smith",
            DisplayName = "Bob",
            TemporaryPassword = "temporary-1"
        }, CancellationToken.None));

        Assert.Contains("UserName", error.Errors.Keys);
    }

    [Fact]
    public async Task UpdateUserAsync_DemotingTheLastAdmin_IsAConflict()
    {
        var admin = AddUser("admin", UserRole.Admin);

        await Assert.ThrowsAsync<DomainConflictException>(() => UpdateAsync(admin, UserRole.User, isActive: true));
    }

    [Fact]
    public async Task UpdateUserAsync_DeactivatingAnAdmin_IsAllowedWhenAnotherAdminRemains()
    {
        var admin = AddUser("admin", UserRole.Admin);
        AddUser("admin2", UserRole.Admin);

        var result = await UpdateAsync(admin, UserRole.Admin, isActive: false);

        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task UpdateUserAsync_ChangingRole_InvalidatesExistingTokens()
    {
        var user = AddUser("bob", UserRole.User);
        var stampBefore = user.SecurityStamp;

        await UpdateAsync(user, UserRole.ReleaseManager, isActive: true);

        Assert.NotEqual(stampBefore, user.SecurityStamp);
    }

    private Task<SharedKernel.Model.Response.UserResponse> SetPermissionsAsync(User user, params ProjectPermissionRequest[] permissions) =>
        _sut.UpdateUserAsync(new UpdateUserRequest
        {
            Id = user.ID,
            DisplayName = user.DisplayName,
            Role = user.Role,
            IsActive = true,
            Version = VersionToken.Encode(TestData.Version),
            ProjectPermissions = [.. permissions]
        }, CancellationToken.None);

    [Fact]
    public async Task UpdateUserAsync_GrantsProjectRights_WithReadImplied()
    {
        var user = AddUser("bob", UserRole.User);
        var shop = _unitOfWork.AddProject("Shop");

        var result = await SetPermissionsAsync(user, new ProjectPermissionRequest { ProjectId = shop.ID, CanUpdate = true });

        var granted = Assert.Single(result.ProjectPermissions);
        Assert.Equal(("Shop", false, true, true, false),
            (granted.ProjectName, granted.CanCreate, granted.CanRead, granted.CanUpdate, granted.CanDelete));
        var stored = Assert.Single(_unitOfWork.Repository<ProjectPermission>().Items);
        Assert.Equal(ProjectAccess.Read | ProjectAccess.Update, stored.Access);
    }

    [Fact]
    public async Task UpdateUserAsync_ProjectsLeftOut_LoseTheirRights()
    {
        var user = AddUser("bob", UserRole.User);
        var shop = _unitOfWork.AddProject("Shop");
        var billing = _unitOfWork.AddProject("Billing");
        var shopPermission = _unitOfWork.AddPermission(user.ID, shop, ProjectAccess.Full);

        var result = await SetPermissionsAsync(user, new ProjectPermissionRequest { ProjectId = billing.ID, CanRead = true });

        Assert.Equal(["Billing"], result.ProjectPermissions.Select(p => p.ProjectName));
        Assert.Equal(ProjectAccess.None, shopPermission.Access);
    }

    [Fact]
    public async Task UpdateUserAsync_WithoutPermissionList_KeepsRights()
    {
        var user = AddUser("bob", UserRole.User);
        var shopPermission = _unitOfWork.AddPermission(user.ID, _unitOfWork.AddProject("Shop"), ProjectAccess.Read);

        var result = await UpdateAsync(user, UserRole.User, isActive: true);

        Assert.Equal(["Shop"], result.ProjectPermissions.Select(p => p.ProjectName));
        Assert.Equal(ProjectAccess.Read, shopPermission.Access);
    }

    [Fact]
    public async Task UpdateUserAsync_WithUnknownOrRepeatedProject_ReturnsFieldError()
    {
        var user = AddUser("bob", UserRole.User);
        var shop = _unitOfWork.AddProject("Shop");

        var unknown = await Assert.ThrowsAsync<DomainBadRequestsException>(() =>
            SetPermissionsAsync(user, new ProjectPermissionRequest { ProjectId = Guid.NewGuid(), CanRead = true }));
        var repeated = await Assert.ThrowsAsync<DomainBadRequestsException>(() => SetPermissionsAsync(user,
            new ProjectPermissionRequest { ProjectId = shop.ID, CanRead = true },
            new ProjectPermissionRequest { ProjectId = shop.ID, CanUpdate = true }));

        Assert.Contains("ProjectPermissions", unknown.Errors.Keys);
        Assert.Contains("ProjectPermissions", repeated.Errors.Keys);
    }
}
