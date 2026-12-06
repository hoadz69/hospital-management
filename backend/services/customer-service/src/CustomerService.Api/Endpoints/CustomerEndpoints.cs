using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Contracts.Security;
using CustomerService.Application;
using CustomerService.Application.Patients;
using System.Text;
using System.Text.Json;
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
        var resolveGroup = app.MapGroup("/api/tenants/{tenantId:guid}/patients")
            .RequireTenantContext()
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RejectPatientRoleOnInternalResolveAsync);

        var group = app.MapGroup("/api/tenants/{tenantId:guid}/patients")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        var patientPortalGroup = app.MapGroup("/api/tenants/{tenantId:guid}/patients")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin, RoleNames.Patient)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminOrMatchingPatientAsync);

        group.MapGet("/", async (Guid tenantId, CustomerHandler handler, HttpContext httpContext) =>
        {
            var query = httpContext.Request.Query["query"].FirstOrDefault();
            var status = httpContext.Request.Query["status"].FirstOrDefault();
            var lastVisit = httpContext.Request.Query["lastVisit"].FirstOrDefault();
            var items = await handler.ListPatientsAsync(tenantId, query, status, lastVisit);
            return Results.Ok(new { items, total = items.Count });
        });

        resolveGroup.MapPost("/resolve-for-account", async (
            Guid tenantId,
            ResolvePatientForAccountRequest request,
            CustomerHandler handler) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["email"] = ["Email is required."]
                });
            }

            var (patientId, created) = await handler.ResolvePatientForAccountAsync(
                tenantId,
                request.FullName,
                request.Email,
                request.Phone);
            return Results.Ok(new ResolvePatientForAccountResponse(tenantId, patientId, created));
        });

        patientPortalGroup.MapGet("/{patientId:guid}", async (Guid tenantId, Guid patientId, CustomerHandler handler) =>
        {
            var entity = await handler.GetPatientAsync(tenantId, patientId);
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        // Đọc các audit mở hồ sơ PII mới nhất để Clinic Admin thấy lịch sử truy cập hồ sơ.
        group.MapGet("/{patientId:guid}/profile-accesses", async (Guid tenantId, Guid patientId, int? limit, CustomerHandler handler) =>
        {
            var entries = await handler.ListPatientProfileAccessAuditsAsync(tenantId, patientId, limit ?? 20);
            return entries is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    items = entries.Select(PatientProfileAccessAuditResponse.FromEntry).ToArray(),
                    total = entries.Count
                });
        });

        // Ghi audit đọc hồ sơ PII của bệnh nhân; GET detail vẫn giữ read-only, audit là action tường minh.
        group.MapPost("/{patientId:guid}/profile-accesses", async (Guid tenantId, Guid patientId, RegisterPatientProfileAccessRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entry = await handler.RegisterPatientProfileAccessAsync(
                tenantId,
                patientId,
                request.Section,
                request.Detail,
                request.AuditReason,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());

            return entry is null
                ? Results.NotFound()
                : Results.Accepted($"/api/tenants/{tenantId}/patients/{patientId}/profile-accesses/{entry.Id}", PatientProfileAccessAuditResponse.FromEntry(entry));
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

        // Ghi thông tin bảo hiểm chứa dữ liệu nhạy cảm nên phải có lý do audit trước khi mã hóa/lưu.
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

        // Ghi liên hệ khẩn cấp là thao tác trên PII nên bắt buộc kèm audit reason và sensitive-write context.
        group.MapPut("/{patientId:guid}/emergency-contact", async (Guid tenantId, Guid patientId, UpdatePatientEmergencyContactRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entity = await handler.UpdatePatientEmergencyContactAsync(
                tenantId, patientId, request.Name, request.Relationship, request.Phone,
                BuildSensitiveWriteContext(httpContext, "emergency-contact.update", EmergencyContactSensitiveFields, request.AuditReason));
            return entity is null ? Results.NotFound() : Results.Ok(entity);
        });

        // Ghi tiền sử bệnh và dị ứng là thao tác trên PII nên luôn đi qua audit reason và field-level audit.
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

        // Đọc read-model audit hành động portal theo tenant/bệnh nhân; không expose PII ngoài audit context đã ghi.
        patientPortalGroup.MapGet("/{patientId:guid}/portal-actions", async (Guid tenantId, Guid patientId, int? limit, CustomerHandler handler) =>
        {
            var entries = await handler.ListPatientPortalActionAuditsAsync(tenantId, patientId, limit ?? 20);
            return entries is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    items = entries.Select(PatientPortalActionAuditResponse.FromEntry).ToArray(),
                    total = entries.Count
                });
        });

        // Ghi audit provider-free cho hành động patient portal để thay local draft bằng persistence thật.
        patientPortalGroup.MapPost("/{patientId:guid}/portal-actions", async (Guid tenantId, Guid patientId, RegisterPatientPortalActionRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var entry = await handler.RegisterPatientPortalActionAsync(
                tenantId,
                patientId,
                request.ActionType,
                request.Surface,
                request.TargetId,
                request.TargetLabel,
                request.Detail,
                request.AuditReason,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());

            return entry is null
                ? Results.NotFound()
                : Results.Accepted($"/api/tenants/{tenantId}/patients/{patientId}/portal-actions/{entry.Id}", PatientPortalActionAuditResponse.FromEntry(entry));
        });

        // Đọc read-model kết quả xét nghiệm theo tenant/bệnh nhân; không tạo PDF hay notification provider trong slice này.
        patientPortalGroup.MapGet("/{patientId:guid}/lab-results", async (Guid tenantId, Guid patientId, int? limit, CustomerHandler handler) =>
        {
            var items = await handler.ListPatientLabResultsAsync(tenantId, patientId, limit ?? 20);
            return items is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    items = items.Select(PatientLabResultResponse.FromEntry).ToArray(),
                    total = items.Count
                });
        });

        // Đọc chi tiết một kết quả xét nghiệm đã phát hành trong đúng tenant/bệnh nhân.
        patientPortalGroup.MapGet("/{patientId:guid}/lab-results/{labResultId:guid}", async (Guid tenantId, Guid patientId, Guid labResultId, CustomerHandler handler) =>
        {
            var item = await handler.GetPatientLabResultAsync(tenantId, patientId, labResultId);
            return item is null ? Results.NotFound() : Results.Ok(PatientLabResultResponse.FromEntry(item));
        });

        // Đánh dấu kết quả xét nghiệm đã đọc và ghi audit portal; không tạo PDF/notification trong route này.
        patientPortalGroup.MapPut("/{patientId:guid}/lab-results/{labResultId:guid}/read", async (Guid tenantId, Guid patientId, Guid labResultId, MarkPatientLabResultReadRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var item = await handler.MarkPatientLabResultReadAsync(
                tenantId,
                patientId,
                labResultId,
                request.AuditReason,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());
            return item is null ? Results.NotFound() : Results.Ok(PatientLabResultResponse.FromEntry(item));
        });

        // Đọc read-model thread tin nhắn patient portal; không gửi realtime, attachment provider hoặc notification trong slice này.
        patientPortalGroup.MapGet("/{patientId:guid}/messages", async (Guid tenantId, Guid patientId, int? limit, CustomerHandler handler) =>
        {
            var items = await handler.ListPatientMessageThreadsAsync(tenantId, patientId, limit ?? 20);
            return items is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    items = items.Select(PatientMessageThreadResponse.FromEntry).ToArray(),
                    total = items.Count
                });
        });

        // Đọc chi tiết một thread tin nhắn đã thuộc đúng tenant/bệnh nhân.
        patientPortalGroup.MapGet("/{patientId:guid}/messages/{threadId:guid}", async (Guid tenantId, Guid patientId, Guid threadId, CustomerHandler handler) =>
        {
            var item = await handler.GetPatientMessageThreadAsync(tenantId, patientId, threadId);
            return item is null ? Results.NotFound() : Results.Ok(PatientMessageThreadResponse.FromEntry(item));
        });

        // Đánh dấu thread tin nhắn đã đọc và ghi audit portal; không gửi realtime/notification trong route này.
        patientPortalGroup.MapPut("/{patientId:guid}/messages/{threadId:guid}/read", async (Guid tenantId, Guid patientId, Guid threadId, MarkPatientMessageThreadReadRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var item = await handler.MarkPatientMessageThreadReadAsync(
                tenantId,
                patientId,
                threadId,
                request.AuditReason,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());
            return item is null ? Results.NotFound() : Results.Ok(PatientMessageThreadResponse.FromEntry(item));
        });

        // Append tin nhắn patient vào read-model hiện tại và audit; realtime/provider delivery là slice riêng.
        patientPortalGroup.MapPost("/{patientId:guid}/messages/{threadId:guid}/messages", async (Guid tenantId, Guid patientId, Guid threadId, SendPatientMessageRequest request, CustomerHandler handler, HttpContext httpContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.Body))
                return Results.Problem(
                    detail: "Message body is required.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Message body required");
            if (string.IsNullOrWhiteSpace(request.AuditReason))
                return AuditReasonRequiredProblem();

            var item = await handler.AppendPatientMessageAsync(
                tenantId,
                patientId,
                threadId,
                request.Body,
                request.AttachmentName,
                request.AuditReason,
                ResolveActorId(httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current),
                httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault());
            return item is null ? Results.NotFound() : Results.Accepted(
                $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}",
                PatientMessageThreadResponse.FromEntry(item));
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

    private static ValueTask<object?> RejectPatientRoleOnInternalResolveAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);
        var clinicRoleHeader = allowPlaceholderHeaders
            ? httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault()
            : null;

        if (userContext.HasRole(RoleNames.Patient)
            || string.Equals(clinicRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Patient role cannot invoke internal patient linkage endpoint.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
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
                    detail: "Authenticated JWT is required for tenant Customer endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient) || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Clinic Admin role is required for tenant Customer endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(clinicRoleHeader);
        var headerIsClinicAdmin = IsClinicAdminRole(clinicRoleHeader);
        var isPatientRole = userContext.HasRole(RoleNames.Patient)
            || string.Equals(clinicRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase)
            || string.Equals(ownerRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase);

        if (isPatientRole
            || (headerHasRole && !headerIsClinicAdmin)
            || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsClinicAdminRole(ownerRoleHeader))
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.ClinicAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Clinic Admin role is required for tenant Customer endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Clinic role required"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireClinicAdminOrMatchingPatientAsync(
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
                    detail: "Authenticated JWT is required for tenant Customer endpoints.",
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication required"));
            }

            if (userContext.HasRole(RoleNames.Patient))
            {
                var routePatientRaw = httpContext.Request.RouteValues["patientId"]?.ToString();
                var claimPatientRaw = ExtractPatientIdClaim(httpContext);
                if (!Guid.TryParse(routePatientRaw, out var routePatientId)
                    || !Guid.TryParse(claimPatientRaw, out var claimPatientId)
                    || routePatientId == Guid.Empty
                    || claimPatientId == Guid.Empty
                    || routePatientId != claimPatientId)
                {
                    return ValueTask.FromResult<object?>(HttpResults.Problem(
                        detail: "Patient token does not match the requested patient scope.",
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Patient scope mismatch"));
                }

                return next(context);
            }

            return RequireClinicAdminWhenRoleIsPresentAsync(context, next);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var isPatientHeader = string.Equals(clinicRoleHeader?.Trim(), RoleNames.Patient, StringComparison.OrdinalIgnoreCase);

        if (userContext.HasRole(RoleNames.Patient) || isPatientHeader)
        {
            if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !isPatientHeader)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Patient role cannot spoof Clinic Admin header.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient role conflict"));
            }

            if (!string.IsNullOrWhiteSpace(ownerRoleHeader))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Owner role header is not allowed for patient portal routes.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient role conflict"));
            }

            var routePatientRaw = httpContext.Request.RouteValues["patientId"]?.ToString();
            var claimPatientRaw = ExtractPatientIdClaim(httpContext);
            if (!Guid.TryParse(routePatientRaw, out var routePatientId)
                || !Guid.TryParse(claimPatientRaw, out var claimPatientId)
                || routePatientId == Guid.Empty
                || claimPatientId == Guid.Empty
                || routePatientId != claimPatientId)
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Patient token does not match the requested patient scope.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Patient scope mismatch"));
            }

            return next(context);
        }

        return RequireClinicAdminWhenRoleIsPresentAsync(context, next);
    }

    private static string? ExtractPatientIdClaim(HttpContext httpContext)
    {
        var fromPrincipal = httpContext.User.FindFirst("patient_id")?.Value;
        if (!string.IsNullOrWhiteSpace(fromPrincipal))
        {
            return fromPrincipal.Trim();
        }

        if (ClinicJwtValidationPolicy.Resolve(httpContext).Enabled)
        {
            return null;
        }

        var authorization = httpContext.Request.Headers.Authorization.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authorization)
            || !authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        var parts = token.Split('.');
        if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
        {
            return null;
        }

        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = (base64.Length % 4) switch
            {
                0 => base64,
                2 => base64 + "==",
                3 => base64 + "=",
                _ => throw new FormatException("Invalid base64url payload length.")
            };

            using var payload = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64)));
            if (payload.RootElement.ValueKind == JsonValueKind.Object
                && payload.RootElement.TryGetProperty("patient_id", out var patientElement)
                && patientElement.ValueKind == JsonValueKind.String)
            {
                return patientElement.GetString()?.Trim();
            }
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }

        return null;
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
        detail: "Audit reason is required for sensitive patient operations.",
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

