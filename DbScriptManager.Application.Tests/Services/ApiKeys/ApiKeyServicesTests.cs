using DbScriptManager.Application.Common.Class;
using DbScriptManager.Application.Services.ApiKeys;
using DbScriptManager.Application.Tests.Helpers;
using DbScriptManager.Domain.Entities;
using DbScriptManager.Domain.Exception;
using DbScriptManager.SharedKernel.Model.Request;

namespace DbScriptManager.Application.Tests.Services.ApiKeys;

public class ApiKeyServicesTests
{
    private readonly InMemoryUnitOfWork _unitOfWork = new();
    private readonly ApiKeyServices _sut;
    private readonly ApiKeyAuthenticationServices _authentication;
    private readonly User _owner = new() { UserName = "alice", DisplayName = "Alice" };

    public ApiKeyServicesTests()
    {
        _sut = new ApiKeyServices(_unitOfWork, TimeProvider.System);
        _authentication = new ApiKeyAuthenticationServices(_unitOfWork, TimeProvider.System);
        _unitOfWork.Repository<User>().Add(_owner);
    }

    private Task<SharedKernel.Model.Response.CreatedApiKeyResponse> CreateAsync(int? expiresInDays = null) =>
        _sut.CreateApiKeyAsync(_owner.ID, new CreateApiKeyRequest { Name = " laptop ", ExpiresInDays = expiresInDays }, CancellationToken.None);

    [Fact]
    public async Task CreateApiKeyAsync_StoresOnlyTheHashAndAPrefix()
    {
        var created = await CreateAsync();

        var stored = Assert.Single(_unitOfWork.Repository<ApiKey>().Items);
        Assert.StartsWith(ApiKeyServices.KeyPrefix, created.Key);
        Assert.Equal(SecretToken.Hash(created.Key), stored.KeyHash);
        Assert.Equal(created.Key[..ApiKey.PrefixLength], stored.Prefix);
        Assert.Equal("laptop", stored.Name);
    }

    [Fact]
    public async Task FindActiveOwnerAsync_ReturnsTheOwnerForAValidKey()
    {
        var created = await CreateAsync();

        var owner = await _authentication.FindActiveOwnerAsync(created.Key, CancellationToken.None);

        Assert.Equal(_owner.ID, owner?.ID);
        Assert.NotNull(_unitOfWork.Repository<ApiKey>().Items[0].LastUsedAt);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-dsm-key")]
    [InlineData("dsm_unknown")]
    public async Task FindActiveOwnerAsync_RejectsUnknownKeys(string? presented)
    {
        Assert.Null(await _authentication.FindActiveOwnerAsync(presented, CancellationToken.None));
    }

    [Fact]
    public async Task FindActiveOwnerAsync_RejectsRevokedKeys()
    {
        var created = await CreateAsync();
        await _sut.RevokeApiKeyAsync(_owner.ID, new IdRequest { Id = created.ApiKey.Id }, CancellationToken.None);

        Assert.Null(await _authentication.FindActiveOwnerAsync(created.Key, CancellationToken.None));
    }

    [Fact]
    public async Task FindActiveOwnerAsync_RejectsKeysOfInactiveUsers()
    {
        var created = await CreateAsync();
        _owner.SetActive(false);

        Assert.Null(await _authentication.FindActiveOwnerAsync(created.Key, CancellationToken.None));
    }

    [Fact]
    public async Task RevokeApiKeyAsync_ForSomeoneElsesKey_IsNotFound()
    {
        var created = await CreateAsync();

        await Assert.ThrowsAsync<DomainNotFoundException>(() =>
            _sut.RevokeApiKeyAsync(Guid.NewGuid(), new IdRequest { Id = created.ApiKey.Id }, CancellationToken.None));
    }

    [Fact]
    public void ApiKey_WithPastExpiry_IsNotUsable()
    {
        var key = new ApiKey { ExpiresAt = DateTime.UtcNow.AddMinutes(-1) };

        Assert.False(key.IsUsable(DateTime.UtcNow));
    }
}
