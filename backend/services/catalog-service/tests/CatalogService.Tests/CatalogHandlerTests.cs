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
    public async Task UpdateService_ExistingService_UpdatesAllowedFields()
    {
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow.AddDays(-7);
        _serviceRepo.GetByIdAsync(tenantId, serviceId).Returns(new ClinicServiceEntity
        {
            Id = serviceId,
            TenantId = tenantId,
            Name = "Kham cu",
            Category = "general",
            Description = "Mo ta cu",
            DurationMinutes = 30,
            Price = 100000,
            Currency = "VND",
            Status = "active",
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        });

        var result = await _handler.UpdateServiceAsync(
            tenantId,
            serviceId,
            " Kham moi ",
            "specialist",
            "Mo ta moi",
            45,
            250000,
            "USD",
            "inactive");

        Assert.NotNull(result);
        Assert.Equal(serviceId, result.Id);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("Kham moi", result.Name);
        Assert.Equal("specialist", result.Category);
        Assert.Equal("Mo ta moi", result.Description);
        Assert.Equal(45, result.DurationMinutes);
        Assert.Equal(250000, result.Price);
        Assert.Equal("USD", result.Currency);
        Assert.Equal("inactive", result.Status);
        Assert.Equal(createdAt, result.CreatedAt);
        await _serviceRepo.Received(1).UpdateAsync(Arg.Is<ClinicServiceEntity>(entity => entity.Id == serviceId));
    }

    [Fact]
    public async Task UpdateService_MissingService_ReturnsNullWithoutUpdating()
    {
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        _serviceRepo.GetByIdAsync(tenantId, serviceId).Returns((ClinicServiceEntity?)null);

        var result = await _handler.UpdateServiceAsync(
            tenantId,
            serviceId,
            "Kham moi",
            "general",
            "Mo ta",
            30,
            100000,
            "VND",
            "active");

        Assert.Null(result);
        await _serviceRepo.DidNotReceive().UpdateAsync(Arg.Any<ClinicServiceEntity>());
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

    [Fact]
    public async Task UpdateStaff_ExistingStaff_UpdatesAllowedFields()
    {
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow.AddDays(-10);
        _staffRepo.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Cu",
            Role = "doctor",
            Specialization = "Noi tong quat",
            Phone = "0901000000",
            Email = "old@clinic.local",
            Status = "active",
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        });

        var result = await _handler.UpdateStaffAsync(
            tenantId,
            staffId,
            " BS. Moi ",
            "therapist",
            "Phuc hoi chuc nang",
            "0901999888",
            "new@clinic.local",
            "on_leave");

        Assert.NotNull(result);
        Assert.Equal(staffId, result.Id);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("BS. Moi", result.FullName);
        Assert.Equal("therapist", result.Role);
        Assert.Equal("Phuc hoi chuc nang", result.Specialization);
        Assert.Equal("0901999888", result.Phone);
        Assert.Equal("new@clinic.local", result.Email);
        Assert.Equal("on_leave", result.Status);
        Assert.Equal(createdAt, result.CreatedAt);
        await _staffRepo.Received(1).UpdateAsync(Arg.Is<StaffMemberEntity>(entity => entity.Id == staffId));
    }

    [Fact]
    public async Task UpdateStaff_MissingStaff_ReturnsNullWithoutUpdating()
    {
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        _staffRepo.GetByIdAsync(tenantId, staffId).Returns((StaffMemberEntity?)null);

        var result = await _handler.UpdateStaffAsync(
            tenantId,
            staffId,
            "BS. Moi",
            "doctor",
            "Tim mach",
            "0901999888",
            "new@clinic.local",
            "active");

        Assert.Null(result);
        await _staffRepo.DidNotReceive().UpdateAsync(Arg.Any<StaffMemberEntity>());
    }

    [Fact]
    public async Task ReplaceStaffSchedule_ExistingStaff_ReplacesScheduleAndAssignments()
    {
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        _staffRepo.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Lan",
            Role = "doctor",
            Status = "active"
        });
        _serviceRepo.GetByIdAsync(tenantId, serviceId).Returns(new ClinicServiceEntity
        {
            Id = serviceId,
            TenantId = tenantId,
            Name = "Kham tong quat",
            Status = "active"
        });

        var schedule = new[]
        {
            new StaffWorkScheduleEntity
            {
                DayOfWeek = 1,
                StartTime = "08:00",
                EndTime = "12:00",
                IsAvailable = true
            },
            new StaffWorkScheduleEntity
            {
                DayOfWeek = 2,
                StartTime = "",
                EndTime = "",
                IsAvailable = false
            }
        };

        var result = await _handler.ReplaceStaffScheduleAsync(tenantId, staffId, schedule, [serviceId]);

        Assert.NotNull(result);
        Assert.Equal(staffId, result.Id);
        Assert.Equal(2, result.Schedule.Count);
        Assert.Equal(serviceId, Assert.Single(result.AssignedServices));
        await _staffRepo.Received(1).ReplaceScheduleAsync(
            tenantId,
            staffId,
            Arg.Is<IReadOnlyList<StaffWorkScheduleEntity>>(items =>
                items.Count == 2 && items.All(item => item.TenantId == tenantId && item.StaffId == staffId)),
            Arg.Is<IReadOnlyList<Guid>>(items => items.SequenceEqual(new[] { serviceId })),
            Arg.Is<StaffScheduleAuditEntry?>(audit =>
                audit != null
                && audit.TenantId == tenantId
                && audit.StaffId == staffId
                && audit.ActionType == "replace-schedule"
                && audit.ScheduleDayCount == 2
                && audit.AssignedServiceCount == 1));
    }

    [Fact]
    public async Task ReplaceStaffSchedule_InvalidDay_ThrowsWithoutPersisting()
    {
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        _staffRepo.GetByIdAsync(tenantId, staffId).Returns(new StaffMemberEntity
        {
            Id = staffId,
            TenantId = tenantId,
            FullName = "BS. Lan",
            Role = "doctor",
            Status = "active"
        });

        var invalid = new[]
        {
            new StaffWorkScheduleEntity
            {
                DayOfWeek = 8,
                StartTime = "08:00",
                EndTime = "12:00",
                IsAvailable = true
            }
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.ReplaceStaffScheduleAsync(tenantId, staffId, invalid, []));
        await _staffRepo.DidNotReceive().ReplaceScheduleAsync(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<IReadOnlyList<StaffWorkScheduleEntity>>(),
            Arg.Any<IReadOnlyList<Guid>>());
    }
}
