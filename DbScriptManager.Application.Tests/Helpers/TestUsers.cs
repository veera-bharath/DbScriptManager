using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Services.Projects;
using Moq;

namespace DbScriptManager.Application.Tests.Helpers;

public static class TestUsers
{
    public const string UserName = "alice";
    public static readonly Guid AliceId = Guid.Parse("0193a6f4-0000-7000-8000-00000000a11c");

    /// <summary>A regular user (not an Admin): what she may do depends on her project permissions.</summary>
    public static ICurrentUserService Alice() => CurrentUser(isAdmin: false);

    public static ICurrentUserService Admin() => CurrentUser(isAdmin: true);

    /// <summary>Project access for tests that are about something else: an Admin may do everything.</summary>
    public static IProjectAccessServices FullProjectAccess(IUnitOfWork unitOfWork) =>
        new ProjectAccessServices(unitOfWork, Admin());

    private static ICurrentUserService CurrentUser(bool isAdmin)
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(u => u.UserId).Returns(AliceId);
        currentUser.SetupGet(u => u.UserName).Returns(UserName);
        currentUser.SetupGet(u => u.Source).Returns(ChangeSource.Ui);
        currentUser.SetupGet(u => u.IsAdmin).Returns(isAdmin);
        return currentUser.Object;
    }
}
