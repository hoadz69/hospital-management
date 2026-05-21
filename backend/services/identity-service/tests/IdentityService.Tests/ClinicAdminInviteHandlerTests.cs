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
    public void CreateClinicAdminInvite_ValidOwnerRequest_ReturnsAcceptedStub()
    {
        var handler = new ClinicAdminInviteHandler();
        var tenantId = Guid.NewGuid();
        var request = new OwnerClinicAdminInviteRequest(
            " ADMIN@Clinic.Local ",
            "owner@clinic.local",
            "Moi Clinic Admin dau tien");

        var result = handler.CreateClinicAdminInvite(tenantId, request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("admin@clinic.local", result.Value.Email);
        Assert.Equal("accepted-stub", result.Value.Status);
        Assert.Equal("contract-stub", result.Value.Source);
    }

    [Theory]
    [InlineData("", "owner@clinic.local", "Moi Clinic Admin", "email")]
    [InlineData("admin@clinic.local", "", "Moi Clinic Admin", "requestedBy")]
    [InlineData("admin@clinic.local", "owner@clinic.local", "", "reason")]
    public void CreateClinicAdminInvite_MissingRequiredField_ReturnsValidation(
        string email,
        string requestedBy,
        string reason,
        string expectedField)
    {
        var handler = new ClinicAdminInviteHandler();

        var result = handler.CreateClinicAdminInvite(
            Guid.NewGuid(),
            new OwnerClinicAdminInviteRequest(email, requestedBy, reason));

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.invite.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains(expectedField, result.Error.Details.Keys);
    }
}
