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

    [Fact]
    public async Task UpdatePatient_ValidInput_UpdatesExistingPatient()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var existing = new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Cu",
            Gender = "other",
            DateOfBirth = new DateOnly(1980, 1, 1),
            Phone = "0900000000",
            Email = "",
            Address = "",
            Status = "active",
            TotalVisits = 3,
            CreatedAt = DateTime.UtcNow.AddDays(-5),
            UpdatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _repo.GetByIdAsync(tenantId, patientId).Returns(existing);

        var result = await _handler.UpdatePatientAsync(
            tenantId, patientId, "  Tran B  ", "female", new DateOnly(1990, 5, 15),
            " 0901234567 ", "b@email.com", "123 ABC", "inactive");

        Assert.NotNull(result);
        Assert.Equal(patientId, result.Id);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal("Tran B", result.FullName);
        Assert.Equal("female", result.Gender);
        Assert.Equal("0901234567", result.Phone);
        Assert.Equal("inactive", result.Status);
        Assert.Equal(3, result.TotalVisits);
        await _repo.Received(1).UpdateAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.FullName == "Tran B"
            && entity.Phone == "0901234567"
            && entity.Status == "inactive"));
    }

    [Fact]
    public async Task UpdatePatient_MissingPatient_ReturnsNullWithoutUpdate()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);

        var result = await _handler.UpdatePatientAsync(
            tenantId, patientId, "Tran B", "female", new DateOnly(1990, 5, 15),
            "0901234567", "b@email.com", "123 ABC", "active");

        Assert.Null(result);
        await _repo.DidNotReceive().UpdateAsync(Arg.Any<PatientEntity>());
    }

    [Fact]
    public async Task UpdatePatientInsurance_ValidInput_UpdatesExistingPatientInsurance()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var existing = new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        };
        _repo.GetByIdAsync(tenantId, patientId).Returns(existing);

        var result = await _handler.UpdatePatientInsuranceAsync(
            tenantId,
            patientId,
            "  BHYT  ",
            "  HS-123  ",
            new DateOnly(2027, 12, 31),
            "  Goi tieu chuan  ",
            "  verified  ",
            CreateSensitiveWriteContext("insurance.update"));

        Assert.NotNull(result);
        Assert.Equal("BHYT", result.InsuranceProvider);
        Assert.Equal("HS-123", result.InsurancePolicyCode);
        Assert.Equal(new DateOnly(2027, 12, 31), result.InsuranceExpiresAt);
        Assert.Equal("Goi tieu chuan", result.InsurancePlan);
        Assert.Equal("verified", result.InsuranceVerifyStatus);
        await _repo.Received(1).UpdateInsuranceAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.InsuranceProvider == "BHYT"
            && entity.InsurancePolicyCode == "HS-123"
            && entity.InsuranceVerifyStatus == "verified"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "insurance.update"
                && context.AuditReason == "Cap nhat bao hiem theo yeu cau benh nhan"));
    }

    [Fact]
    public async Task UpdatePatientInsurance_MissingPatient_ReturnsNullWithoutUpdate()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);

        var result = await _handler.UpdatePatientInsuranceAsync(
            tenantId,
            patientId,
            "BHYT",
            "HS-123",
            new DateOnly(2027, 12, 31),
            "Goi tieu chuan",
            "verified",
            CreateSensitiveWriteContext("insurance.update"));

        Assert.Null(result);
        await _repo.DidNotReceive().UpdateInsuranceAsync(
            Arg.Any<PatientEntity>(),
            Arg.Any<PatientSensitiveWriteContext>());
    }

    [Fact]
    public async Task UpdatePatientEmergencyContact_ValidInput_UpdatesExistingPatientEmergencyContact()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var existing = new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        };
        _repo.GetByIdAsync(tenantId, patientId).Returns(existing);

        var result = await _handler.UpdatePatientEmergencyContactAsync(
            tenantId,
            patientId,
            "  Nguyen Minh Anh  ",
            "  Nguoi than  ",
            " 0901000222 ",
            CreateSensitiveWriteContext("emergency-contact.update"));

        Assert.NotNull(result);
        Assert.Equal("Nguyen Minh Anh", result.EmergencyContactName);
        Assert.Equal("Nguoi than", result.EmergencyContactRelationship);
        Assert.Equal("0901000222", result.EmergencyContactPhone);
        await _repo.Received(1).UpdateEmergencyContactAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.EmergencyContactName == "Nguyen Minh Anh"
            && entity.EmergencyContactRelationship == "Nguoi than"
            && entity.EmergencyContactPhone == "0901000222"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "emergency-contact.update"
                && context.AuditReason == "Cap nhat bao hiem theo yeu cau benh nhan"));
    }

    [Fact]
    public async Task UpdatePatientEmergencyContact_MissingPatient_ReturnsNullWithoutUpdate()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);

        var result = await _handler.UpdatePatientEmergencyContactAsync(
            tenantId,
            patientId,
            "Nguyen Minh Anh",
            "Nguoi than",
            "0901000222",
            CreateSensitiveWriteContext("emergency-contact.update"));

        Assert.Null(result);
        await _repo.DidNotReceive().UpdateEmergencyContactAsync(
            Arg.Any<PatientEntity>(),
            Arg.Any<PatientSensitiveWriteContext>());
    }

    [Fact]
    public async Task UpdatePatientMedicalBackground_ValidInput_UpdatesHistoryAndAllergyFields()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var existing = new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Tran B",
            Phone = "0901234567",
            Status = "active"
        };
        _repo.GetByIdAsync(tenantId, patientId).Returns(existing);

        var result = await _handler.UpdatePatientMedicalBackgroundAsync(
            tenantId,
            patientId,
            "  Tang huyet ap  ",
            "  Mo ruot thua 2020  ",
            "  Me dai thao duong  ",
            "  Penicillin  ",
            "  Hai san  ",
            "  Phan hoa  ",
            CreateSensitiveWriteContext("medical-background.update"));

        Assert.NotNull(result);
        Assert.Equal("Tang huyet ap", result.MedicalHistoryChronic);
        Assert.Equal("Mo ruot thua 2020", result.MedicalHistorySurgeries);
        Assert.Equal("Me dai thao duong", result.MedicalHistoryFamily);
        Assert.Equal("Penicillin", result.AllergyDrug);
        Assert.Equal("Hai san", result.AllergyFood);
        Assert.Equal("Phan hoa", result.AllergyEnvironmental);
        await _repo.Received(1).UpdateMedicalBackgroundAsync(Arg.Is<PatientEntity>(entity =>
            entity.Id == patientId
            && entity.TenantId == tenantId
            && entity.MedicalHistoryChronic == "Tang huyet ap"
            && entity.AllergyDrug == "Penicillin"
            && entity.AllergyEnvironmental == "Phan hoa"),
            Arg.Is<PatientSensitiveWriteContext>(context =>
                context.Operation == "medical-background.update"
                && context.FieldKeys.Contains("medical_history_chronic")
                && context.FieldKeys.Contains("allergy_drug")));
    }

    [Fact]
    public async Task UpdatePatientMedicalBackground_MissingPatient_ReturnsNullWithoutUpdate()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);

        var result = await _handler.UpdatePatientMedicalBackgroundAsync(
            tenantId,
            patientId,
            "Tang huyet ap",
            "Mo ruot thua",
            "Me dai thao duong",
            "Penicillin",
            "Hai san",
            "Phan hoa",
            CreateSensitiveWriteContext("medical-background.update"));

        Assert.Null(result);
        await _repo.DidNotReceive().UpdateMedicalBackgroundAsync(
            Arg.Any<PatientEntity>(),
            Arg.Any<PatientSensitiveWriteContext>());
    }

    [Fact]
    public async Task RegisterPatientPortalAction_ValidInput_PersistsAuditForExistingPatient()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns(new PatientEntity
        {
            Id = patientId,
            TenantId = tenantId,
            FullName = "Mai Lan",
            Phone = "0901234567",
            Status = "active"
        });

        var result = await _handler.RegisterPatientPortalActionAsync(
            tenantId,
            patientId,
            " mark-read ",
            " lab-results ",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            "Benh nhan xem ket qua",
            "patient-portal-user",
            "corr-patient-portal");

        Assert.NotNull(result);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal(patientId, result.PatientId);
        Assert.Equal("mark-read", result.ActionType);
        Assert.Equal("lab-results", result.Surface);
        await _repo.Received(1).InsertPatientPortalActionAuditAsync(Arg.Is<PatientPortalActionAuditEntry>(entry =>
            entry.TenantId == tenantId
            && entry.PatientId == patientId
            && entry.ActionType == "mark-read"
            && entry.Surface == "lab-results"
            && entry.TargetId == "lab-cbc-20260510"
            && entry.AuditReason == "Benh nhan xem ket qua"
            && entry.ActorId == "patient-portal-user"
            && entry.CorrelationId == "corr-patient-portal"));
    }

    [Fact]
    public async Task RegisterPatientPortalAction_MissingPatient_ReturnsNullWithoutAudit()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        _repo.GetByIdAsync(tenantId, patientId).Returns((PatientEntity?)null);

        var result = await _handler.RegisterPatientPortalActionAsync(
            tenantId,
            patientId,
            "mark-read",
            "lab-results",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            "Benh nhan xem ket qua",
            "patient-portal-user",
            "corr-patient-portal");

        Assert.Null(result);
        await _repo.DidNotReceive().InsertPatientPortalActionAuditAsync(Arg.Any<PatientPortalActionAuditEntry>());
    }

    [Fact]
    public async Task RegisterPatientPortalAction_EmptyAuditReason_ThrowsWithoutRepository()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _handler.RegisterPatientPortalActionAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "mark-read",
            "lab-results",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            "",
            "patient-portal-user",
            "corr-patient-portal"));

        await _repo.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await _repo.DidNotReceive().InsertPatientPortalActionAuditAsync(Arg.Any<PatientPortalActionAuditEntry>());
    }

    [Fact]
    public async Task UpdatePatientMedicalBackground_EmptyAuditReason_ThrowsWithoutUpdate()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(() => _handler.UpdatePatientMedicalBackgroundAsync(
            tenantId,
            patientId,
            "Tang huyet ap",
            "Mo ruot thua",
            "Me dai thao duong",
            "Penicillin",
            "Hai san",
            "Phan hoa",
            new PatientSensitiveWriteContext(
                "medical-background.update",
                ["medical_history_chronic"],
                "",
                "user-1",
                "corr-1")));

        await _repo.DidNotReceive().GetByIdAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        await _repo.DidNotReceive().UpdateMedicalBackgroundAsync(
            Arg.Any<PatientEntity>(),
            Arg.Any<PatientSensitiveWriteContext>());
    }

    [Fact]
    public async Task UpdatePatient_EmptyTenant_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdatePatientAsync(
                Guid.Empty, Guid.NewGuid(), "Name", "male", new DateOnly(1990, 1, 1),
                "0901234567", "", "", "active"));
    }

    [Fact]
    public async Task UpdatePatient_EmptyPatient_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdatePatientAsync(
                Guid.NewGuid(), Guid.Empty, "Name", "male", new DateOnly(1990, 1, 1),
                "0901234567", "", "", "active"));
    }

    [Fact]
    public async Task UpdatePatient_EmptyName_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdatePatientAsync(
                Guid.NewGuid(), Guid.NewGuid(), "", "male", new DateOnly(1990, 1, 1),
                "0901234567", "", "", "active"));
    }

    [Fact]
    public async Task UpdatePatient_EmptyPhone_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _handler.UpdatePatientAsync(
                Guid.NewGuid(), Guid.NewGuid(), "Name", "male", new DateOnly(1990, 1, 1),
                "", "", "", "active"));
    }

    private static PatientSensitiveWriteContext CreateSensitiveWriteContext(string operation) => new(
        operation,
        ["insurance_policy_code", "emergency_contact_phone", "medical_history_chronic", "allergy_drug"],
        "Cap nhat bao hiem theo yeu cau benh nhan",
        "clinic-admin-1",
        "corr-patient-write");
}
