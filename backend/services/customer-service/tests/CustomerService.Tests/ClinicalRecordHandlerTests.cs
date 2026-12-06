using ClinicSaaS.Contracts.Customer;
using CustomerService.Application.ClinicalRecords;
using NSubstitute;
using Xunit;

namespace CustomerService.Tests;

/// <summary>
/// Unit test cho <see cref="ClinicalRecordHandler"/> (EMR APSO, e-Prescribe va tep dinh kem).
/// </summary>
public sealed class ClinicalRecordHandlerTests
{
    [Fact]
    public async Task ListRecordsAsync_EmptyTenantId_ReturnsValidationError()
    {
        var repository = Substitute.For<IClinicalRecordRepository>();
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.ListRecordsAsync(Guid.Empty, null, null, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().ListRecordsAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListRecordsAsync_ClampsLimitAndReturnsPostgresSource()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.ListRecordsAsync(tenantId, patientId, 100, Arg.Any<CancellationToken>())
            .Returns([CreateSummary(tenantId, patientId)]);
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.ListRecordsAsync(tenantId, patientId, 500, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal("postgresql-live", result.Value.Source);
        await repository.Received(1).ListRecordsAsync(tenantId, patientId, 100, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateRecordAsync_SignedInitialStatus_IsRejected()
    {
        var repository = Substitute.For<IClinicalRecordRepository>();
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.CreateRecordAsync(
            Guid.NewGuid(),
            new CreateClinicalRecordRequest(
                Guid.NewGuid(),
                "VIS-1",
                "Kham Noi",
                "BS. A",
                null,
                "signed",
                "A",
                "P",
                "S",
                "O",
                null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().CreateRecordAsync(Arg.Any<CreateClinicalRecordModel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateRecordAsync_ValidDraft_GeneratesVisitCodeWhenOmitted()
    {
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.CreateRecordAsync(Arg.Any<CreateClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var model = callInfo.Arg<CreateClinicalRecordModel>();
                return CreateDetail(model.TenantId, model.PatientId, model.Id, model.Status, model.VisitCode);
            });
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.CreateRecordAsync(
            tenantId,
            new CreateClinicalRecordRequest(
                patientId,
                null,
                "Kham Noi tong quat",
                "BS. Tran Nam",
                null,
                null,
                "Tang huyet ap",
                "Tai kham 30 ngay",
                "Dau dau nhe",
                "HA 130/80",
                "Tao ho so kham"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(ClinicalRecordStatusCodes.Draft, result.Value.Status);
        Assert.StartsWith("VIS-", result.Value.VisitCode, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateRecordAsync_SignedWithoutAmendment_ReturnsSignedLockedError()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.GetRecordDetailAsync(tenantId, recordId, Arg.Any<CancellationToken>())
            .Returns(CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.Signed));
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.UpdateRecordAsync(
            tenantId,
            recordId,
            new UpdateClinicalRecordRequest("Kham lai", "BS. A", null, "A", "P", "S", "O", IsAmendment: false, AuditReason: "Test"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.signed_locked", result.Error.Code);
        await repository.DidNotReceive().UpdateRecordAsync(Arg.Any<UpdateClinicalRecordModel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateRecordAsync_SignedWithAmendmentMissingAuditReason_ReturnsValidationError()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.GetRecordDetailAsync(tenantId, recordId, Arg.Any<CancellationToken>())
            .Returns(CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.Signed));
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.UpdateRecordAsync(
            tenantId,
            recordId,
            new UpdateClinicalRecordRequest("Kham lai", "BS. A", null, "A", "P", "S", "O", IsAmendment: true, AuditReason: "   "),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().UpdateRecordAsync(Arg.Any<UpdateClinicalRecordModel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateRecordAsync_SignedWithAmendmentAndAuditReason_TransitionsToAmended()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.GetRecordDetailAsync(tenantId, recordId, Arg.Any<CancellationToken>())
            .Returns(CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.Signed));
        repository.UpdateRecordAsync(Arg.Any<UpdateClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var model = callInfo.Arg<UpdateClinicalRecordModel>();
                return CreateDetail(tenantId, patientId, recordId, model.NextStatus);
            });
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.UpdateRecordAsync(
            tenantId,
            recordId,
            new UpdateClinicalRecordRequest("Kham lai", "BS. A", null, "A2", "P2", "S2", "O2", IsAmendment: true, AuditReason: "Bo sung ket qua xet nghiem"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(ClinicalRecordStatusCodes.Amended, result.Value.Status);
        await repository.Received(1).UpdateRecordAsync(
            Arg.Is<UpdateClinicalRecordModel>(m => m.NextStatus == ClinicalRecordStatusCodes.Amended),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SignRecordAsync_InReviewRecordWithAuditReason_TransitionsToSigned()
    {
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repository = Substitute.For<IClinicalRecordRepository>();
        repository.GetRecordDetailAsync(tenantId, recordId, Arg.Any<CancellationToken>())
            .Returns(CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.InReview));
        repository.SignRecordAsync(Arg.Any<SignClinicalRecordModel>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var model = callInfo.Arg<SignClinicalRecordModel>();
                return CreateDetail(tenantId, patientId, recordId, ClinicalRecordStatusCodes.Signed) with
                {
                    SignedBy = model.SignedBy,
                    SignedAtUtc = model.SignedAtUtc
                };
            });
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.SignRecordAsync(
            tenantId,
            recordId,
            new SignClinicalRecordRequest("BS. Le Thu Ha", "Hoan tat tham kham va ky xac nhan"),
            "actor-1",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(ClinicalRecordStatusCodes.Signed, result.Value.Status);
        Assert.Equal("BS. Le Thu Ha", result.Value.SignedBy);
    }

    [Fact]
    public async Task SignRecordAsync_MissingAuditReason_ReturnsValidationError()
    {
        var repository = Substitute.For<IClinicalRecordRepository>();
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.SignRecordAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new SignClinicalRecordRequest("BS. A", ""),
            null,
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().SignRecordAsync(Arg.Any<SignClinicalRecordModel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreatePrescriptionAsync_EmptyItems_ReturnsValidationError()
    {
        var repository = Substitute.For<IClinicalRecordRepository>();
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.CreatePrescriptionAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CreateClinicalPrescriptionRequest("BS. A", "Chan doan", [], null, null, null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().CreatePrescriptionAsync(Arg.Any<CreateClinicalPrescriptionModel>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAttachmentAsync_NegativeSize_ReturnsValidationError()
    {
        var repository = Substitute.For<IClinicalRecordRepository>();
        var handler = new ClinicalRecordHandler(repository);

        var result = await handler.CreateAttachmentAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new CreateClinicalRecordAttachmentRequest("xray.pdf", "application/pdf", -10, "key-1", null, "KTV A", null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("clinical_records.validation", result.Error.Code);
        await repository.DidNotReceive().CreateAttachmentAsync(Arg.Any<CreateClinicalRecordAttachmentModel>(), Arg.Any<CancellationToken>());
    }

    private static ClinicalRecordSummaryResponse CreateSummary(Guid tenantId, Guid patientId)
    {
        var now = DateTimeOffset.UtcNow;
        return new ClinicalRecordSummaryResponse(
            Guid.NewGuid(),
            tenantId,
            patientId,
            "Nguyen Minh Anh",
            "VIS-2026-0801",
            "Kham Noi",
            "BS. Tran Nam",
            now,
            ClinicalRecordStatusCodes.Draft,
            "A",
            "P",
            "S",
            "O",
            null,
            null,
            now,
            now);
    }

    private static ClinicalRecordDetailResponse CreateDetail(
        Guid tenantId,
        Guid patientId,
        Guid recordId,
        string status,
        string visitCode = "VIS-2026-0801")
    {
        var now = DateTimeOffset.UtcNow;
        return new ClinicalRecordDetailResponse(
            recordId,
            tenantId,
            patientId,
            "Nguyen Minh Anh",
            visitCode,
            "Kham Noi",
            "BS. Tran Nam",
            now,
            status,
            "A",
            "P",
            "S",
            "O",
            status is ClinicalRecordStatusCodes.Signed or ClinicalRecordStatusCodes.Amended ? "BS. Tran Nam" : null,
            status is ClinicalRecordStatusCodes.Signed or ClinicalRecordStatusCodes.Amended ? now : null,
            now,
            now,
            [],
            [],
            "postgresql-live");
    }
}
