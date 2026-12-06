using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Customer;
using ClinicSaaS.Contracts.Security;
using CustomerService.Application.ClinicalRecords;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace CustomerService.Api.Endpoints;

/// <summary>
/// HTTP endpoints quản lý hồ sơ khám bệnh APSO, đơn thuốc điện tử và tệp đính kèm theo tenant.
/// </summary>
public static class ClinicalRecordEndpoints
{
    private const string PatientRoleName = "patient";

    /// <summary>
    /// Map các route EMR APSO, đơn thuốc và đính kèm cho Clinic Admin trong phạm vi tenant.
    /// </summary>
    public static IEndpointRouteBuilder MapClinicalRecordEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/clinical-records")
            .WithTags("ClinicalRecords")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (
            Guid tenantId,
            Guid? patientId,
            int? limit,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.ListRecordsAsync(tenantId, patientId, limit, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("ListClinicalRecords");

        group.MapGet("/{recordId:guid}", async (
            Guid tenantId,
            Guid recordId,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.GetRecordAsync(tenantId, recordId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("GetClinicalRecord");

        group.MapPost("/", async (
            Guid tenantId,
            CreateClinicalRecordRequest request,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CreateRecordAsync(tenantId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Created($"/api/tenants/{tenantId}/clinical-records/{result.Value.Id}", result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CreateClinicalRecord");

        group.MapPut("/{recordId:guid}", async (
            Guid tenantId,
            Guid recordId,
            UpdateClinicalRecordRequest request,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.UpdateRecordAsync(tenantId, recordId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("UpdateClinicalRecord");

        group.MapPost("/{recordId:guid}/sign", async (
            Guid tenantId,
            Guid recordId,
            SignClinicalRecordRequest request,
            ClinicalRecordHandler handler,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actorId = ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current);
            var result = await handler.SignRecordAsync(tenantId, recordId, request, actorId, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        }).WithName("SignClinicalRecord");

        group.MapPost("/{recordId:guid}/prescriptions", async (
            Guid tenantId,
            Guid recordId,
            CreateClinicalPrescriptionRequest request,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CreatePrescriptionAsync(tenantId, recordId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Created(
                    $"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions/{result.Value.Id}",
                    result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CreateClinicalPrescription");

        group.MapPost("/{recordId:guid}/attachments", async (
            Guid tenantId,
            Guid recordId,
            CreateClinicalRecordAttachmentRequest request,
            ClinicalRecordHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.CreateAttachmentAsync(tenantId, recordId, request, ct);
            return result.IsSuccess && result.Value is not null
                ? HttpResults.Created(
                    $"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments/{result.Value.Id}",
                    result.Value)
                : ToErrorResult(result.Error);
        }).WithName("CreateClinicalRecordAttachment");

        return endpoints;
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "clinical_records.validation" => HttpResults.ValidationProblem(
                error.Details?.ToDictionary(pair => pair.Key, pair => pair.Value)
                ?? new Dictionary<string, string[]> { ["request"] = [error.Message] }),
            "clinical_records.not_found" or "clinical_records.patient_not_found" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status404NotFound,
                title: error.Code),
            "clinical_records.signed_locked" or "clinical_records.already_signed" => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status409Conflict,
                title: error.Code),
            _ => HttpResults.Problem(
                detail: error.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title: error.Code)
        };
    }

    private static ValueTask<object?> EnsureTenantRouteMatchesContextAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var routeTenantId = context.HttpContext.Request.RouteValues["tenantId"]?.ToString();
        var tenantContextAccessor = context.HttpContext.RequestServices.GetRequiredService<ITenantContextAccessor>();

        if (!string.Equals(routeTenantId, tenantContextAccessor.Current.TenantId, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Tenant context does not match the tenant route parameter.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Tenant scope mismatch"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || userContext.Roles.Count == 0)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated JWT is required for tenant Clinical Record endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(PatientRoleName) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Clinical Record endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);
        var isPatientRole = userContext.HasRole(PatientRoleName)
            || string.Equals(clinicRoleHeader?.Trim(), PatientRoleName, StringComparison.OrdinalIgnoreCase);

        if (isPatientRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Clinical Record endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static bool IsClinicAdminRole(string? role)
    {
        return string.Equals(role, RoleNames.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(role, "ClinicAdmin", StringComparison.Ordinal);
    }

    private static string? ResolveActorId(UserContext userContext)
    {
        if (!string.IsNullOrWhiteSpace(userContext.UserId))
            return userContext.UserId;
        if (!string.IsNullOrWhiteSpace(userContext.Email))
            return userContext.Email;
        return null;
    }
}
