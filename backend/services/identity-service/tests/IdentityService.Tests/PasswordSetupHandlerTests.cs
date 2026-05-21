using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.PasswordSetup;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho luồng hoàn tất đặt mật khẩu của Clinic Admin pending invite.
/// </summary>
public sealed class PasswordSetupHandlerTests
{
    [Fact]
    public async Task CompletePasswordSetupAsync_ValidToken_ActivatesUser()
    {
        var repository = new RecordingPasswordSetupRepository();
        var handler = new PasswordSetupHandler(repository);
        var tokenId = Guid.NewGuid();
        var request = new CompletePasswordSetupRequest(
            tokenId,
            "raw-token-from-email",
            "StrongPassword!2026");

        var result = await handler.CompletePasswordSetupAsync(request, CancellationToken.None);
        var expectedResponse = repository.Response!;

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(expectedResponse.TenantId, result.Value.TenantId);
        Assert.Equal(expectedResponse.UserId, result.Value.UserId);
        Assert.Equal("active", result.Value.Status);
        Assert.Equal("read-model", result.Value.Source);
        Assert.NotNull(repository.LastModel);
        Assert.Equal(tokenId, repository.LastModel!.TokenId);
        Assert.Equal("raw-token-from-email", repository.LastModel.RawToken);
        Assert.Equal("StrongPassword!2026", repository.LastModel.NewPassword);
    }

    [Theory]
    [InlineData("", "StrongPassword!2026", "token")]
    [InlineData("raw-token-from-email", "", "newPassword")]
    [InlineData("raw-token-from-email", "short", "newPassword")]
    public async Task CompletePasswordSetupAsync_InvalidRequest_ReturnsValidation(
        string token,
        string newPassword,
        string expectedField)
    {
        var repository = new RecordingPasswordSetupRepository();
        var handler = new PasswordSetupHandler(repository);

        var result = await handler.CompletePasswordSetupAsync(
            new CompletePasswordSetupRequest(Guid.NewGuid(), token, newPassword),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.password_setup.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains(expectedField, result.Error.Details.Keys);
        Assert.Null(repository.LastModel);
    }

    [Fact]
    public async Task CompletePasswordSetupAsync_InvalidToken_ReturnsInvalidTokenError()
    {
        var repository = new RecordingPasswordSetupRepository { Response = null };
        var handler = new PasswordSetupHandler(repository);

        var result = await handler.CompletePasswordSetupAsync(
            new CompletePasswordSetupRequest(
                Guid.NewGuid(),
                "raw-token-from-email",
                "StrongPassword!2026"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.password_setup.invalid_token", result.Error.Code);
    }

    private sealed class RecordingPasswordSetupRepository : IPasswordSetupRepository
    {
        public PasswordSetupCompleteModel? LastModel { get; private set; }

        public CompletePasswordSetupResponse? Response { get; init; } = new(
            Guid.Parse("11111111-1111-4111-8111-111111111111"),
            Guid.Parse("22222222-2222-4222-8222-222222222222"),
            "active",
            "read-model");

        public Task<CompletePasswordSetupResponse?> CompleteAsync(
            PasswordSetupCompleteModel model,
            CancellationToken cancellationToken)
        {
            LastModel = model;
            return Task.FromResult(Response);
        }
    }
}
