using ApiGateway.Application.Domains;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.Templates;
using ApiGateway.Application.WebsiteCms;
using System.Net.Http.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using ClinicSaaS.Contracts.Templates;
using ClinicSaaS.Contracts.WebsiteCms;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Mvc;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway contract/stub routes cho Phase 4 Wave A, giúp FE ghép endpoint shape trước khi forward thật.
/// </summary>
public static class Phase4ContractEndpoints
{

    /// <summary>
    /// Map Domain, Template và Website CMS contract routes tại gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder của API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map các route contract Phase 4.</returns>
    public static IEndpointRouteBuilder MapPhase4ContractEndpoints(this IEndpointRouteBuilder endpoints)
    {
        MapDomainContract(endpoints);
        MapTemplateContract(endpoints);
        MapWebsiteCmsContract(endpoints);

        return endpoints;
    }

    private static void MapDomainContract(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}")
            .WithTags("Phase 4 Domain Contract")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(TenantRouteGuardFilters.EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(TenantRouteGuardFilters.RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/domains", async (
            Guid tenantId,
            [FromServices] ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await tenantServiceClient.ListTenantDomainDnsSslStatesAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("ApiGatewayPhase4ListDomains")
            .WithSummary("Forwards tenant domain requests to Domain Service.");

        group.MapGet("/domains/{domainId:guid}", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await domainServiceClient.GetDomainAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("ApiGatewayPhase4GetDomain")
            .WithSummary("Forwards get domain requests to Domain Service.");

        group.MapPost("/domains", async (
            Guid tenantId,
            RegisterDomainRequest request,
            [FromServices] IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await domainServiceClient.RegisterDomainAsync(
                    tenantId,
                    JsonContent.Create(request),
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("ApiGatewayPhase4RegisterDomain")
            .WithSummary("Forwards domain register requests to Domain Service.");

        group.MapPost("/domains/{domainId:guid}/verify", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await domainServiceClient.VerifyDomainAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("ApiGatewayPhase4VerifyDomain")
            .WithSummary("Forwards DNS verify requests to Domain Service.");

        group.MapGet("/domains/{domainId:guid}/verify-status", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await domainServiceClient.GetVerifyStatusAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("ApiGatewayPhase4GetDomainVerifyStatus")
            .WithSummary("Forwards DNS verify polling requests to Domain Service.");

        group.MapPost("/domains/{domainId:guid}/dns-retry", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await tenantServiceClient.RetryTenantDomainDnsAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("ApiGatewayPhase4RetryDomainDns")
            .WithSummary("Forwards DNS retry requests to Tenant Service persistence.");

        group.MapGet("/domains/{domainId:guid}/ssl-status", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await tenantServiceClient.GetTenantDomainSslStatusAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsRead)
            .WithName("ApiGatewayPhase4GetDomainSslStatus")
            .WithSummary("Forwards tenant domain SSL status requests to Domain Service.");

        group.MapPost("/domains/{domainId:guid}/ssl-request", async (
            Guid tenantId,
            Guid domainId,
            [FromServices] ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await tenantServiceClient.RequestTenantDomainSslIssuanceAsync(
                    tenantId,
                    domainId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("ApiGatewayPhase4RequestDomainSslIssuance")
            .WithSummary("Forwards safe SSL pending-state requests to Tenant Service persistence.");

        group.MapPost("/publish", async (
            Guid tenantId,
            [FromServices] IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await domainServiceClient.PublishAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.DomainsWrite)
            .WithName("ApiGatewayPhase4PublishDomain")
            .WithSummary("Forwards tenant website publish requests to Domain Service.");
    }

    private static void MapTemplateContract(IEndpointRouteBuilder endpoints)
    {
        var templates = endpoints.MapGroup("/api/templates")
            .WithTags("Phase 4 Template Contract")
            .AddEndpointFilter(TenantRouteGuardFilters.RequireOwnerWhenRoleIsPresentAsync)
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin);

        templates.MapGet("/", async (
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.ListTemplatesAsync(
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4ListTemplates")
            .WithSummary("Forwards Template Service registry requests through API Gateway.");

        templates.MapGet("/{templateKey}", async (
            string templateKey,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.GetTemplateAsync(
                    templateKey,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4GetTemplate")
            .WithSummary("Forwards Template Service detail requests through API Gateway.");

        var ownerTemplates = endpoints.MapGroup("/api/owner/tenants/{tenantId:guid}/template")
            .WithTags("Phase 4 Owner Template Contract")
            .AllowPlatformScope()
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync);

        ownerTemplates.MapPost("/apply", async (
            Guid tenantId,
            OwnerApplyTemplateRequest request,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.ApplyTemplateAsOwnerAsync(
                    tenantId,
                    request,
                    GetOwnerRole(httpContext),
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesWrite)
            .WithName("ApiGatewayPhase4OwnerApplyTemplate")
            .WithSummary("Forwards Owner Super Admin template apply requests to Template Service.");

        var tenantTemplates = endpoints.MapGroup("/api/tenants/{tenantId:guid}/template")
            .WithTags("Phase 4 Template Contract")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        tenantTemplates.MapGet("/registry", async (
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.ListTemplatesAsync(
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4TenantListTemplates")
            .WithSummary("Forwards Clinic Admin tenant-scoped template registry reads to Template Service.");

        tenantTemplates.MapGet("/registry/{templateKey}", async (
            string templateKey,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.GetTemplateAsync(
                    templateKey,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4TenantGetTemplate")
            .WithSummary("Forwards Clinic Admin tenant-scoped template detail reads to Template Service.");

        tenantTemplates.MapPost("/apply", async (
            Guid tenantId,
            ApplyTemplateRequest request,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.ApplyTemplateAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesWrite)
            .WithName("ApiGatewayPhase4ApplyTemplate")
            .WithSummary("Forwards Clinic Admin template apply requests to Template Service.");

        tenantTemplates.MapGet("/active", async (
            Guid tenantId,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.GetActiveTemplateAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4GetActiveTemplate")
            .WithSummary("Forwards active template requests to Template Service.");

        tenantTemplates.MapPost("/preview-diff", async (
            Guid tenantId,
            ApplyTemplateRequest request,
            [FromServices] ITemplateServiceClient templateServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await templateServiceClient.PreviewDiffAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.TemplatesRead)
            .WithName("ApiGatewayPhase4PreviewTemplateDiff")
            .WithSummary("Forwards Template Service diff preview requests through API Gateway.");
    }

    private static void MapWebsiteCmsContract(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tenants/{tenantId:guid}/website")
            .WithTags("Phase 4 Website CMS Contract")
            .RequireTenantContext()
            .RequireRole(RoleNames.ClinicAdmin)
            .AddEndpointFilter(EnsureTenantRouteMatchesContextAsync)
            .AddEndpointFilter(RequireClinicAdminWhenRoleIsPresentAsync);

        group.MapGet("/settings", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.GetWebsiteSettingsAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4GetWebsiteSettings")
            .WithSummary("Forwards Website CMS settings requests to WebsiteCmsService.");

        group.MapPut("/settings", async (
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.UpsertWebsiteSettingsAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4UpsertWebsiteSettings")
            .WithSummary("Forwards Website CMS settings updates to WebsiteCmsService.");

        group.MapPost("/assets/logos", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                if (!httpContext.Request.HasFormContentType)
                {
                    return HttpResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = ["Logo upload must use multipart/form-data."]
                    });
                }

                IFormCollection form;
                try
                {
                    form = await httpContext.Request.ReadFormAsync(cancellationToken);
                }
                catch (InvalidDataException)
                {
                    return HttpResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = ["Logo multipart form is invalid."]
                    });
                }

                var file = form.Files.GetFile("file");
                if (file is null)
                {
                    return HttpResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["file"] = ["Logo file is required."]
                    });
                }

                using var content = new MultipartFormDataContent();
                await using var stream = file.OpenReadStream();
                var fileContent = new StreamContent(stream);
                if (!string.IsNullOrWhiteSpace(file.ContentType)
                    && System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(file.ContentType, out var mediaType))
                {
                    fileContent.Headers.ContentType = mediaType;
                }

                content.Add(fileContent, "file", file.FileName);
                using var response = await websiteCmsServiceClient.UploadLogoAsync(
                    tenantId,
                    content,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4UploadWebsiteLogo")
            .WithSummary("Forwards Website CMS logo upload requests to WebsiteCmsService.");

        group.MapGet("/sliders", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.ListSlidersAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4ListSliders")
            .WithSummary("Forwards Website CMS slider list requests to WebsiteCmsService.");

        group.MapPost("/sliders", async (
            Guid tenantId,
            UpsertSliderRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.CreateSliderAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4CreateSlider")
            .WithSummary("Forwards Website CMS slider create requests to WebsiteCmsService.");

        group.MapPut("/sliders/{slideId:guid}", async (
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.UpdateSliderAsync(
                    tenantId,
                    slideId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4UpdateSlider")
            .WithSummary("Forwards Website CMS slider updates to WebsiteCmsService.");

        group.MapDelete("/sliders/{slideId:guid}", async (
            Guid tenantId,
            Guid slideId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.DeleteSliderAsync(
                    tenantId,
                    slideId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4DeleteSlider")
            .WithSummary("Forwards Website CMS slider delete requests to WebsiteCmsService.");

        group.MapGet("/pages", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.ListPagesAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4ListPages")
            .WithSummary("Forwards Website CMS page list requests to WebsiteCmsService.");

        group.MapGet("/pages/{pageKey}", async (
            Guid tenantId,
            string pageKey,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.GetPageAsync(
                    tenantId,
                    pageKey,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4GetPage")
            .WithSummary("Forwards Website CMS page detail requests to WebsiteCmsService.");

        group.MapPut("/pages/{pageKey}", async (
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.UpsertPageAsync(
                    tenantId,
                    pageKey,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4UpsertPage")
            .WithSummary("Forwards Website CMS page updates to WebsiteCmsService.");

        group.MapPost("/publish", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.PublishWebsiteAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4PublishWebsiteCms")
            .WithSummary("Forwards Website CMS publish requests to WebsiteCmsService.");

        group.MapGet("/publish-history", async (
            Guid tenantId,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.GetPublishHistoryAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4GetPublishHistory")
            .WithSummary("Forwards Website CMS publish history requests to WebsiteCmsService.");

        group.MapPost("/publish-history/export-requests", async (
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.RecordPublishHistoryExportAsync(
                    tenantId,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4RecordPublishHistoryExport")
            .WithSummary("Forwards Website CMS publish history export audit requests to WebsiteCmsService.");

        group.MapGet("/publish-history/export-requests", async (
            Guid tenantId,
            int? limit,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.ListPublishHistoryExportsAsync(
                    tenantId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4ListPublishHistoryExports")
            .WithSummary("Forwards Website CMS publish history export audit list requests to WebsiteCmsService.");

        group.MapGet("/publish-history/{version}/diff", async (
            Guid tenantId,
            string version,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.GetPublishDiffAsync(
                    tenantId,
                    version,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4GetPublishDiff")
            .WithSummary("Forwards Website CMS publish diff metadata requests to WebsiteCmsService.");

        group.MapPost("/publish-history/{version}/rollback-requests", async (
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.RequestPublishRollbackAsync(
                    tenantId,
                    version,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4RequestPublishRollback")
            .WithSummary("Forwards Website CMS rollback request intents to WebsiteCmsService.");

        group.MapGet("/publish-history/rollback-requests", async (
            Guid tenantId,
            int? limit,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.ListPublishRollbackRequestsAsync(
                    tenantId,
                    limit,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsRead)
            .WithName("ApiGatewayPhase4ListPublishRollbackRequests")
            .WithSummary("Forwards Website CMS rollback and restore audit list requests to WebsiteCmsService.");

        group.MapPost("/publish-history/{version}/restore", async (
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            [FromServices] IWebsiteCmsServiceClient websiteCmsServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                using var response = await websiteCmsServiceClient.RestorePublishSnapshotAsync(
                    tenantId,
                    version,
                    request,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .RequirePermission(PermissionCodes.WebsiteCmsWrite)
            .WithName("ApiGatewayPhase4RestorePublishSnapshot")
            .WithSummary("Forwards Website CMS restore requests to WebsiteCmsService.");
    }

    private static DomainResponse BuildDomain(Guid tenantId, Guid domainId, string? domainName = null, bool isPrimary = true)
    {
        var resolvedDomain = string.IsNullOrWhiteSpace(domainName) ? BuildDomainName(tenantId) : domainName;

        return new DomainResponse(
            domainId,
            tenantId,
            resolvedDomain,
            resolvedDomain.Trim().TrimEnd('.').ToLowerInvariant(),
            "DefaultSubdomain",
            "Pending",
            isPrimary,
            "Pending",
            "cname.clinicos.local",
            null,
            DateTimeOffset.UtcNow,
            "Gateway contract stub: Domain Service forwarding is pending.");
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

    private static ValueTask<object?> RequireOwnerWhenRoleIsPresentAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetRequiredService<IUserContextAccessor>().Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (!userContext.IsAuthenticated || !userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated Owner Super Admin JWT is required for tenant domain DNS/SSL endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Owner role required"));
            }

            return next(context);
        }

        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var headerHasRole = !string.IsNullOrWhiteSpace(ownerRoleHeader);
        var headerIsOwner = IsOwnerRole(ownerRoleHeader);

        if ((headerHasRole && !headerIsOwner)
            || (userContext.Roles.Count > 0 && !userContext.HasRole(RoleNames.OwnerSuperAdmin)))
        {
            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Owner Super Admin role is required for tenant domain DNS/SSL endpoints.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Owner role required"));
        }

        return next(context);
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (userContext is { IsAuthenticated: true } && userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return next(context);
            }

            return ValueTask.FromResult<object?>(HttpResults.Problem(
                detail: "Authenticated Owner Super Admin JWT is required for tenant template apply.",
                statusCode: StatusCodes.Status403Forbidden,
                title: "Owner role required"));
        }

        var ownerRoleHeader = GetOwnerRole(httpContext);
        if (IsOwnerRole(ownerRoleHeader) || userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true)
        {
            return next(context);
        }

        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant template apply.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static string? GetOwnerRole(HttpContext httpContext)
    {
        if (ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext))
        {
            var header = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header;
            }
        }

        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        return userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true
            ? RoleNames.OwnerSuperAdmin
            : null;
    }

    private static bool IsOwnerRole(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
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
            if (!userContext.IsAuthenticated || !userContext.HasRole(RoleNames.ClinicAdmin))
            {
                return ValueTask.FromResult<object?>(HttpResults.Problem(
                    detail: "Authenticated Clinic Admin JWT is required for tenant Website CMS endpoints.",
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Clinic role required"));
            }

            return next(context);
        }

        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();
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

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (response.Headers.Location is not null)
        {
            httpContext.Response.Headers.Location = response.Headers.Location.ToString();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return HttpResults.Content(body, contentType, statusCode: (int)response.StatusCode);
    }

    private static DomainVerificationResponse BuildVerification(Guid domainId)
    {
        return new DomainVerificationResponse(
            domainId,
            "Pending",
            "Pending",
            DateTimeOffset.UtcNow.AddMinutes(2),
            "Gateway contract stub accepted DNS verify request.");
    }

    private static string BuildDomainName(Guid tenantId) => $"{tenantId.ToString("N")[..8]}.clinicos.local";

    private static TemplateSummaryResponse BuildTemplateSummary()
    {
        return new TemplateSummaryResponse(
            "dental",
            "Dental Care",
            "Dental",
            "/assets/templates/dental-preview.webp",
            ["full", "style-only", "content-only"]);
    }

    private static TemplateDetailResponse BuildTemplateDetail(string templateKey)
    {
        return new TemplateDetailResponse(
            templateKey,
            templateKey.Equals("dental", StringComparison.OrdinalIgnoreCase) ? "Dental Care" : "General Clinic",
            templateKey.Equals("dental", StringComparison.OrdinalIgnoreCase) ? "Dental" : "General",
            "Gateway contract stub for template preview.",
            $"/assets/templates/{templateKey}-preview.webp",
            ["full", "style-only", "content-only"],
            ["heroSlider", "services", "doctors"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0E7C86",
                ["secondary"] = "#2563EB",
                ["radius"] = "8px"
            });
    }

    private static WebsiteSettingsResponse BuildSettings(Guid tenantId)
    {
        return new WebsiteSettingsResponse(
            tenantId,
            "dental",
            "/assets/demo/logo.svg",
            "/assets/demo/favicon.ico",
            new Dictionary<string, string>
            {
                ["primary"] = "#0E7C86",
                ["secondary"] = "#2563EB"
            },
            new WebsiteContactInfo("1900-0000", "hello@demo.clinicos.local", "123 Clinic Street", null),
            new Dictionary<string, string> { ["facebook"] = "https://social.example/clinic" },
            new WebsiteSeoMeta("Demo Clinic", "Gateway contract stub for Website CMS.", ["clinic", "healthcare"]),
            "demo.clinicos.local",
            DateTimeOffset.UtcNow);
    }

    private static SliderResponse BuildSlider(Guid tenantId, Guid slideId, UpsertSliderRequest? request = null)
    {
        return new SliderResponse(
            slideId,
            tenantId,
            request?.Title ?? "Chăm sóc sức khỏe toàn diện",
            request?.Subtitle ?? "Đặt lịch nhanh với đội ngũ bác sĩ giàu kinh nghiệm.",
            request?.ImageUrl ?? "/assets/demo/slider-1.webp",
            request?.CtaText ?? "Đặt lịch",
            request?.CtaUrl ?? "/booking",
            request?.Order ?? 1,
            request?.IsEnabled ?? true);
    }

    private static WebsitePageResponse BuildPage(Guid tenantId, string pageKey)
    {
        return new WebsitePageResponse(
            tenantId,
            pageKey,
            [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Demo Clinic" })],
            "draft",
            DateTimeOffset.UtcNow);
    }
}
