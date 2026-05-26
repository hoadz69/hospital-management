using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.WebsiteCms;
using Microsoft.AspNetCore.Mvc;
using WebsiteCmsService.Application.Website;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace WebsiteCmsService.Api.Endpoints;

/// <summary>
/// Minimal API endpoints cho Website CMS persistence Wave B.
/// </summary>
public static class WebsiteCmsEndpoints
{
    /// <summary>
    /// Map endpoint settings, sliders, pages và publish history.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của Website CMS Service API.</param>
    /// <returns>Endpoint route builder sau khi đã map Website CMS endpoints.</returns>
    public static IEndpointRouteBuilder MapWebsiteCmsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/website")
            .WithTags("Website CMS")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/settings", async (Guid tenantId, WebsiteCmsHandler handler, CancellationToken cancellationToken) =>
            ToResult(await handler.GetSettingsAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceGetSettings")
            .WithSummary("Gets website settings from Website CMS persistence.");

        group.MapPut("/settings", async (
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.UpsertSettingsAsync(tenantId, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceUpsertSettings")
            .WithSummary("Updates website settings in Website CMS persistence.");

        group.MapPost("/assets/logos", async (
            Guid tenantId,
            HttpRequest request,
            [FromServices] WebsiteLogoAssetHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!request.HasFormContentType)
            {
                return ToErrorResult(WebsiteCmsContractErrors.Validation("file", "Logo upload must use multipart/form-data."));
            }

            IFormCollection form;
            try
            {
                form = await request.ReadFormAsync(cancellationToken);
            }
            catch (InvalidDataException)
            {
                return ToErrorResult(WebsiteCmsContractErrors.Validation("file", "Logo multipart form is invalid."));
            }

            var file = form.Files.GetFile("file");
            if (file is null)
            {
                return ToErrorResult(WebsiteCmsContractErrors.Validation("file", "Logo file is required."));
            }

            await using var stream = file.OpenReadStream();
            var upload = new WebsiteLogoAssetUpload(
                tenantId,
                file.FileName,
                file.ContentType,
                file.Length,
                stream);
            return ToResult(await handler.UploadLogoAsync(tenantId, upload, cancellationToken));
        })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceUploadLogoAsset")
            .WithSummary("Uploads a tenant logo asset into Website CMS storage.");

        group.MapGet("/sliders", async (Guid tenantId, WebsiteCmsHandler handler, CancellationToken cancellationToken) =>
            ToResult(await handler.ListSlidersAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceListSliders")
            .WithSummary("Lists homepage sliders from Website CMS persistence.");

        group.MapPost("/sliders", async (
            Guid tenantId,
            UpsertSliderRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToCreatedSliderResult(await handler.UpsertSliderAsync(tenantId, null, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceCreateSlider")
            .WithSummary("Creates a homepage slider in Website CMS persistence.");

        group.MapPut("/sliders/{slideId:guid}", async (
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.UpsertSliderAsync(tenantId, slideId, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceUpdateSlider")
            .WithSummary("Updates a homepage slider in Website CMS persistence.");

        group.MapDelete("/sliders/{slideId:guid}", async (
            Guid tenantId,
            Guid slideId,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.DeleteSliderAsync(tenantId, slideId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceDeleteSlider")
            .WithSummary("Disables a homepage slider in Website CMS persistence.");

        group.MapGet("/pages", async (Guid tenantId, WebsiteCmsHandler handler, CancellationToken cancellationToken) =>
            ToResult(await handler.ListPagesAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceListPages")
            .WithSummary("Lists website pages from Website CMS persistence.");

        group.MapGet("/pages/{pageKey}", async (
            Guid tenantId,
            string pageKey,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.GetPageAsync(tenantId, pageKey, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceGetPage")
            .WithSummary("Gets one website page from Website CMS persistence.");

        group.MapPut("/pages/{pageKey}", async (
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.UpsertPageAsync(tenantId, pageKey, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceUpsertPage")
            .WithSummary("Updates one website page in Website CMS persistence.");

        group.MapPost("/publish", async (Guid tenantId, WebsiteCmsHandler handler, CancellationToken cancellationToken) =>
            ToResult(await handler.PublishAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServicePublishWebsite")
            .WithSummary("Publishes the tenant website and records publish history.");

        group.MapGet("/publish-history", async (Guid tenantId, WebsiteCmsHandler handler, CancellationToken cancellationToken) =>
            ToResult(await handler.GetPublishHistoryAsync(tenantId, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceGetPublishHistory")
            .WithSummary("Gets website publish history from Website CMS persistence.");

        group.MapPost("/publish-history/export-requests", async (
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.RecordPublishHistoryExportAsync(tenantId, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceRecordPublishHistoryExport")
            .WithSummary("Records an audit intent for exporting Website CMS publish history.");

        group.MapGet("/publish-history/export-requests", async (
            Guid tenantId,
            int? limit,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.ListPublishHistoryExportsAsync(tenantId, limit, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceListPublishHistoryExports")
            .WithSummary("Gets recent Website CMS publish history export audit rows.");

        group.MapGet("/publish-history/{version}/diff", async (
            Guid tenantId,
            string version,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.GetPublishDiffAsync(tenantId, version, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceGetPublishDiff")
            .WithSummary("Gets read-only Website CMS publish diff metadata.");

        group.MapPost("/publish-history/{version}/rollback-requests", async (
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.RequestPublishRollbackAsync(tenantId, version, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceRequestPublishRollback")
            .WithSummary("Records a provider-free Website CMS publish rollback request intent.");

        group.MapGet("/publish-history/rollback-requests", async (
            Guid tenantId,
            int? limit,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.ListPublishRollbackRequestsAsync(tenantId, limit, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("WebsiteCmsServiceListPublishRollbackRequests")
            .WithSummary("Gets recent Website CMS rollback and restore audit rows.");

        group.MapPost("/publish-history/{version}/restore", async (
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            WebsiteCmsHandler handler,
            CancellationToken cancellationToken) => ToResult(await handler.RestorePublishSnapshotAsync(tenantId, version, request, cancellationToken)))
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("WebsiteCmsServiceRestorePublishSnapshot")
            .WithSummary("Restores Website CMS content from a stored publish snapshot.");

        endpoints.MapGet("/assets/tenants/{tenantId:guid}/logos/{fileName}", async (
            Guid tenantId,
            string fileName,
            [FromServices] IWebsiteLogoAssetStorage storage,
            CancellationToken cancellationToken) =>
        {
            var result = await storage.OpenLogoAsync(tenantId, fileName, cancellationToken);
            return result is null
                ? HttpResults.NotFound()
                : HttpResults.File(result.Content, result.ContentType);
        })
            .WithTags("Website CMS Assets")
            .WithName("WebsiteCmsServiceReadLogoAsset")
            .WithSummary("Returns a public tenant logo asset.");

        return endpoints;
    }

    private static IResult ToCreatedSliderResult(Result<SliderResponse> result)
    {
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Created($"/api/tenants/{result.Value.TenantId}/website/sliders/{result.Value.Id}", result.Value)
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
            "website_cms.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "website_cms.not_found" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status404NotFound, title: "Website CMS resource not found"),
            "website_cms.tenant_mismatch" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status403Forbidden, title: "Tenant scope mismatch"),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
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
                detail: "Clinic Admin role is required for tenant Website CMS endpoints.",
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
}
