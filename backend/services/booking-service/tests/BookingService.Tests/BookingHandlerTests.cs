using BookingService.Application;
using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using NSubstitute;
using Xunit;

namespace BookingService.Tests;

public class BookingHandlerTests
{
    private readonly IAppointmentRepository _repo = Substitute.For<IAppointmentRepository>();
    private readonly BookingHandler _handler;

    public BookingHandlerTests()
    {
        _handler = new BookingHandler(_repo);
    }

    [Fact]
    public async Task ListAppointments_ValidTenant_ReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var expected = new List<AppointmentEntity>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, PatientName = "Nguyen Van A" }
        };
        _repo.ListByDateAsync(tenantId, date).Returns(expected);

        var result = await _handler.ListAppointmentsAsync(tenantId, date);

        Assert.Single(result);
        Assert.Equal("Nguyen Van A", result[0].PatientName);
    }

    [Fact]
    public async Task ListAppointments_ValidRange_ReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var from = new DateOnly(2026, 5, 12);
        var to = new DateOnly(2026, 5, 18);
        var expected = new List<AppointmentEntity>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, PatientName = "Tran Thi B", Date = new DateOnly(2026, 5, 18) }
        };
        _repo.ListByDateRangeAsync(tenantId, from, to).Returns(expected);

        var result = await _handler.ListAppointmentsAsync(tenantId, from, to);

        Assert.Single(result);
        Assert.Equal("Tran Thi B", result[0].PatientName);
    }

    [Fact]
    public async Task ListAppointments_ValidRangeWithFilters_ForwardsFilters()
    {
        var tenantId = Guid.NewGuid();
        var from = new DateOnly(2026, 5, 12);
        var to = new DateOnly(2026, 5, 18);
        var staffId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var expected = new List<AppointmentEntity>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PatientName = "Le Van C",
                StaffId = staffId,
                ServiceId = serviceId,
                Status = "confirmed"
            }
        };
        _repo.ListByDateRangeAsync(
            tenantId,
            from,
            to,
            Arg.Is<AppointmentListFilter>(filter =>
                filter.StaffId == staffId
                && filter.ServiceId == serviceId
                && filter.Status == "confirmed"))
            .Returns(expected);

        var result = await _handler.ListAppointmentsAsync(
            tenantId,
            from,
            to,
            new AppointmentListFilter(staffId, serviceId, "confirmed"));

        Assert.Single(result);
        Assert.Equal("Le Van C", result[0].PatientName);
    }

    [Fact]
    public async Task ListAppointments_InvalidStatusFilter_Throws()
    {
        var tenantId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.ListAppointmentsAsync(
                tenantId,
                new DateOnly(2026, 5, 12),
                new DateOnly(2026, 5, 18),
                new AppointmentListFilter(null, null, "archived")));
    }

    [Fact]
    public async Task ListAppointments_RangeEndBeforeStart_Throws()
    {
        var tenantId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.ListAppointmentsAsync(tenantId, new DateOnly(2026, 5, 18), new DateOnly(2026, 5, 12)));
    }

    [Fact]
    public async Task ListAppointments_EmptyTenant_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.ListAppointmentsAsync(Guid.Empty, DateOnly.FromDateTime(DateTime.UtcNow)));
    }

    [Fact]
    public async Task CreateAppointment_ValidInput_ReturnsEntity()
    {
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var staffId = Guid.NewGuid();

        var result = await _handler.CreateAppointmentAsync(
            tenantId, "Tran B", "0901234567",
            serviceId, "Kham tong quat", staffId, "BS. Lan",
            DateOnly.FromDateTime(DateTime.UtcNow), new TimeOnly(8, 30), new TimeOnly(9, 0),
            "online", "Tai kham");

        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("Tran B", result.PatientName);
        Assert.Equal("confirmed", result.Status);
        await _repo.Received(1).InsertAsync(Arg.Any<AppointmentEntity>());
    }

    [Fact]
    public async Task CreateAppointment_StaffTimeConflict_ThrowsWithoutInsert()
    {
        var tenantId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var date = new DateOnly(2026, 5, 18);
        var startTime = new TimeOnly(8, 45);
        var endTime = new TimeOnly(9, 15);
        _repo.HasStaffTimeConflictAsync(tenantId, staffId, date, startTime, endTime).Returns(true);

        var error = await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateAppointmentAsync(
                tenantId,
                "Tran B",
                "0901234567",
                serviceId,
                "Kham tong quat",
                staffId,
                "BS. Lan",
                date,
                startTime,
                endTime,
                "online",
                "Tai kham"));

        Assert.Contains("trung lich", error.Message);
        await _repo.DidNotReceive().InsertAsync(Arg.Any<AppointmentEntity>());
    }

    [Fact]
    public async Task CreateAppointment_EmptyPatientName_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateAppointmentAsync(
                tenantId, "", "0901234567",
                Guid.NewGuid(), "svc", Guid.NewGuid(), "staff",
                DateOnly.FromDateTime(DateTime.UtcNow), new TimeOnly(8, 0), new TimeOnly(8, 30),
                "online", ""));
    }

    [Fact]
    public async Task CreateAppointment_EmptyServiceId_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateAppointmentAsync(
                tenantId, "Patient", "0901234567",
                Guid.Empty, "svc", Guid.NewGuid(), "staff",
                DateOnly.FromDateTime(DateTime.UtcNow), new TimeOnly(8, 0), new TimeOnly(8, 30),
                "online", ""));
    }

    [Fact]
    public async Task CreateAppointment_StartTimeAfterEndTime_Throws()
    {
        var tenantId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.CreateAppointmentAsync(
                tenantId,
                "Patient",
                "0901234567",
                Guid.NewGuid(),
                "svc",
                Guid.NewGuid(),
                "staff",
                DateOnly.FromDateTime(DateTime.UtcNow),
                new TimeOnly(9, 0),
                new TimeOnly(8, 30),
                "online",
                ""));
    }

    [Fact]
    public async Task UpdateStatus_ValidInput_ReturnsUpdated()
    {
        var tenantId = Guid.NewGuid();
        var aptId = Guid.NewGuid();
        var existing = new AppointmentEntity { Id = aptId, TenantId = tenantId, Status = "confirmed" };
        _repo.GetByIdAsync(tenantId, aptId).Returns(existing);

        var result = await _handler.UpdateStatusAsync(
            tenantId,
            aptId,
            "in_progress",
            "clinic-admin.status-update",
            "clinic-admin");

        Assert.NotNull(result);
        Assert.Equal("in_progress", result!.Status);
        await _repo.Received(1).UpdateStatusAsync(
            Arg.Is<AppointmentEntity>(entity => entity.Id == aptId && entity.Status == "in_progress"),
            Arg.Is<AppointmentStatusAuditEntry>(entry =>
                entry.TenantId == tenantId
                && entry.AppointmentId == aptId
                && entry.PreviousStatus == "confirmed"
                && entry.NewStatus == "in_progress"
                && entry.AuditReason == "clinic-admin.status-update"
                && entry.RequestedBy == "clinic-admin"));
    }

    [Fact]
    public async Task UpdateStatus_NotFound_ReturnsNull()
    {
        var tenantId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, Arg.Any<Guid>()).Returns((AppointmentEntity?)null);

        var result = await _handler.UpdateStatusAsync(
            tenantId,
            Guid.NewGuid(),
            "cancelled",
            "clinic-admin.status-update",
            "clinic-admin");

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateStatus_EmptyStatus_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdateStatusAsync(tenantId, Guid.NewGuid(), "", "clinic-admin.status-update"));
    }

    [Fact]
    public async Task UpdateStatus_EmptyAuditReason_Throws()
    {
        var tenantId = Guid.NewGuid();
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdateStatusAsync(tenantId, Guid.NewGuid(), "cancelled", " "));
    }

    [Fact]
    public async Task ListAppointmentStatusAudit_ValidInput_ClampsLimitAndReturnsItems()
    {
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var expected = new List<AppointmentStatusAuditEntry>
        {
            new(
                Guid.NewGuid(),
                tenantId,
                appointmentId,
                "confirmed",
                "completed",
                "clinic-admin",
                "clinic-admin.status-update",
                DateTime.UtcNow)
        };
        _repo.ListAppointmentStatusAuditAsync(tenantId, appointmentId, 50).Returns(expected);

        var result = await _handler.ListAppointmentStatusAuditAsync(tenantId, appointmentId, 200);

        Assert.Single(result);
        Assert.Equal("completed", result[0].NewStatus);
        await _repo.Received(1).ListAppointmentStatusAuditAsync(tenantId, appointmentId, 50);
    }
}
