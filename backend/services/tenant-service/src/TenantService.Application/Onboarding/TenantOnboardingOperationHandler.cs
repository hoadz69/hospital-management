using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Onboarding;

/// <summary>
/// Handler ghi va doc operation-intent onboarding cua Owner Admin.
/// </summary>
public sealed class TenantOnboardingOperationHandler
{
    private const string TemplateApplyOperation = "template-apply";
    private const string LogoUploadOperation = "logo-upload";
    private const string CustomDomainOperation = "custom-domain";
    private const string AdminInviteOperation = "admin-invite";

    private readonly ITenantOnboardingOperationRepository _repository;

    /// <summary>
    /// Khoi tao handler voi repository operation-intent.
    /// </summary>
    /// <param name="repository">Repository ghi/doc operation-intent onboarding.</param>
    public TenantOnboardingOperationHandler(ITenantOnboardingOperationRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Tao template-apply operation-intent.
    /// </summary>
    public Task<Result<TenantOnboardingOperationResponse>> RequestTemplateApplyAsync(
        Guid tenantId,
        TenantOnboardingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, TemplateApplyOperation, request, "templateId", cancellationToken);
    }

    /// <summary>
    /// Tao logo-upload metadata operation-intent.
    /// </summary>
    public Task<Result<TenantOnboardingOperationResponse>> RequestLogoUploadAsync(
        Guid tenantId,
        TenantOnboardingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, LogoUploadOperation, request, "logoFileName", cancellationToken);
    }

    /// <summary>
    /// Tao custom-domain operation-intent.
    /// </summary>
    public Task<Result<TenantOnboardingOperationResponse>> RequestCustomDomainAsync(
        Guid tenantId,
        TenantOnboardingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, CustomDomainOperation, request, "customDomainName", cancellationToken);
    }

    /// <summary>
    /// Tao Clinic Admin invite operation-intent.
    /// </summary>
    public Task<Result<TenantOnboardingOperationResponse>> RequestAdminInviteAsync(
        Guid tenantId,
        TenantOnboardingOperationRequest request,
        CancellationToken cancellationToken)
    {
        return CreateAsync(tenantId, AdminInviteOperation, request, "inviteEmail", cancellationToken);
    }

    /// <summary>
    /// Doc operation-intent onboarding cua mot tenant.
    /// </summary>
    public async Task<Result<TenantOnboardingOperationListResponse>> ListOperationRequestsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantOnboardingOperationListResponse>.Failure(tenantError);
        }

        var rows = await _repository.ListAsync(tenantId, cancellationToken);
        return Result<TenantOnboardingOperationListResponse>.Success(
            new TenantOnboardingOperationListResponse(tenantId, rows));
    }

    private async Task<Result<TenantOnboardingOperationResponse>> CreateAsync(
        Guid tenantId,
        string operationType,
        TenantOnboardingOperationRequest request,
        string requiredField,
        CancellationToken cancellationToken)
    {
        var validationErrors = new Dictionary<string, string[]>();
        var tenantError = ValidateTenantId(tenantId);
        if (tenantError is not null)
        {
            return Result<TenantOnboardingOperationResponse>.Failure(tenantError);
        }

        if (request is null)
        {
            validationErrors["request"] = ["Onboarding operation request is required."];
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                validationErrors["reason"] = ["Reason is required for onboarding operation intent."];
            }

            if (string.IsNullOrWhiteSpace(request.RequestedBy))
            {
                validationErrors["requestedBy"] = ["RequestedBy is required for onboarding operation intent."];
            }

            ValidateRequiredOperationField(request, requiredField, validationErrors);
        }

        if (validationErrors.Count > 0)
        {
            return Result<TenantOnboardingOperationResponse>.Failure(Validation(validationErrors));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var operation = new TenantOnboardingOperationCreateModel(
            tenantId,
            operationType,
            NormalizeOptional(request!.TemplateId),
            NormalizeOptional(request.LogoFileName),
            NormalizeOptional(request.CustomDomainName),
            NormalizeOptional(request.InviteEmail),
            request.RequestedBy.Trim(),
            request.Reason.Trim());

        var response = await _repository.CreateAsync(operation, cancellationToken);
        return Result<TenantOnboardingOperationResponse>.Success(response);
    }

    private static void ValidateRequiredOperationField(
        TenantOnboardingOperationRequest request,
        string field,
        IDictionary<string, string[]> validationErrors)
    {
        var isMissing = field switch
        {
            "templateId" => string.IsNullOrWhiteSpace(request.TemplateId),
            "logoFileName" => string.IsNullOrWhiteSpace(request.LogoFileName),
            "customDomainName" => string.IsNullOrWhiteSpace(request.CustomDomainName),
            "inviteEmail" => string.IsNullOrWhiteSpace(request.InviteEmail),
            _ => true
        };

        if (isMissing)
        {
            validationErrors[field] = [$"{field} is required for this onboarding operation."];
        }
    }

    private static Error? ValidateTenantId(Guid tenantId)
    {
        return tenantId == Guid.Empty
            ? Validation(new Dictionary<string, string[]>
            {
                ["tenantId"] = ["Tenant id must be a non-empty GUID."]
            })
            : null;
    }

    private static Error Validation(Dictionary<string, string[]> details)
    {
        return new Error(
            "onboarding.validation",
            "Onboarding operation request is invalid.",
            details);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
