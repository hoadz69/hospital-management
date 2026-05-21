using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Invites;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho handler contract mời Clinic Admin trong Identity Service.
/// </summary>
public sealed class ClinicAdminInviteHandlerTests
{
    [Fact]
    public async Task CreateClinicAdminInviteAsync_ValidOwnerRequest_PersistsInvite()
    {
        var repository = new RecordingClinicAdminInviteRepository();
        var handler = new ClinicAdminInviteHandler(repository);
        var tenantId = Guid.NewGuid();
        var request = new OwnerClinicAdminInviteRequest(
            " ADMIN@Clinic.Local ",
            "owner@clinic.local",
            "Moi Clinic Admin dau tien");

        var result = await handler.CreateClinicAdminInviteAsync(tenantId, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("admin@clinic.local", result.Value.Email);
        Assert.Equal("queued", result.Value.Status);
        Assert.Equal("read-model", result.Value.Source);
        Assert.NotEqual(Guid.Empty, result.Value.ProvisionedUserId);
        Assert.NotNull(repository.LastInvite);
        Assert.Equal("admin@clinic.local", repository.LastInvite.Email);
    }

    [Theory]
    [InlineData("", "owner@clinic.local", "Moi Clinic Admin", "email")]
    [InlineData("admin@clinic.local", "", "Moi Clinic Admin", "requestedBy")]
    [InlineData("admin@clinic.local", "owner@clinic.local", "", "reason")]
    public async Task CreateClinicAdminInviteAsync_MissingRequiredField_ReturnsValidation(
        string email,
        string requestedBy,
        string reason,
        string expectedField)
    {
        var repository = new RecordingClinicAdminInviteRepository();
        var handler = new ClinicAdminInviteHandler(repository);

        var result = await handler.CreateClinicAdminInviteAsync(
            Guid.NewGuid(),
            new OwnerClinicAdminInviteRequest(email, requestedBy, reason),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.invite.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains(expectedField, result.Error.Details.Keys);
        Assert.Null(repository.LastInvite);
    }

    private sealed class RecordingClinicAdminInviteRepository : IClinicAdminInviteRepository
    {
        public ClinicAdminInviteCreateModel? LastInvite { get; private set; }

        public Task<OwnerClinicAdminInviteResponse> CreateAsync(
            ClinicAdminInviteCreateModel invite,
            CancellationToken cancellationToken)
        {
            LastInvite = invite;
            return Task.FromResult(new OwnerClinicAdminInviteResponse(
                Guid.NewGuid(),
                invite.TenantId,
                invite.Email,
                "queued",
            invite.RequestedBy,
            invite.Reason,
            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero),
            "read-model",
            Guid.Parse("99999999-1111-4222-8333-aaaaaaaaaaaa")));
        }
    }
}
