using ApiGateway.Api.Endpoints;
using ApiGateway.Application.Tenants;
using ApiGateway.Application.WebsiteCms;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Domains;
using ClinicSaaS.Contracts.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ApiGateway.Tests;

/// <summary>
/// Contract test cho metadata route Website CMS tenant-scoped tai API Gateway.
/// </summary>
public sealed class WebsiteCmsGatewayEndpointMetadataTests
{
    private static readonly Guid GatewayHttpTestSlideId = Guid.Parse("11111111-2222-4333-8444-555555555555");

    /// <summary>
    /// Xac nhan cac route Website CMS co tenant scope, ClinicAdmin role va permission doc/ghi dung.
    /// </summary>
    [Fact]
    public void MapPhase4ContractEndpoints_RegistersWebsiteCmsRoutesWithExpectedSecurityMetadata()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddSingleton<ITenantServiceClient, ThrowingTenantServiceClient>();
        builder.Services.AddSingleton<IWebsiteCmsServiceClient, ThrowingWebsiteCmsServiceClient>();
        var app = builder.Build();

        app.MapPhase4ContractEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();
        var expectedRoutes = new (string Method, string Route, string Permission)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/settings", PermissionCodes.WebsiteCmsWrite),
            ("POST", "/api/tenants/{tenantId:guid}/website/assets/logos", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsRead),
            ("POST", "/api/tenants/{tenantId:guid}/website/sliders", PermissionCodes.WebsiteCmsWrite),
            ("PUT", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("DELETE", "/api/tenants/{tenantId:guid}/website/sliders/{slideId:guid}", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsRead),
            ("PUT", "/api/tenants/{tenantId:guid}/website/pages/{pageKey}", PermissionCodes.WebsiteCmsWrite),
            ("POST", "/api/tenants/{tenantId:guid}/website/publish", PermissionCodes.WebsiteCmsWrite),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/export-requests", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/{version}/diff", PermissionCodes.WebsiteCmsRead),
            ("GET", "/api/tenants/{tenantId:guid}/website/publish-history/rollback-requests", PermissionCodes.WebsiteCmsRead),
            ("POST", "/api/tenants/{tenantId:guid}/website/publish-history/{version}/rollback-requests", PermissionCodes.WebsiteCmsWrite)
        };

        foreach (var (method, route, permission) in expectedRoutes)
        {
            var endpoint = Assert.Single(
                endpoints,
                candidate => candidate.RoutePattern.RawText == route
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var permissionMetadata = endpoint.Metadata.GetMetadata<RequiredPermissionMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(permissionMetadata);
            Assert.Contains(permission, permissionMetadata.Permissions);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_MissingTenantHeader_ReturnsBadRequestWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/website/settings");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Fact]
    public async Task WebsiteCmsSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService()
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/website/settings");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-http");

        using var response = await fixture.Client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<WebsiteSettingsResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(tenantId, body.TenantId);
        Assert.Equal(1, fixture.WebsiteCmsClient.InvocationCount);
        Assert.Equal(tenantId, fixture.WebsiteCmsClient.LastTenantId);
        Assert.Equal("corr-http", fixture.WebsiteCmsClient.LastCorrelationId);
    }

    public static TheoryData<string, HttpMethod, string, HttpStatusCode> WebsiteCmsNonSettingsForwardingCases()
    {
        return new TheoryData<string, HttpMethod, string, HttpStatusCode>
        {
            { "ListSliders", HttpMethod.Get, "/sliders", HttpStatusCode.OK },
            { "UploadLogo", HttpMethod.Post, "/assets/logos", HttpStatusCode.OK },
            { "CreateSlider", HttpMethod.Post, "/sliders", HttpStatusCode.Created },
            { "UpdateSlider", HttpMethod.Put, $"/sliders/{GatewayHttpTestSlideId}", HttpStatusCode.OK },
            { "DeleteSlider", HttpMethod.Delete, $"/sliders/{GatewayHttpTestSlideId}", HttpStatusCode.OK },
            { "ListPages", HttpMethod.Get, "/pages", HttpStatusCode.OK },
            { "GetPage", HttpMethod.Get, "/pages/home", HttpStatusCode.OK },
            { "UpsertPage", HttpMethod.Put, "/pages/home", HttpStatusCode.OK },
            { "PublishWebsite", HttpMethod.Post, "/publish", HttpStatusCode.OK },
            { "GetPublishHistory", HttpMethod.Get, "/publish-history", HttpStatusCode.OK },
            { "RecordPublishHistoryExport", HttpMethod.Post, "/publish-history/export-requests", HttpStatusCode.OK },
            { "GetPublishDiff", HttpMethod.Get, "/publish-history/v1/diff", HttpStatusCode.OK },
            { "RequestPublishRollback", HttpMethod.Post, "/publish-history/v1/rollback-requests", HttpStatusCode.OK },
            { "RestorePublishSnapshot", HttpMethod.Post, "/publish-history/v1/restore", HttpStatusCode.OK }
        };
    }

    public static TheoryData<string, HttpMethod, string> WebsiteCmsNonSettingsGuardCases()
    {
        var cases = new TheoryData<string, HttpMethod, string>();

        foreach (var testCase in WebsiteCmsNonSettingsForwardingCases())
        {
            cases.Add((string)testCase[0], (HttpMethod)testCase[1], (string)testCase[2]);
        }

        return cases;
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_MissingTenantHeader_ReturnsBadRequestWithoutForwarding(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{tenantId}/website{routeSuffix}");
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_TenantHeaderMismatch_ReturnsForbiddenWithoutForwarding(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{routeTenantId}/website{routeSuffix}");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsGuardCases))]
    public async Task WebsiteCmsNonSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{tenantId}/website{routeSuffix}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add("X-Clinic-Role", RoleNames.OwnerSuperAdmin);
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.WebsiteCmsClient.InvocationCount);
    }

    [Theory]
    [MemberData(nameof(WebsiteCmsNonSettingsForwardingCases))]
    public async Task WebsiteCmsNonSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService(
        string expectedOperation,
        HttpMethod method,
        string routeSuffix,
        HttpStatusCode expectedStatusCode)
    {
        await using var fixture = await CreateGatewayFixtureAsync();
        var tenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(method, $"/api/tenants/{tenantId}/website{routeSuffix}");
        request.Headers.Add("X-Tenant-Id", tenantId.ToString());
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "corr-non-settings");
        request.Content = BuildWebsiteCmsRequestContent(expectedOperation);

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(expectedStatusCode, response.StatusCode);
        Assert.Equal(1, fixture.WebsiteCmsClient.InvocationCount);
        Assert.Equal(tenantId, fixture.WebsiteCmsClient.LastTenantId);
        Assert.Equal("corr-non-settings", fixture.WebsiteCmsClient.LastCorrelationId);
    }

    private static HttpContent? BuildWebsiteCmsRequestContent(string operation)
    {
        return operation switch
        {
            "CreateSlider" or "UpdateSlider" => JsonContent.Create(new UpsertSliderRequest(
                "Homepage hero",
                "Clinic website hero",
                "/assets/hero.webp",
                "Book now",
                "/booking",
                1,
                true)),
            "UploadLogo" => BuildLogoContent(),
            "UpsertPage" => JsonContent.Create(new UpsertWebsitePageRequest(
                [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Clinic" })],
                "draft")),
            "RecordPublishHistoryExport" => JsonContent.Create(new WebsitePublishHistoryExportRequest(
                "clinic-admin-ui",
                "publish-history.export.from.test",
                "csv")),
            "RequestPublishRollback" => JsonContent.Create(new WebsitePublishRollbackRequest(
                "clinic-admin-ui",
                "rollback.requested.from.test")),
            "RestorePublishSnapshot" => JsonContent.Create(new WebsitePublishRestoreRequest(
                "clinic-admin-ui",
                "restore.requested.from.test")),
            _ => null
        };
    }

    private static MultipartFormDataContent BuildLogoContent()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        content.Add(file, "file", "logo.png");
        return content;
    }

    private static async Task<GatewayFixture> CreateGatewayFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var websiteCmsClient = new RecordingWebsiteCmsServiceClient();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<ITenantServiceClient, ThrowingTenantServiceClient>();
        builder.Services.AddSingleton(websiteCmsClient);
        builder.Services.AddSingleton<IWebsiteCmsServiceClient>(provider =>
            provider.GetRequiredService<RecordingWebsiteCmsServiceClient>());
        var app = builder.Build();

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<ApiGateway.Api.Middleware.TenantContextMiddleware>();
        app.UseMiddleware<ApiGateway.Api.Middleware.AuthRbacPlaceholderMiddleware>();
        app.MapPhase4ContractEndpoints();

        await app.StartAsync();

        return new GatewayFixture(app, app.GetTestClient(), websiteCmsClient);
    }

    private sealed class ThrowingTenantServiceClient : ITenantServiceClient
    {
        public Task<HttpResponseMessage> CreateTenantAsync(
            CreateTenantRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListTenantsAsync(
            string? status,
            string? search,
            int? limit,
            int? offset,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetTenantByIdAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetPublicTenantStatusAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> UpdateTenantStatusAsync(
            Guid tenantId,
            UpdateTenantStatusRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListTenantDomainDnsSslStatesAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> RetryTenantDomainDnsAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetTenantDomainSslStatusAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> RequestTenantDomainSslIssuanceAsync(
            Guid tenantId,
            Guid domainId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerPlansAsync(string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerModulesAsync(string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerTenantPlanAssignmentsAsync(
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> ListOwnerAuditLogsAsync(
            string? severity,
            string? action,
            string? tenant,
            string? search,
            int? limit,
            int? offset,
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> GetOwnerPlatformSettingsAsync(
            string? ownerRole,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> UpdateOwnerPlatformSettingsAsync(
            UpdateOwnerPlatformSettingsRequest request,
            string? ownerRole,
            string? ownerActor,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> BulkChangeOwnerTenantPlansAsync(
            BulkChangeTenantPlanRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");


        public Task<HttpResponseMessage> GetTenantSystemSettingsAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");

        public Task<HttpResponseMessage> UpdateTenantSystemSettingsAsync(Guid tenantId, UpsertTenantSystemSettingsRequest request, string? correlationId, CancellationToken cancellationToken) => throw new NotSupportedException("Metadata test does not invoke Tenant Service client.");
    }

    private sealed class ThrowingWebsiteCmsServiceClient : IWebsiteCmsServiceClient
    {
        public Task<HttpResponseMessage> GetWebsiteSettingsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UploadLogoAsync(
            Guid tenantId,
            HttpContent content,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> CreateSliderAsync(
            Guid tenantId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpdateSliderAsync(
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> DeleteSliderAsync(
            Guid tenantId,
            Guid slideId,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> GetPageAsync(
            Guid tenantId,
            string pageKey,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> UpsertPageAsync(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> RecordPublishHistoryExportAsync(
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListPublishHistoryExportsAsync(
            Guid tenantId,
            int? limit,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> GetPublishDiffAsync(
            Guid tenantId,
            string version,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> RequestPublishRollbackAsync(
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> ListPublishRollbackRequestsAsync(
            Guid tenantId,
            int? limit,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");

        public Task<HttpResponseMessage> RestorePublishSnapshotAsync(
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Metadata test does not invoke Website CMS Service client.");
    }

    private sealed class RecordingWebsiteCmsServiceClient : IWebsiteCmsServiceClient
    {
        public int InvocationCount { get; private set; }

        public Guid? LastTenantId { get; private set; }

        public string? LastCorrelationId { get; private set; }

        public Task<HttpResponseMessage> GetWebsiteSettingsAsync(
            Guid tenantId,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsiteSettingsResponse(
                    tenantId,
                    "default",
                    null,
                    null,
                    new Dictionary<string, string>(),
                    new WebsiteContactInfo(null, null, null, null),
                    new Dictionary<string, string>(),
                    new WebsiteSeoMeta("Clinic", "Clinic website", []),
                    null,
                    DateTimeOffset.UtcNow)));
        }

        public Task<HttpResponseMessage> UpsertWebsiteSettingsAsync(
            Guid tenantId,
            UpsertWebsiteSettingsRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => throw new NotSupportedException("Gateway HTTP test only invokes settings read.");

        public Task<HttpResponseMessage> UploadLogoAsync(
            Guid tenantId,
            HttpContent content,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsiteLogoAssetResponse(
                    tenantId,
                    "logo.png",
                    $"/assets/tenants/{tenantId:D}/logos/logo.png",
                    "image/png",
                    3,
                    "sha256")));
        }

        public Task<HttpResponseMessage> ListSlidersAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            var slider = BuildSliderResponse(tenantId, GatewayHttpTestSlideId);
            return Task.FromResult(Record(tenantId, correlationId, new SliderListResponse([slider])));
        }

        public Task<HttpResponseMessage> CreateSliderAsync(
            Guid tenantId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            var response = Record(
                tenantId,
                correlationId,
                BuildSliderResponse(tenantId, GatewayHttpTestSlideId, request),
                HttpStatusCode.Created);
            response.Headers.Location = new Uri($"/api/tenants/{tenantId}/website/sliders/{GatewayHttpTestSlideId}", UriKind.Relative);

            return Task.FromResult(response);
        }

        public Task<HttpResponseMessage> UpdateSliderAsync(
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                BuildSliderResponse(tenantId, slideId, request)));
        }

        public Task<HttpResponseMessage> DeleteSliderAsync(
            Guid tenantId,
            Guid slideId,
            string? correlationId,
            CancellationToken cancellationToken)
            => Task.FromResult(Record(tenantId, correlationId, BuildSliderResponse(tenantId, slideId)));

        public Task<HttpResponseMessage> ListPagesAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            var page = BuildPageResponse(tenantId, "home");
            return Task.FromResult(Record(tenantId, correlationId, new WebsitePageListResponse([page])));
        }

        public Task<HttpResponseMessage> GetPageAsync(
            Guid tenantId,
            string pageKey,
            string? correlationId,
            CancellationToken cancellationToken)
            => Task.FromResult(Record(tenantId, correlationId, BuildPageResponse(tenantId, pageKey)));

        public Task<HttpResponseMessage> UpsertPageAsync(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
            => Task.FromResult(Record(tenantId, correlationId, BuildPageResponse(tenantId, pageKey, request)));

        public Task<HttpResponseMessage> PublishWebsiteAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishResponse(tenantId, "published", "v1", DateTimeOffset.UtcNow)));
        }

        public Task<HttpResponseMessage> GetPublishHistoryAsync(Guid tenantId, string? correlationId, CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishHistoryResponse([
                    new WebsitePublishHistoryItem("v1", "published", DateTimeOffset.UtcNow, "clinic-admin", true)
                ])));
        }

        public Task<HttpResponseMessage> RecordPublishHistoryExportAsync(
            Guid tenantId,
            WebsitePublishHistoryExportRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishHistoryExportResponse(
                    Guid.NewGuid(),
                    tenantId,
                    "recorded",
                    request.Format,
                    1,
                    request.RequestedBy,
                    request.AuditReason,
                    DateTimeOffset.UtcNow)));
        }

        public Task<HttpResponseMessage> ListPublishHistoryExportsAsync(
            Guid tenantId,
            int? limit,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishHistoryExportListResponse([
                    new WebsitePublishHistoryExportResponse(
                        Guid.NewGuid(),
                        tenantId,
                        "recorded",
                        "csv",
                        1,
                        "clinic-admin",
                        "export.audit.list",
                        DateTimeOffset.UtcNow)
                ])));
        }

        public Task<HttpResponseMessage> GetPublishDiffAsync(
            Guid tenantId,
            string version,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishDiffResponse(
                    version,
                    "v0",
                    [
                        new WebsitePublishDiffRow("version", "Version", "v0", version)
                    ])));
        }

        public Task<HttpResponseMessage> RequestPublishRollbackAsync(
            Guid tenantId,
            string version,
            WebsitePublishRollbackRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishRollbackResponse(
                    Guid.NewGuid(),
                    tenantId,
                    version,
                    "queued",
                    request.RequestedBy,
                    request.AuditReason,
                    DateTimeOffset.UtcNow)));
        }

        public Task<HttpResponseMessage> ListPublishRollbackRequestsAsync(
            Guid tenantId,
            int? limit,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishRollbackHistoryResponse([
                    new WebsitePublishRollbackResponse(
                        Guid.NewGuid(),
                        tenantId,
                        "v1",
                        "queued",
                        "clinic-admin",
                        "rollback.audit.list",
                        DateTimeOffset.UtcNow)
                ])));
        }

        public Task<HttpResponseMessage> RestorePublishSnapshotAsync(
            Guid tenantId,
            string version,
            WebsitePublishRestoreRequest request,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(Record(
                tenantId,
                correlationId,
                new WebsitePublishRestoreResponse(
                    Guid.NewGuid(),
                    tenantId,
                    version,
                    "completed",
                    true,
                    1,
                    1,
                    request.RequestedBy,
                    request.AuditReason,
                    DateTimeOffset.UtcNow)));
        }

        private HttpResponseMessage Record(
            Guid tenantId,
            string? correlationId,
            object? content = null,
            HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            InvocationCount++;
            LastTenantId = tenantId;
            LastCorrelationId = correlationId;

            return new HttpResponseMessage(statusCode)
            {
                Content = content is null ? null : JsonContent.Create(content)
            };
        }

        private static SliderResponse BuildSliderResponse(
            Guid tenantId,
            Guid slideId,
            UpsertSliderRequest? request = null)
        {
            return new SliderResponse(
                slideId,
                tenantId,
                request?.Title ?? "Homepage hero",
                request?.Subtitle ?? "Clinic website hero",
                request?.ImageUrl ?? "/assets/hero.webp",
                request?.CtaText ?? "Book now",
                request?.CtaUrl ?? "/booking",
                request?.Order ?? 1,
                request?.IsEnabled ?? true);
        }

        private static WebsitePageResponse BuildPageResponse(
            Guid tenantId,
            string pageKey,
            UpsertWebsitePageRequest? request = null)
        {
            return new WebsitePageResponse(
                tenantId,
                pageKey,
                request?.Sections ?? [new WebsitePageSection("hero", "HeroPrimary", new Dictionary<string, string> { ["title"] = "Clinic" })],
                request?.PublishStatus ?? "draft",
                DateTimeOffset.UtcNow);
        }
    }

    private sealed record GatewayFixture(
        WebApplication App,
        HttpClient Client,
        RecordingWebsiteCmsServiceClient WebsiteCmsClient) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