/// <summary>
/// Request ghi nhận một lần Clinic Admin đọc hồ sơ PII của bệnh nhân.
/// </summary>
/// <param name="Section">Phần hồ sơ được mở, ví dụ profile-summary hoặc medical-background.</param>
/// <param name="Detail">Bối cảnh ngắn của thao tác đọc hồ sơ.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi đọc dữ liệu PII.</param>
public sealed record RegisterPatientProfileAccessRequest(
    string Section,
    string? Detail,
    string AuditReason);

/// <summary>
/// Response trả về một dòng audit đọc hồ sơ PII đã được tenant-scope.
/// </summary>
/// <param name="Id">ID dòng audit.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và audit row.</param>
/// <param name="PatientId">Bệnh nhân có hồ sơ được đọc.</param>
/// <param name="Section">Phần hồ sơ được mở.</param>
/// <param name="Detail">Bối cảnh ngắn của thao tác đọc.</param>
/// <param name="AuditReason">Lý do audit được lưu cùng thao tác đọc.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo audit row theo UTC.</param>
public sealed record PatientProfileAccessAuditResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string Section,
    string Detail,
    string AuditReason,
    DateTime CreatedAtUtc)
{
    /// <summary>
    /// Chuyển audit entry nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Audit entry đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientProfileAccessAuditResponse FromEntry(PatientProfileAccessAuditEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.Section,
        entry.Detail,
        entry.AuditReason,
        entry.CreatedAtUtc);
}

