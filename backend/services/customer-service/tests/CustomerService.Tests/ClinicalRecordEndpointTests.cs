using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Customer;
using CustomerService.Api.Endpoints;
using CustomerService.Application.ClinicalRecords;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Contract test HTTP boundary va migration shape cho EMR APSO, e-Prescribe va Attachments.
/// </summary>
public sealed class ClinicalRecordEndpointTests
{
    [Fact]
    public void MapClinicalRecordEndpoints_RegistersTenantScopedClinicAdminMetadata()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddScoped<ClinicalRecordHandler>();
        builder.Services.AddSingleton(Substitute.For<IClinicalRecordRepository>());
        var app = builder.Build();

        app.MapClinicalRecordEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToArray();

        var expectedRoutes = new (string Method, string Route)[]
        {
            ("GET", "/api/tenants/{tenantId:guid}/clinical-records/"),
            ("GET", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/"),
            ("PUT", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/sign"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/prescriptions"),
            ("POST", "/api/tenants/{tenantId:guid}/clinical-records/{recordId:guid}/attachments")
        };

        foreach (var (method, route) in expectedRoutes)
        {
            var endpoint = Assert.Single(
                endpoints,
                candidate => candidate.RoutePattern.RawText == route
                    && candidate.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
            var roleMetadata = endpoint.Metadata.GetMetadata<RequiredRoleMetadata>();
            var scopeMetadata = endpoint.Metadata.GetMetadata<TenantScopeMetadata>();

            Assert.NotNull(roleMetadata);
            Assert.Contains(RoleNames.ClinicAdmin, roleMetadata.Roles);
            Assert.NotNull(scopeMetadata);
            Assert.Equal(TenantEndpointScope.Tenant, scopeMetadata.Scope);
        }
    }

    [Fact]
    public async Task ClinicalRecordsRoute_MissingTenantHeader_ReturnsBadRequest()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var response = await fixture.Client.GetAsync($"/api/tenants/{tenantId}/clinical-records");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await fixture.Repository.DidNotReceive().ListRecordsAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ClinicalRecordsRoute_TenantHeaderMismatch_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var routeTenantId = Guid.NewGuid();
        var headerTenantId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{routeTenantId}/clinical-records");
        request.Headers.Add("X-Tenant-Id", headerTenantId.ToString());

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ClinicalRecordsRoute_PatientRoleHeaderOrJwt_ReturnsForbidden()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();

        using var headerRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records");
        headerRequest.Headers.Add("X-Tenant-Id", tenantId.ToString());
        headerRequest.Headers.Add("X-Clinic-Role", "patient");
        using var headerResponse = await fixture.Client.SendAsync(headerRequest);
        Assert.Equal(HttpStatusCode.Forbidden, headerResponse.StatusCode);

        using var jwtRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records");
        jwtRequest.Headers.Add("Authorization", $"Bearer {BuildUnsignedJwt(tenantId, "patient")}");
        using var jwtResponse = await fixture.Client.SendAsync(jwtRequest);
        Assert.Equal(HttpStatusCode.Forbidden, jwtResponse.StatusCode);

        await fixture.Repository.DidNotReceive().ListRecordsAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ClinicalRecordsRoutes_FullLifecycle_CreateUpdateRejectSignedAmendSignPrescribeAttach()
    {
        await using var fixture = await CreateFixtureAsync();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var draftDetail = CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.Draft, now);
        var signedDetail = draftDetail with
        {
            Status = ClinicalRecordStatusCodes.Signed,
            SignedBy = "BS. Tran Nam",
            SignedAtUtc = now.AddMinutes(5)
        };
        var amendedDetail = signedDetail with
        {
            Status = ClinicalRecordStatusCodes.Amended,
            AssessmentText = "Chan doan bo sung"
        };

        fixture.Repository.ListRecordsAsync(tenantId, patientId, 20, Arg.Any<CancellationToken>())
            .Returns([ToSummary(draftDetail)]);
        fixture.Repository.CreateRecordAsync(Arg.Any<CreateClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(draftDetail);
        fixture.Repository.GetRecordDetailAsync(tenantId, recordId, Arg.Any<CancellationToken>())
            .Returns(draftDetail, signedDetail, signedDetail, amendedDetail);
        fixture.Repository.SignRecordAsync(Arg.Any<SignClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(signedDetail);
        fixture.Repository.UpdateRecordAsync(Arg.Any<UpdateClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(amendedDetail);
        fixture.Repository.CreatePrescriptionAsync(Arg.Any<CreateClinicalPrescriptionModel>(), Arg.Any<CancellationToken>())
            .Returns(new ClinicalPrescriptionResponse(
                Guid.NewGuid(),
                tenantId,
                recordId,
                patientId,
                "BS. Tran Nam",
                "Tang huyet ap",
                [new ClinicalPrescriptionItemDto("Amlodipine 5mg", "1 vien", "1 lan/ngay", 30, "Sang sau an")],
                "Theo doi huyet ap",
                ClinicalPrescriptionStatusCodes.Active,
                now,
                now));
        fixture.Repository.CreateAttachmentAsync(Arg.Any<CreateClinicalRecordAttachmentModel>(), Arg.Any<CancellationToken>())
            .Returns(new ClinicalRecordAttachmentResponse(
                Guid.NewGuid(),
                tenantId,
                recordId,
                "ecg.pdf",
                "application/pdf",
                102400,
                "tenants/t1/emr/ecg.pdf",
                "diagnostic",
                "KTV. Tuan",
                now));

        using var listReq = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records?patientId={patientId}&limit=20");
        listReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        listReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        using var listRes = await fixture.Client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var listBody = await listRes.Content.ReadFromJsonAsync<ClinicalRecordListResponse>();
        Assert.NotNull(listBody);
        Assert.Single(listBody.Items);

        using var createReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records");
        createReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        createReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        createReq.Content = JsonContent.Create(new CreateClinicalRecordRequest(
            patientId,
            "VIS-001",
            "Kham Noi",
            "BS. Tran Nam",
            now,
            "draft",
            "A",
            "P",
            "S",
            "O",
            null));
        using var createRes = await fixture.Client.SendAsync(createReq);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        using var signReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/sign");
        signReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        signReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        signReq.Content = JsonContent.Create(new SignClinicalRecordRequest("BS. Tran Nam", "Ky hoan tat lan kham"));
        using var signRes = await fixture.Client.SendAsync(signReq);
        Assert.Equal(HttpStatusCode.OK, signRes.StatusCode);
        var signBody = await signRes.Content.ReadFromJsonAsync<ClinicalRecordDetailResponse>();
        Assert.Equal(ClinicalRecordStatusCodes.Signed, signBody?.Status);

        using var blockedEditReq = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/clinical-records/{recordId}");
        blockedEditReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        blockedEditReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        blockedEditReq.Content = JsonContent.Create(new UpdateClinicalRecordRequest("Kham Noi", "BS. Tran Nam", now, "A2", "P", "S", "O", IsAmendment: false, AuditReason: "Edit"));
        using var blockedEditRes = await fixture.Client.SendAsync(blockedEditReq);
        Assert.Equal(HttpStatusCode.Conflict, blockedEditRes.StatusCode);

        using var amendReq = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/clinical-records/{recordId}");
        amendReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        amendReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        amendReq.Content = JsonContent.Create(new UpdateClinicalRecordRequest("Kham Noi", "BS. Tran Nam", now, "Chan doan bo sung", "P", "S", "O", IsAmendment: true, AuditReason: "Cap nhat ket qua moi"));
        using var amendRes = await fixture.Client.SendAsync(amendReq);
        Assert.Equal(HttpStatusCode.OK, amendRes.StatusCode);
        var amendBody = await amendRes.Content.ReadFromJsonAsync<ClinicalRecordDetailResponse>();
        Assert.Equal(ClinicalRecordStatusCodes.Amended, amendBody?.Status);

        using var rxReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions");
        rxReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        rxReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        rxReq.Content = JsonContent.Create(new CreateClinicalPrescriptionRequest(
            "BS. Tran Nam",
            "Tang huyet ap",
            [new ClinicalPrescriptionItemDto("Amlodipine 5mg", "1 vien", "1 lan/ngay", 30, "Sang sau an")],
            "Theo doi huyet ap",
            "active",
            "Ke don dieu tri"));
        using var rxRes = await fixture.Client.SendAsync(rxReq);
        Assert.Equal(HttpStatusCode.Created, rxRes.StatusCode);

        using var attReq = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments");
        attReq.Headers.Add("X-Tenant-Id", tenantId.ToString());
        attReq.Headers.Add("X-Clinic-Role", RoleNames.ClinicAdmin);
        attReq.Content = JsonContent.Create(new CreateClinicalRecordAttachmentRequest(
            "ecg.pdf",
            "application/pdf",
            102400,
            "tenants/t1/emr/ecg.pdf",
            "diagnostic",
            "KTV. Tuan",
            "Dinh kem dien tam do"));
        using var attRes = await fixture.Client.SendAsync(attReq);
        Assert.Equal(HttpStatusCode.Created, attRes.StatusCode);
    }

    [Fact]
    public void Migration0010_ContainsRequiredTablesConstraintsIndexesAndIdempotentSeed()
    {
        var root = FindRepositoryRoot();
        var migrationPath = Path.Combine(
            root,
            "backend",
            "services",
            "customer-service",
            "src",
            "CustomerService.Infrastructure",
            "Migrations",
            "0010_create_patient_clinical_records_and_prescriptions.sql");

        var sql = File.ReadAllText(migrationPath);
        Assert.Contains("customer.patient_clinical_records", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("customer.patient_prescriptions", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("customer.patient_record_attachments", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_patient_clinical_records_tenant_patient_visit", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_patient_prescriptions_tenant_record", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_patient_record_attachments_tenant_record", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("b73f1d08-c105-4171-8e56-9b133c437de6", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ON CONFLICT", sql, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildUnsignedJwt(Guid tenantId, string role)
    {
        static string Encode(object payload) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        return $"{Encode(new { alg = "none", typ = "JWT" })}.{Encode(new { sub = Guid.NewGuid(), tenant_id = tenantId, role })}.";
    }

    private static string FindRepositoryRoot()
    {
        var current = AppContext.BaseDirectory;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (File.Exists(Path.Combine(current, "backend", "ClinicSaaS.Backend.sln")))
            {
                return current;
            }

            current = Directory.GetParent(current)?.FullName ?? string.Empty;
        }

        throw new InvalidOperationException("Repository root not found.");
    }

    private static ClinicalRecordSummaryResponse ToSummary(ClinicalRecordDetailResponse detail) => new(
        detail.Id,
        detail.TenantId,
        detail.PatientId,
        detail.PatientName,
        detail.VisitCode,
        detail.VisitSummary,
        detail.DoctorName,
        detail.VisitDate,
        detail.Status,
        detail.AssessmentText,
        detail.PlanText,
        detail.SubjectiveText,
        detail.ObjectiveText,
        detail.SignedBy,
        detail.SignedAtUtc,
        detail.CreatedAtUtc,
        detail.UpdatedAtUtc);

    private static ClinicalRecordDetailResponse CreateDetail(
        Guid tenantId,
        Guid patientId,
        Guid recordId,
        string status,
        DateTimeOffset now) => new(
        recordId,
        tenantId,
        patientId,
        "Nguyen Minh Anh",
        "VIS-001",
        "Kham Noi",
        "BS. Tran Nam",
        now,
        status,
        "A",
        "P",
        "S",
        "O",
        null,
        null,
        now,
        now,
        [],
        [],
        "postgresql-live");

    private static async Task<ClinicalRecordFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.WebHost.UseTestServer();
        var repository = Substitute.For<IClinicalRecordRepository>();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton(repository);
        builder.Services.AddScoped<ClinicalRecordHandler>();
        var app = builder.Build();

        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapClinicalRecordEndpoints();

        await app.StartAsync();
        return new ClinicalRecordFixture(app, app.GetTestClient(), repository);
    }

    private sealed record ClinicalRecordFixture(
        WebApplication App,
        HttpClient Client,
        IClinicalRecordRepository Repository) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }
}
