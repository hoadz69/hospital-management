using CatalogService.Application;
using CatalogService.Application.Services;
using CatalogService.Application.Staff;
using CatalogService.Domain.Entities;
using NSubstitute;
using Xunit;

namespace CatalogService.Tests;

public class CatalogHandlerTests
{
    private readonly IClinicServiceRepository _serviceRepo = Substitute.For<IClinicServiceRepository>();
    private readonly IStaffRepository _staffRepo = Substitute.For<IStaffRepository>();
    private readonly CatalogHandler _handler;

    public CatalogHandlerTests()
    {
        _handler = new CatalogHandler(_serviceRepo, _staffRepo);
    }

    [Fact]
    public async Task ListServices_ValidTenant_ReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var expected = new List<ClinicServiceEntity>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Kham tong quat" }
        };
        _serviceRepo.ListByTenantAsync(tenantId).Returns(expected);

        var result = await _handler.ListServicesAsync(tenantId);

        Assert.Single(result);
        Assert.Equal("Kham tong quat", result[0].Name);
    }

    [Fact]
    public async Task ListServices_EmptyTenant_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _handler.ListServicesAsync(Guid.Empty));
    }

    [Fact]
    public async Task CreateService_ValidInput_ReturnsEntity()
    {
        var tenantId = Guid.NewGuid();

        var result = await _handler.CreateServiceAsync(
            tenantId, "Nha khoa", "dental", "Lay cao rang", 45, 250000, "VND");

        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("Nha khoa", result.Name);
        Assert.Equal("active", result.Status);
        await _serviceRepo.Received(1).InsertAsync(Arg.Any<ClinicServiceEntity>());
    }

    [Fact]
    public async Task CreateService_EmptyName_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateServiceAsync(tenantId, "", "general", "desc", 30, 100000, "VND"));
    }

    [Fact]
    public async Task ListStaff_ValidTenant_ReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var expected = new List<StaffMemberEntity>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, FullName = "BS. Lan" }
        };
        _staffRepo.ListByTenantAsync(tenantId).Returns(expected);

        var result = await _handler.ListStaffAsync(tenantId);

        Assert.Single(result);
        Assert.Equal("BS. Lan", result[0].FullName);
    }

    [Fact]
    public async Task CreateStaff_ValidInput_ReturnsEntity()
    {
        var tenantId = Guid.NewGuid();

        var result = await _handler.CreateStaffAsync(
            tenantId, "BS. Huy", "doctor", "Tim mach", "0912345678", "huy@clinic.local");

        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("BS. Huy", result.FullName);
        Assert.Equal("active", result.Status);
        await _staffRepo.Received(1).InsertAsync(Arg.Any<StaffMemberEntity>());
    }

    [Fact]
    public async Task CreateStaff_EmptyName_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateStaffAsync(tenantId, "  ", "doctor", "spec", "phone", "email"));
    }
}