/// <summary>
/// Request ghi nhận hành động của bệnh nhân trên patient portal vào audit persistence.
/// </summary>
/// <param name="ActionType">Loại hành động cần audit, ví dụ mark-read hoặc download-pdf.</param>
/// <param name="Surface">Màn hình patient portal phát sinh hành động.</param>
/// <param name="TargetId">Định danh đối tượng đích nếu hành động gắn với lab result, message hoặc appointment.</param>
/// <param name="TargetLabel">Nhãn hiển thị của đối tượng đích để phục vụ truy vết vận hành.</param>
/// <param name="Detail">Mô tả ngắn bối cảnh UI của hành động.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi hành động liên quan dữ liệu bệnh nhân.</param>
public sealed record RegisterPatientPortalActionRequest(
    string ActionType,
    string Surface,
    string? TargetId,
    string? TargetLabel,
    string? Detail,
    string AuditReason);

/// <summary>
/// Response trả về một dòng audit hành động patient portal đã được tenant-scope.
/// </summary>
/// <param name="Id">ID dòng audit.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và audit row.</param>
/// <param name="PatientId">Bệnh nhân mà hành động portal gắn với.</param>
/// <param name="ActionType">Loại hành động đã được ghi audit.</param>
/// <param name="Surface">Màn hình patient portal phát sinh hành động.</param>
/// <param name="TargetId">Định danh đối tượng đích nếu có.</param>
/// <param name="TargetLabel">Nhãn hiển thị của đối tượng đích nếu có.</param>
/// <param name="Detail">Bối cảnh ngắn của hành động.</param>
/// <param name="AuditReason">Lý do audit được lưu cùng hành động.</param>
/// <param name="CreatedAtUtc">Thời điểm tạo audit row theo UTC.</param>
public sealed record PatientPortalActionAuditResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string ActionType,
    string Surface,
    string TargetId,
    string TargetLabel,
    string Detail,
    string AuditReason,
    DateTime CreatedAtUtc)
{
    /// <summary>
    /// Chuyển audit entry nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Audit entry đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientPortalActionAuditResponse FromEntry(PatientPortalActionAuditEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.ActionType,
        entry.Surface,
        entry.TargetId,
        entry.TargetLabel,
        entry.Detail,
        entry.AuditReason,
        entry.CreatedAtUtc);
}

