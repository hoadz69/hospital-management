using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Security;
using CustomerService.Application;
using CustomerService.Application.Patients;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace CustomerService.Api.Endpoints;

public static class CustomerEndpoints
{
    private static readonly string[] InsuranceSensitiveFields =
    [
        "insurance_provider",
        "insurance_policy_code",
        "insurance_plan",
        "insurance_verify_status"
    ];

    private static readonly string[] EmergencyContactSensitiveFields =
    [
        "emergency_contact_name",
        "emergency_contact_relationship",
        "emergency_contact_phone"
    ];

    private static readonly string[] MedicalBackgroundSensitiveFields =
    [
        "medical_history_chronic",
        "medical_history_surgeries",
        "medical_history_family",
        "allergy_drug",
        "allergy_food",
        "allergy_environmental"
    ];

    public static void MapCustomerEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tenants/{tenantId:guid}/patients")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/", async (Guid tenantId, CustomerHandler handler) =>
        {
            var items = await handler.ListPatientsAsync(tenantId);
            return Results.Ok(new { items, total = items.Count });
        });

        group.MapGet("/{patientId:guid}", async (Guid tenantId, Guid patientId, CustomerHandler handler) =>
        {
            var entity = await handler.GetPatientAsync(tenantId, patientId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPost("/", async (Guid tenantId, CreatePatientRequest request, CustomerHandler handler) =>
        {
            var entity = await handler.CreatePatientAsync(
                tenantId, request.FullName, request.Gender, request.DateOfBirth,
                request.Phone, request.Email, request.Address);
            return Results.Created($"/api/tenants/{tenantId}/patients/{entity.Id}", entity);
        });

        group.MapPut("/{patientId:guid}", async (Guid tenantId, Guid patientId, UpdatePatientRequest request, CustomerHandler handler) =>
        {
            var entity = await handler.UpdatePatientAsync(
                tenantId, patientId, request.FullName, request.Gender, request.DateOfBirth,
                request.Phone, request.Email, request.Address, request.Status);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPut("/{patientId:guid}/insurance", async (Guid tenantId, Guid patientId, UpdatePatientInsuranceRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entity = await handler.UpdatePatientInsuranceAsync(
                tenantId, patientId, request.Provider, request.PolicyCode, request.ExpiresAt,
                request.Plan, request.VerifyStatus,
                BuildSensitiveWriteContext(httpContext, "insurance.update", InsuranceSensitiveFields, request.AuditReason));
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPut("/{patientId:guid}/emergency-contact", async (Guid tenantId, Guid patientId, UpdatePatientEmergencyContactRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entity = await handler.UpdatePatientEmergencyContactAsync(
                tenantId, patientId, request.Name, request.Relationship, request.Phone,
                BuildSensitiveWriteContext(httpContext, "emergency-contact.update", EmergencyContactSensitiveFields, request.AuditReason));
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        group.MapPut("/{patientId:guid}/medical-background", async (Guid tenantId, Guid patientId, UpdatePatientMedicalBackgroundRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entity = await handler.UpdatePatientMedicalBackgroundAsync(
                tenantId, patientId,
                request.MedicalHistoryChronic, request.MedicalHistorySurgeries, request.MedicalHistoryFamily,
                request.AllergyDrug, request.AllergyFood, request.AllergyEnvironmental,
                BuildSensitiveWriteContext(httpContext, "medical-background.update", MedicalBackgroundSensitiveFields, request.AuditReason));
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });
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
        var userContext = context.HttpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var clinicRoleHeader = context.HttpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);

        if ((headerHasRole && !headerIsClinicAdmin)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Customer endpoints.",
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

    private static PatientSensitiveWriteContext BuildSensitiveWriteContext(
        HttpContext httpContext,
        string operation,
        IReadOnlyCollection<string> fieldKeys,
        string auditReason)
    {
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        return new PatientSensitiveWriteContext(
            operation,
            fieldKeys,
            auditReason.Trim(),
            ResolveActorId(userContext),
            httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());
    }

    private static string? ResolveActorId(UserContext userContext)
    {
        if (!string.IsNullOrWhiteSpace(userContext.UserId))
            return userContext.UserId;
        if (!string.IsNullOrWhiteSpace(userContext.Email))
            return userContext.Email;
        return null;
    }

    private static IResult AuditReasonRequiredProblem() => Results.Problem(
        detail: "Audit reason is required when writing sensitive patient fields.",
        statusCode: StatusCodes.Status400BadRequest,
        title: "Audit reason required");
}

public sealed record CreatePatientRequest(
    string FullName, string Gender, DateOnly DateOfBirth,
    string Phone, string Email, string Address);

public sealed record UpdatePatientRequest(
    string FullName, string Gender, DateOnly DateOfBirth,
    string Phone, string Email, string Address, string Status);

public sealed record UpdatePatientInsuranceRequest(
    string Provider, string PolicyCode, DateOnly? ExpiresAt,
    string Plan, string VerifyStatus, string AuditReason);

public sealed record UpdatePatientEmergencyContactRequest(
    string Name, string Relationship, string Phone, string AuditReason);

public sealed record UpdatePatientMedicalBackgroundRequest(
    string MedicalHistoryChronic, string MedicalHistorySurgeries, string MedicalHistoryFamily,
    string AllergyDrug, string AllergyFood, string AllergyEnvironmental, string AuditReason);
