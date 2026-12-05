using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Templates;
using TemplateService.Application.Templates;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace TemplateService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Template Service contract/stub Wave A.
/// </summary>
public static class TemplateEndpoints
{
    /// <summary>
    /// Map endpoint template registry và apply mode.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Template Service API.</param>
    /// <returns>Endpoint route builder sau khi đã map template endpoints.</returns>
    public static IEndpointRouteBuilder MapTemplateEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var templates = endpoints.MapGroup("/api/templates")
            .WithTags("Templates")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin);

        templates.MapGet("/", (TemplateContractStubHandler handler) => HttpResults.Ok(handler.ListTemplates()))
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("TemplateServiceListTemplates")
            .WithSummary("Lists template registry from Template Service contract stub.");

        templates.MapGet("/{templateKey}", (
            string templateKey,
            TemplateContractStubHandler handler) => ToResult(handler.GetTemplate(templateKey)))
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("TemplateServiceGetTemplate")
            .WithSummary("Gets template detail from Template Service contract stub.");

        var ownerLibrary = endpoints.MapGroup("/api/owner/templates")
            .WithTags("Owner Templates")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync);

        ownerLibrary.MapGet("/", async (
            string? search,
            string? specialty,
            OwnerTemplateLibraryHandler handler,
            CancellationToken ct) => HttpResults.Ok(await handler.ListTemplatesAsync(search, specialty, ct)))
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("TemplateServiceOwnerListTemplates")
            .WithSummary("Lists the Global Template Library with active tenant counts for Owner Super Admin.");

        var ownerTemplates = endpoints.MapGroup("/api/owner/tenants/{tenantId:guid}/template")
            .WithTags("Owner Templates")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync);

        ownerTemplates.MapPost("/apply", async (
            Guid tenantId,
            OwnerApplyTemplateRequest request,
            TemplateContractStubHandler handler,
            CancellationToken ct) => ToAcceptedResult(await handler.ApplyTemplateAsOwnerAsync(tenantId, request, ct)))
            .RequirePermission(PermissionCodes.TemplatesWrite)
            .WithName("TemplateServiceOwnerApplyTemplate")
            .WithSummary("Applies a tenant template from an Owner Super Admin contract route.");

        var tenantTemplates = endpoints.MapGroup("/api/tenants/{tenantId:guid}/template")
            .WithTags("Templates")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin);

        tenantTemplates.MapPost("/apply", async (
            Guid tenantId,
            ApplyTemplateRequest request,
            TemplateContractStubHandler handler,
            CancellationToken ct) => ToResult(await handler.ApplyTemplateAsync(tenantId, request, ct)))
            .RequirePermission(PermissionCodes.TemplatesWrite)
            .WithName("TemplateServiceApplyTemplate")
            .WithSummary("Applies a template and persists active tenant template state.");

        tenantTemplates.MapGet("/active", async (
            Guid tenantId,
            TemplateContractStubHandler handler,
            CancellationToken ct) => ToResult(await handler.GetActiveTemplateAsync(tenantId, ct)))
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("TemplateServiceGetActiveTemplate")
            .WithSummary("Gets active tenant template from persisted Template Service state.");

        tenantTemplates.MapPost("/preview-diff", (
            Guid tenantId,
            ApplyTemplateRequest request,
            TemplateContractStubHandler handler) => ToResult(handler.PreviewDiff(tenantId, request)))
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("TemplateServicePreviewTemplateDiff")
            .WithSummary("Previews template apply diff in contract stub mode.");

        return endpoints;
    }

    private static IResult ToAcceptedResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Accepted(null as string, result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToResult<T>(Result<T> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
    {
        return error.Code switch
        {
            "templates.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "templates.not_found" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status404NotFound, title: "Template not found"),
            "templates.tenant_mismatch" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status403Forbidden, title: "Tenant scope mismatch"),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (httpContext.Request.Headers.TryGetValue("X-Clinic-Role", out var clinicRoleValues)
            && clinicRoleValues.Any(value => !IsOwnerSuperAdmin(value)))
        {
            return ForbiddenOwnerRoleResult();
        }

        var hasOwnerRoleHeader = httpContext.Request.Headers.TryGetValue("X-Owner-Role", out var ownerRoleValues);
        var ownerRoleHeader = ownerRoleValues.FirstOrDefault();
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;

        var isAuthorized = userContext is not null && userContext.Roles.Count > 0
            ? userContext.HasRole(RoleNames.OwnerSuperAdmin)
                && (!hasOwnerRoleHeader || IsOwnerSuperAdmin(ownerRoleHeader))
            : IsOwnerSuperAdmin(ownerRoleHeader);

        return isAuthorized
            ? next(context)
            : ForbiddenOwnerRoleResult();
    }

    private static ValueTask<object?> ForbiddenOwnerRoleResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for owner template operations.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        var trimmed = role?.Trim();
        return string.Equals(trimmed, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(trimmed, "OwnerSuperAdmin", StringComparison.Ordinal);
    }
}