/// <summary>
/// Một chỉ số trong kết quả xét nghiệm trả về cho patient portal.
/// </summary>
/// <param name="Label">Tên chỉ số xét nghiệm, ví dụ WBC hoặc Glucose.</param>
/// <param name="Value">Giá trị xét nghiệm đã chuẩn hóa để hiển thị.</param>
/// <param name="Reference">Khoảng tham chiếu an toàn để bệnh nhân đọc.</param>
public sealed record PatientLabResultValueResponse(
    string Label,
    string Value,
    string Reference);

/// <summary>
/// Request đánh dấu một kết quả xét nghiệm đã đọc trong patient portal.
/// </summary>
/// <param name="AuditReason">Lý do audit bắt buộc khi cập nhật trạng thái đọc của kết quả xét nghiệm.</param>
public sealed record MarkPatientLabResultReadRequest(string AuditReason);

/// <summary>
/// Request đánh dấu một thread tin nhắn đã đọc trong patient portal.
/// </summary>
/// <param name="AuditReason">Lý do audit bắt buộc khi cập nhật trạng thái đọc của thread tin nhắn.</param>
public sealed record MarkPatientMessageThreadReadRequest(string AuditReason);

/// <summary>
/// Request gửi một tin nhắn patient portal vào thread hiện có.
/// </summary>
/// <param name="Body">Nội dung tin nhắn bệnh nhân gửi.</param>
/// <param name="AttachmentName">Tên file đính kèm an toàn nếu FE có metadata cục bộ.</param>
/// <param name="AuditReason">Lý do audit bắt buộc khi ghi hành động gửi tin nhắn.</param>
public sealed record SendPatientMessageRequest(
    string Body,
    string? AttachmentName,
    string AuditReason);

