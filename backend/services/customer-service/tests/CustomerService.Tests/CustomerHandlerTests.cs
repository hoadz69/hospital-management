using CustomerService.Application;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

public class CustomerHandlerTests
{
    private readonly IPatientRepository _repo = Substitute.For<IPatientRepository>();
    private readonly CustomerHandler _handler;

    public CustomerHandlerTests()
    {
        _handler = new CustomerHandler(_repo);
    }

    [Fact]
    public async Task ListPatients_ValidTenant_ReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var expected = new List<PatientEntity>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, FullName = "Nguyen Van A" }
        };
        _repo.ListByTenantAsync(tenantId).Returns(expected);

        var result = await _handler.ListPatientsAsync(tenantId);

        Assert.Single(result);
        Assert.Equal("Nguyen Van A", result[0].FullName);
    }

    [Fact]
    public async Task ListPatients_EmptyTenant_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _handler.ListPatientsAsync(Guid.Empty));
    }

    [Fact]
    public async Task CreatePatient_ValidInput_ReturnsEntity()
    {
        var tenantId = Guid.NewGuid();

        var result = await _handler.CreatePatientAsync(
            tenantId, "Tran B", "female", new DateOnly(1990, 5, 15),
            "0901234567", "b@email.com", "123 ABC");

        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("Tran B", result.FullName);
        Assert.Equal("active", result.Status);
        await _repo.Received(1).InsertAsync(Arg.Any<PatientEntity>());
    }

    [Fact]
    public async Task CreatePatient_EmptyName_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreatePatientAsync(
                Guid.NewGuid(), "", "male", new DateOnly(1990, 1, 1),
                "0901234567", "", ""));
    }

    [Fact]
    public async Task CreatePatient_EmptyPhone_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreatePatientAsync(
                Guid.NewGuid(), "Name", "male", new DateOnly(1990, 1, 1),
                "", "", ""));
    }
}
