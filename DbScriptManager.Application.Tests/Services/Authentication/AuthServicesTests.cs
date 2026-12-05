using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Common.Interface;
using DbScriptManager.Application.Configuration;
using DbScriptManager.Application.Services.Authentication;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;
using Microsoft.Extensions.Options;
using Moq;

namespace DbScriptManager.Application.Tests.Services.Authentication;

public class AuthServicesTests
{
    private const string Password = "correct-password";

    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly AuthServices _sut;
    private readonly User _user;

    public AuthServicesTests()
    {
        var passwordHashing = new Mock<IPasswordHashingServices>();
        passwordHashing.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(p => $"hash:{p}");
        passwordHashing.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((hash, p) => hash == $"hash:{p}");

        var accessTokens = new Mock<IAccessTokenServices>();
        accessTokens.Setup(t => t.Issue(It.IsAny<User>())).Returns(new AccessToken("jwt", DateTime.UtcNow.AddMinutes(30)));

        var refreshTokens = new RefreshTokenServices(Options.Create(new AuthTokenConfig()));
        _sut = new AuthServices(_unitOfWork, passwordHashing.Object, accessTokens.Object, refreshTokens, TimeProvider.System);

        _user = new User { UserName = "alice", DisplayName = "Alice" };
        _user.SetPassword($"hash:{Password}", mustChangeOnNextLogin: false);
        _unitOfWork.Repository<User>().Add(_user);
    }

    private Task<AuthSession> LoginAsync(string password) =>
        _sut.LoginAsync(new LoginRequest { UserName = "alice", Password = password }, CancellationToken.None);

    [Fact]
    public async Task LoginAsync_WithCorrectPassword_StartsASession()
    {
        var session = await LoginAsync(Password);

        Assert.Equal("jwt", session.Response.AccessToken);
        Assert.False(string.IsNullOrEmpty(session.RefreshToken));
        Assert.Single(_unitOfWork.Repository<RefreshToken>().Items);
    }

    [Fact]
    public async Task LoginAsync_AfterTooManyWrongPasswords_LocksTheAccount()
    {
        for (var i = 0; i < User.MaxFailedLogins; i++)
        {
            await Assert.ThrowsAsync<DomainUnauthorizedException>(() => LoginAsync("wrong"));
        }

        var error = await Assert.ThrowsAsync<DomainUnauthorizedException>(() => LoginAsync(Password));
        Assert.Contains("locked", error.Message);
    }

    [Fact]
    public async Task LoginAsync_ForDeactivatedUser_IsRejected()
    {
        _user.SetActive(false);

        await Assert.ThrowsAsync<DomainUnauthorizedException>(() => LoginAsync(Password));
    }

    [Fact]
    public async Task RefreshAsync_RotatesTheToken()
    {
        var first = await LoginAsync(Password);

        var second = await _sut.RefreshAsync(first.RefreshToken, CancellationToken.None);

        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
    }

    [Fact]
    public async Task RefreshAsync_ReusingARotatedToken_RevokesEverySession()
    {
        var first = await LoginAsync(Password);
        await _sut.RefreshAsync(first.RefreshToken, CancellationToken.None);

        await Assert.ThrowsAsync<DomainUnauthorizedException>(() => _sut.RefreshAsync(first.RefreshToken, CancellationToken.None));

        Assert.All(_unitOfWork.Repository<RefreshToken>().Items, t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task ChangePasswordAsync_WithWrongCurrentPassword_ReturnsFieldError()
    {
        var error = await Assert.ThrowsAsync<DomainBadRequestsException>(() => _sut.ChangePasswordAsync(
            _user.ID, new ChangePasswordRequest { CurrentPassword = "wrong", NewPassword = "new-password-1" }, CancellationToken.None));

        Assert.Contains("CurrentPassword", error.Errors.Keys);
    }
}