/// <summary>
/// Response kết quả xét nghiệm của bệnh nhân đã được tenant-scope.
/// </summary>
/// <param name="Id">ID kết quả xét nghiệm.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và kết quả xét nghiệm.</param>
/// <param name="PatientId">Bệnh nhân mà kết quả xét nghiệm thuộc về.</param>
/// <param name="Name">Tên xét nghiệm hoặc gói xét nghiệm.</param>
/// <param name="ResultDate">Ngày kết quả được ghi nhận.</param>
/// <param name="OrderingDoctor">Bác sĩ chỉ định hoặc phụ trách đọc kết quả.</param>
/// <param name="Status">Trạng thái kết quả: normal, abnormal hoặc pending.</param>
/// <param name="Unread">Cho biết bệnh nhân còn chưa đọc kết quả trên portal hay không.</param>
/// <param name="Values">Danh sách chỉ số xét nghiệm đã parse từ read-model.</param>
/// <param name="Notes">Ghi chú an toàn để hiển thị cho bệnh nhân.</param>
/// <param name="ReleasedAtUtc">Thời điểm phát hành kết quả lên portal theo UTC.</param>
public sealed record PatientLabResultResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string Name,
    DateOnly ResultDate,
    string OrderingDoctor,
    string Status,
    bool Unread,
    IReadOnlyList<PatientLabResultValueResponse> Values,
    string Notes,
    DateTime? ReleasedAtUtc)
{
    private static readonly JsonSerializerOptions ValueJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Chuyển read-model nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Read-model kết quả xét nghiệm đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientLabResultResponse FromEntry(PatientLabResultEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.Name,
        entry.ResultDate,
        entry.OrderingDoctor,
        entry.Status,
        entry.Unread,
        ParseValues(entry.ValuesJson),
        entry.Notes,
        entry.ReleasedAtUtc);

    private static IReadOnlyList<PatientLabResultValueResponse> ParseValues(string valuesJson)
    {
        if (string.IsNullOrWhiteSpace(valuesJson))
            return [];

        return JsonSerializer.Deserialize<PatientLabResultValueResponse[]>(valuesJson, ValueJsonOptions) ?? [];
    }
}

