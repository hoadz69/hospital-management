using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Source-shape tests cho SQL persistence của Clinic Admin invite trong Identity Service.
/// </summary>
public sealed class ClinicAdminInvitePersistenceSqlShapeTests
{
    [Fact]
    public void Migration_CreatesTenantOwnedClinicAdminInvitesTable()
    {
        var source = File.ReadAllText(FindMigrationSource());

        Assert.Contains("create schema if not exists identity", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists identity.users", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists identity.user_roles", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists identity.password_setup_tokens", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists identity.invite_delivery_outbox", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("create table if not exists identity.clinic_admin_invites", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tenant_id uuid not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("normalized_email text not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status text not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("provisioned_user_id uuid not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("token_hash text not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires_at_utc timestamptz not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("delivery_channel text not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fk_invite_delivery_outbox_invite_id", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("fk_invite_delivery_outbox_user_id", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_invite_delivery_outbox_status_created_at", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ux_identity_users_tenant_email", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ux_identity_user_roles_user_role", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ux_clinic_admin_invites_tenant_email", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_InsertsInviteWithParameterizedSql()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("insert into identity.clinic_admin_invites", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("@TenantId", source, StringComparison.Ordinal);
        Assert.Contains("@Email", source, StringComparison.Ordinal);
        Assert.Contains("@NormalizedEmail", source, StringComparison.Ordinal);
        Assert.Contains("insert into identity.users", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("insert into identity.user_roles", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("insert into identity.invite_delivery_outbox", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("on conflict", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RoleNames.ClinicAdmin", source, StringComparison.Ordinal);
        Assert.Contains("returning", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_DoesNotCreateUnsendablePasswordSetupTokenBeforeDelivery()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.DoesNotContain("insert into identity.password_setup_tokens", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PasswordSetupTokenId", source, StringComparison.Ordinal);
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
                "DapperClinicAdminInviteRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("DapperClinicAdminInviteRepository.cs was not found from test output path.");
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
