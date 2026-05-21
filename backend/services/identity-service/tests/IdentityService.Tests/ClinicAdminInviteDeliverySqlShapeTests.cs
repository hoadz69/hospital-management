using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Source-shape tests cho SQL worker gửi email invite Clinic Admin.
/// </summary>
public sealed class ClinicAdminInviteDeliverySqlShapeTests
{
    [Fact]
    public void Migration_AllowsProcessingAndTracksSafeDeliveryMetadata()
    {
        var source = File.ReadAllText(FindMigrationSource());

        Assert.Contains("processing", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sent_at_utc timestamptz", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("delivery_attempts integer", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("last_error_code text", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("last_error_message text", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_invite_delivery_outbox_status_updated_at", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeliveryRepository_ClaimsOutboxAndCreatesFreshTokenWithoutPersistingRawToken()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'processing'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("insert into identity.password_setup_tokens", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'revoked'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("token_hash", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RandomNumberGenerator", source, StringComparison.Ordinal);
        Assert.Contains("SHA256", source, StringComparison.Ordinal);
        Assert.Contains("update identity.invite_delivery_outbox", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'sent'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("update identity.clinic_admin_invites", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("'rawToken'", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepositorySource()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                current.FullName,
                "src",
                "IdentityService.Infrastructure",
                "Persistence",
                "DapperClinicAdminInviteDeliveryRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("DapperClinicAdminInviteDeliveryRepository.cs was not found from test output path.");
    }

    private static string FindMigrationSource()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                current.FullName,
                "src",
                "IdentityService.Infrastructure",
                "Migrations",
                "0001_create_clinic_admin_invites.sql");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("0001_create_clinic_admin_invites.sql was not found from test output path.");
    }
}
