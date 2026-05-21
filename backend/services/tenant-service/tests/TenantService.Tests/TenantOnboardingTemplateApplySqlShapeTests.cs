using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Source-shape tests cho SQL durable processing của onboarding template worker.
/// </summary>
public sealed class TenantOnboardingTemplateApplySqlShapeTests
{
    [Fact]
    public void Repository_ClaimsOnlyQueuedTemplateApplyRowsWithSkipLocked()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("operation_type = 'template-apply'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'processing'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_ClaimsOnlyQueuedCustomDomainRowsWithSkipLocked()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("operation_type = 'custom-domain'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("custom_domain_name is not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("operation.custom_domain_name as CustomDomainName", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_ClaimsOnlyQueuedLogoUploadRowsWithSkipLocked()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("operation_type = 'logo-upload'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("logo_file_name is not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("operation.logo_file_name as LogoFileName", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_ClaimsOnlyQueuedAdminInviteRowsWithSkipLocked()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("operation_type = 'admin-invite'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("invite_email is not null", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("operation.invite_email as InviteEmail", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("for update skip locked", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Repository_MarksCompletedAndFailedWithSafeMetadata()
    {
        var source = File.ReadAllText(FindRepositorySource());

        Assert.Contains("status = 'completed'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("status = 'failed'", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("errorCode", source, StringComparison.Ordinal);
        Assert.Contains("errorMessage", source, StringComparison.Ordinal);
        Assert.Contains("metadata_json", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepositorySource()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            var candidate = Path.Combine(
                current.FullName,
                "src",
                "TenantService.Infrastructure",
                "Persistence",
                "DapperTenantOnboardingOperationRepository.cs");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new FileNotFoundException("DapperTenantOnboardingOperationRepository.cs was not found from test output path.");
    }
}
