using DbScriptManager.Domain.Exception;
using DbScriptManager.Domain.Entities;

namespace DbScriptManager.Application.Tests.Domain;

public class ReleaseTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Completed_release_is_not_editable()
    {
        var release = new Release { Name = "R1" };

        release.Complete("alice", Now);

        Assert.Equal(ReleaseStatus.Completed, release.Status);
        Assert.Equal("alice", release.CompletedBy);
        Assert.Throws<ReleaseCompletedException>(release.EnsureEditable);
    }

    [Fact]
    public void Reopened_release_is_editable_again()
    {
        var release = new Release { Name = "R1" };
        release.Complete("alice", Now);

        release.Reopen();

        Assert.Equal(ReleaseStatus.Draft, release.Status);
        Assert.Null(release.CompletedBy);
        release.EnsureEditable();
    }

    [Fact]
    public void Completing_twice_or_reopening_a_draft_is_rejected()
    {
        var release = new Release { Name = "R1" };

        Assert.Throws<DomainConflictException>(release.Reopen);
        release.Complete("alice", Now);
        Assert.Throws<ReleaseCompletedException>(() => release.Complete("bob", Now));
    }
}

public class UserLockoutTests
{
    private static readonly DateTime Now = new(2026, 11, 27, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Locks_out_after_the_maximum_failed_logins_for_the_lockout_duration()
    {
        var user = new User();

        for (var i = 0; i < User.MaxFailedLogins - 1; i++)
        {
            user.RecordFailedLogin(Now);
        }

        Assert.False(user.IsLockedOut(Now));
        user.RecordFailedLogin(Now);
        Assert.True(user.IsLockedOut(Now));
        Assert.False(user.IsLockedOut(Now + User.LockoutDuration));
    }

    [Fact]
    public void Successful_login_clears_failed_attempts()
    {
        var user = new User();
        user.RecordFailedLogin(Now);

        user.RecordSuccessfulLogin();

        Assert.Equal(0, user.FailedLoginCount);
    }
}
