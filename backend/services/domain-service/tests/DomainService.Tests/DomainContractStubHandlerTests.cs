using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Domains;
using DomainService.Application.Domains;
using Xunit;

namespace DomainService.Tests;

/// <summary>
/// Unit test nhỏ cho contract/stub handler của Domain Service.
/// </summary>
public sealed class DomainContractStubHandlerTests
{
    /// <summary>
    /// Xác nhận handler trả list domain khi tenant context khớp route.
    /// </summary>
    [Fact]
    public async Task ListDomainsAsync_TenantContextMatches_ReturnsPersistedItems()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var client = new FakeTenantDomainManagementClient();
        var handler = new DomainContractStubHandler(accessor, client);

        var result = await handler.ListDomainsAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(client.DomainId, item.Id);
        Assert.Equal("persisted.clinicos.local", item.NormalizedDomainName);
        Assert.Equal(tenantId, client.LastTenantId);
    }

    /// <summary>
    /// Xác nhận handler trả conflict có field detail khi domain đã bị chiếm trong stub.
    /// </summary>
    [Fact]
    public async Task RegisterDomainAsync_DomainTaken_ReturnsConflictFromTenantService()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var client = new FakeTenantDomainManagementClient
        {
            RegisterResult = Result<DomainResponse>.Failure(
                DomainContractErrors.Conflict("domainName", "Domain name is already registered."))
        };
        var handler = new DomainContractStubHandler(accessor, client);

        var result = await handler.RegisterDomainAsync(
            tenantId,
            new RegisterDomainRequest("taken.clinicos.local", "CustomDomain", true),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.conflict", result.Error.Code);
        Assert.Contains("domainName", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xac nhan public resolver stub derive tenant tu subdomain GUID an toan.
    /// </summary>
    [Fact]
    public async Task ResolveDomainAsync_ActiveDomain_ReturnsTenantIdAndNormalizedDomain()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(TenantContext.Empty);
        var client = new FakeTenantDomainManagementClient
        {
            ResolveResult = Result<ResolveDomainResponse>.Success(new ResolveDomainResponse(
                tenantId,
                "demo.clinicos.local",
                "demo.clinicos.local",
                "Active",
                true))
        };
        var handler = new DomainContractStubHandler(accessor, client);
        var domainName = $"{tenantId:N}.clinicos.local";

        var result = await handler.ResolveDomainAsync(domainName, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("demo.clinicos.local", result.Value.NormalizedDomainName);
        Assert.Equal("Active", result.Value.Status);
        Assert.True(result.Value.IsPrimary);
        Assert.Equal(domainName, client.LastDomainName);
    }

    /// <summary>
    /// Xac nhan resolver tra validation error khi query domain bi thieu.
    /// </summary>
    [Fact]
    public async Task ResolveDomainAsync_BlankDomain_ReturnsValidation()
    {
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(TenantContext.Empty);
        var client = new FakeTenantDomainManagementClient();
        var handler = new DomainContractStubHandler(accessor, client);

        var result = await handler.ResolveDomainAsync(" ", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Contains("domain", result.Error.Details!.Keys);
        Assert.Null(client.LastDomainName);
    }

    /// <summary>
    /// Xac nhan resolver khong map domain ngoai contract stub.
    /// </summary>
    [Fact]
    public async Task ResolveDomainAsync_UnknownDomain_ReturnsNotFound()
    {
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(TenantContext.Empty);
        var handler = new DomainContractStubHandler(accessor, new FakeTenantDomainManagementClient());

        var result = await handler.ResolveDomainAsync("unknown.example.test", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.not_found", result.Error.Code);
    }

    /// <summary>
    /// Xác nhận resolver tách port hợp lệ từ host public như <c>thucphamthuytrang.site:39173</c> trước khi gọi Tenant Service.
    /// </summary>
    /// <param name="rawHost">Host công khai trình duyệt gửi lên, có thể kèm port hoặc chữ hoa.</param>
    /// <returns>Task hoàn tất sau khi xác minh domain đã chuẩn hóa và tenantId trả về.</returns>
    [Theory]
    [InlineData("thucphamthuytrang.site")]
    [InlineData("thucphamthuytrang.site:39173")]
    [InlineData("THUCPHAMTHUYTRANG.SITE:443")]
    public async Task ResolveDomainAsync_CustomDomainWithOptionalPort_NormalizesAndResolvesTenant(string rawHost)
    {
        var eyeClinicTenantId = Guid.Parse("e1e00001-2026-4000-8000-000000000001");
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(TenantContext.Empty);
        var client = new FakeTenantDomainManagementClient
        {
            ResolveResult = Result<ResolveDomainResponse>.Success(new ResolveDomainResponse(
                eyeClinicTenantId,
                "thucphamthuytrang.site",
                "thucphamthuytrang.site",
                "Active",
                true))
        };
        var handler = new DomainContractStubHandler(accessor, client);

        var result = await handler.ResolveDomainAsync(rawHost, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(eyeClinicTenantId, result.Value!.TenantId);
        Assert.Equal("thucphamthuytrang.site", client.LastDomainName);
    }

    /// <summary>
    /// Xác nhận resolver từ chối host kèm scheme hoặc port không hợp lệ.
    /// </summary>
    /// <param name="invalidHost">Chuỗi host sai định dạng.</param>
    /// <returns>Task hoàn tất sau khi xác minh trả lỗi validation và không gọi Tenant Service.</returns>
    [Theory]
    [InlineData("https://thucphamthuytrang.site/path")]
    [InlineData("thucphamthuytrang.site:abc")]
    [InlineData("thucphamthuytrang.site:0")]
    [InlineData("thucphamthuytrang.site:70000")]
    [InlineData(":39173")]
    public async Task ResolveDomainAsync_InvalidSchemeOrPort_ReturnsValidation(string invalidHost)
    {
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(TenantContext.Empty);
        var client = new FakeTenantDomainManagementClient();
        var handler = new DomainContractStubHandler(accessor, client);

        var result = await handler.ResolveDomainAsync(invalidHost, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("domains.validation", result.Error.Code);
        Assert.Null(client.LastDomainName);
    }

    private sealed class FakeTenantDomainManagementClient : ITenantDomainResolverClient, ITenantDomainManagementClient
    {
        public string? LastDomainName { get; private set; }

        public Guid? LastTenantId { get; private set; }

        public Guid DomainId { get; } = Guid.NewGuid();

        public Result<ResolveDomainResponse> ResolveResult { get; init; } =
            Result<ResolveDomainResponse>.Failure(DomainContractErrors.NotFound);

        public Result<DomainResponse>? RegisterResult { get; init; }

        public Task<Result<DomainListResponse>> ListDomainsAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(Result<DomainListResponse>.Success(new DomainListResponse(
            [
                BuildDomain(tenantId)
            ])));
        }

        public Task<Result<DomainResponse>> GetDomainAsync(
            Guid tenantId,
            Guid domainId,
            CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(domainId == DomainId
                ? Result<DomainResponse>.Success(BuildDomain(tenantId))
                : Result<DomainResponse>.Failure(DomainContractErrors.NotFound));
        }

        public Task<Result<DomainResponse>> RegisterDomainAsync(
            Guid tenantId,
            RegisterDomainRequest request,
            CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(RegisterResult ?? Result<DomainResponse>.Success(BuildDomain(tenantId)));
        }

        public Task<Result<DomainVerificationResponse>> VerifyDomainAsync(
            Guid tenantId,
            Guid domainId,
            CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(Result<DomainVerificationResponse>.Success(new DomainVerificationResponse(
                domainId,
                "pending",
                "pending",
                DateTimeOffset.UtcNow.AddMinutes(2),
                "Domain verification state was read from Tenant Service.")));
        }

        public Task<Result<DomainPublishResponse>> PublishAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            LastTenantId = tenantId;
            return Task.FromResult(Result<DomainPublishResponse>.Success(new DomainPublishResponse(
                tenantId,
                "queued",
                "persisted.clinicos.local",
                DateTimeOffset.UtcNow)));
        }

        public Task<Result<ResolveDomainResponse>> ResolveDomainAsync(
            string domainName,
            CancellationToken cancellationToken)
        {
            LastDomainName = domainName;
            return Task.FromResult(ResolveResult);
        }

        private DomainResponse BuildDomain(Guid tenantId)
            => new(
                DomainId,
                tenantId,
                "persisted.clinicos.local",
                "persisted.clinicos.local",
                "Custom",
                "pending",
                true,
                "pending",
                "cname.clinicos.local",
                null,
                DateTimeOffset.UtcNow,
                "Domain is waiting for DNS propagation and SSL provisioning.");
    }
}