/// <summary>
/// Một tin nhắn trong thread patient portal.
/// </summary>
/// <param name="Id">ID tin nhắn trong thread.</param>
/// <param name="Sender">Nguồn gửi tin nhắn: patient hoặc doctor.</param>
/// <param name="Body">Nội dung tin nhắn đã chuẩn hóa để hiển thị.</param>
/// <param name="SentAtUtc">Thời điểm gửi tin nhắn theo UTC.</param>
/// <param name="AttachmentName">Tên file đính kèm nếu read-model có metadata an toàn.</param>
public sealed record PatientMessageItemResponse(
    string Id,
    string Sender,
    string Body,
    DateTime SentAtUtc,
    string? AttachmentName);

/// <summary>
/// Response thread tin nhắn của bệnh nhân đã được tenant-scope.
/// </summary>
/// <param name="Id">ID thread tin nhắn.</param>
/// <param name="TenantId">Tenant sở hữu bệnh nhân và thread.</param>
/// <param name="PatientId">Bệnh nhân mà thread thuộc về.</param>
/// <param name="DoctorName">Tên bác sĩ hoặc nhân viên y tế hiển thị trong thread.</param>
/// <param name="Specialty">Chuyên khoa hoặc nhóm chăm sóc hiển thị cho bệnh nhân.</param>
/// <param name="LastMessage">Preview tin nhắn cuối cùng.</param>
/// <param name="LastMessageAtUtc">Thời điểm tin nhắn cuối cùng theo UTC.</param>
/// <param name="UnreadCount">Số tin nhắn bệnh nhân chưa đọc.</param>
/// <param name="Messages">Danh sách tin nhắn đã parse từ read-model.</param>
public sealed record PatientMessageThreadResponse(
    Guid Id,
    Guid TenantId,
    Guid PatientId,
    string DoctorName,
    string Specialty,
    string LastMessage,
    DateTime LastMessageAtUtc,
    int UnreadCount,
    IReadOnlyList<PatientMessageItemResponse> Messages)
{
    private static readonly JsonSerializerOptions MessageJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Chuyển read-model thread nội bộ sang response contract trả qua HTTP.
    /// </summary>
    /// <param name="entry">Read-model thread tin nhắn đã đọc từ Application/Repository.</param>
    /// <returns>Response contract tương ứng để serialize cho client.</returns>
    public static PatientMessageThreadResponse FromEntry(PatientMessageThreadEntry entry) => new(
        entry.Id,
        entry.TenantId,
        entry.PatientId,
        entry.DoctorName,
        entry.Specialty,
        entry.LastMessage,
        entry.LastMessageAtUtc,
        entry.UnreadCount,
        ParseMessages(entry.MessagesJson));

    private static IReadOnlyList<PatientMessageItemResponse> ParseMessages(string messagesJson)
    {
        if (string.IsNullOrWhiteSpace(messagesJson))
            return [];

        return JsonSerializer.Deserialize<PatientMessageItemResponse[]>(messagesJson, MessageJsonOptions) ?? [];
    }
}
