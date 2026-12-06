using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;

namespace CustomerService.Application;

/// <summary>
/// Handler xu ly cac use case CRUD cho ho so benh nhan.
/// Nhan tenant context tu API layer, dam bao tenant isolation.
/// </summary>
public sealed class CustomerHandler
{
    private readonly IPatientRepository _repo;

    public CustomerHandler(IPatientRepository repo)
    {
        _repo = repo;
    }

    public Task<IReadOnlyList<PatientEntity>> ListPatientsAsync(Guid tenantId, string? query = null, string? status = null, string? lastVisit = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));

        var safeStatus = NormalizePatientStatus(status);
        var safeLastVisit = NormalizeLastVisitFilter(lastVisit);
        return _repo.ListByTenantAsync(
            tenantId,
            string.IsNullOrWhiteSpace(query) ? null : query.Trim(),
            safeStatus,
            safeLastVisit);
    }

    public Task<PatientEntity?> GetPatientAsync(Guid tenantId, Guid patientId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        return _repo.GetByIdAsync(tenantId, patientId);
    }

    /// <summary>
    /// Tìm hoặc tạo hồ sơ bệnh nhân theo `(tenantId, email)` để Identity Service gắn `patient_id` vào tài khoản bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu hồ sơ.</param>
    /// <param name="fullName">Họ tên bệnh nhân khi cần tạo mới.</param>
    /// <param name="email">Email dùng để tra cứu/liên kết tài khoản.</param>
    /// <param name="phone">Số điện thoại liên hệ nếu có.</param>
    /// <returns>ID bệnh nhân và cờ cho biết hồ sơ vừa được tạo mới hay đã tồn tại.</returns>
    public async Task<(Guid PatientId, bool Created)> ResolvePatientForAccountAsync(
        Guid tenantId,
        string fullName,
        string email,
        string? phone)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email bat buoc khi lien ket ho so benh nhan.", nameof(email));

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await _repo.FindByEmailAsync(tenantId, normalizedEmail);
        if (existing is not null)
        {
            return (existing.Id, false);
        }

        var safeName = string.IsNullOrWhiteSpace(fullName) ? normalizedEmail : fullName.Trim();
        var now = DateTime.UtcNow;
        var entity = new PatientEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = safeName,
            Gender = "other",
            DateOfBirth = new DateOnly(1990, 1, 1),
            Phone = phone?.Trim() ?? string.Empty,
            Email = normalizedEmail,
            Address = string.Empty,
            Status = "active",
            TotalVisits = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repo.InsertAsync(entity);
        return (entity.Id, true);


    }

    public async Task<PatientEntity> CreatePatientAsync(
        Guid tenantId, string fullName, string gender, DateOnly dateOfBirth,
        string phone, string email, string address)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Ho ten bat buoc.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("So dien thoai bat buoc.", nameof(phone));

        var entity = new PatientEntity
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            FullName = fullName.Trim(),
            Gender = string.IsNullOrWhiteSpace(gender) ? "other" : gender,
            DateOfBirth = dateOfBirth,
            Phone = phone.Trim(),
            Email = email ?? string.Empty,
            Address = address ?? string.Empty,
            Status = "active",
            TotalVisits = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repo.InsertAsync(entity);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientAsync(
        Guid tenantId, Guid patientId, string fullName, string gender, DateOnly dateOfBirth,
        string phone, string email, string address, string status)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Ho ten bat buoc.", nameof(fullName));
        if (string.IsNullOrWhiteSpace(phone))
            throw new ArgumentException("So dien thoai bat buoc.", nameof(phone));
        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Trang thai bat buoc.", nameof(status));

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.FullName = fullName.Trim();
        entity.Gender = string.IsNullOrWhiteSpace(gender) ? "other" : gender.Trim();
        entity.DateOfBirth = dateOfBirth;
        entity.Phone = phone.Trim();
        entity.Email = email ?? string.Empty;
        entity.Address = address ?? string.Empty;
        entity.Status = status.Trim();
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateAsync(entity);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientInsuranceAsync(
        Guid tenantId,
        Guid patientId,
        string provider,
        string policyCode,
        DateOnly? expiresAt,
        string plan,
        string verifyStatus,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.InsuranceProvider = provider?.Trim() ?? string.Empty;
        entity.InsurancePolicyCode = policyCode?.Trim() ?? string.Empty;
        entity.InsuranceExpiresAt = expiresAt;
        entity.InsurancePlan = plan?.Trim() ?? string.Empty;
        entity.InsuranceVerifyStatus = verifyStatus?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateInsuranceAsync(entity, writeContext);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientEmergencyContactAsync(
        Guid tenantId,
        Guid patientId,
        string name,
        string relationship,
        string phone,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.EmergencyContactName = name?.Trim() ?? string.Empty;
        entity.EmergencyContactRelationship = relationship?.Trim() ?? string.Empty;
        entity.EmergencyContactPhone = phone?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateEmergencyContactAsync(entity, writeContext);
        return entity;
    }

    public async Task<PatientEntity?> UpdatePatientMedicalBackgroundAsync(
        Guid tenantId,
        Guid patientId,
        string medicalHistoryChronic,
        string medicalHistorySurgeries,
        string medicalHistoryFamily,
        string allergyDrug,
        string allergyFood,
        string allergyEnvironmental,
        PatientSensitiveWriteContext writeContext)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        EnsureSensitiveWriteContext(writeContext);

        var entity = await _repo.GetByIdAsync(tenantId, patientId);
        if (entity is null)
            return null;

        entity.MedicalHistoryChronic = medicalHistoryChronic?.Trim() ?? string.Empty;
        entity.MedicalHistorySurgeries = medicalHistorySurgeries?.Trim() ?? string.Empty;
        entity.MedicalHistoryFamily = medicalHistoryFamily?.Trim() ?? string.Empty;
        entity.AllergyDrug = allergyDrug?.Trim() ?? string.Empty;
        entity.AllergyFood = allergyFood?.Trim() ?? string.Empty;
        entity.AllergyEnvironmental = allergyEnvironmental?.Trim() ?? string.Empty;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateMedicalBackgroundAsync(entity, writeContext);
        return entity;
    }

    /// <summary>
    /// Ghi audit khi Clinic Admin mở hồ sơ PII của bệnh nhân sau khi xác nhận tenant scope.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân có hồ sơ được đọc.</param>
    /// <param name="section">Phần hồ sơ được mở trong UI.</param>
    /// <param name="detail">Bối cảnh ngắn của thao tác đọc.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho PII access.</param>
    /// <param name="actorId">Actor hiện tại nếu request có user context.</param>
    /// <param name="correlationId">Correlation id dùng để nối audit với request/log.</param>
    /// <returns>Audit entry vừa ghi, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<PatientProfileAccessAuditEntry?> RegisterPatientProfileAccessAsync(
        Guid tenantId,
        Guid patientId,
        string section,
        string? detail,
        string auditReason,
        string? actorId,
        string? correlationId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (string.IsNullOrWhiteSpace(section))
            throw new ArgumentException("Profile section bat buoc khi ghi PII access audit.", nameof(section));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi PII access.", nameof(auditReason));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var entry = new PatientProfileAccessAuditEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            section.Trim(),
            detail?.Trim() ?? string.Empty,
            auditReason.Trim(),
            string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            DateTime.UtcNow);

        await _repo.InsertPatientProfileAccessAuditAsync(entry);
        return entry;
    }

    /// <summary>
    /// Đọc các audit mở hồ sơ PII mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit profile-access.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách audit đã tenant-scope, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<IReadOnlyList<PatientProfileAccessAuditEntry>?> ListPatientProfileAccessAuditsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var safeLimit = Math.Clamp(limit, 1, 50);
        return await _repo.ListPatientProfileAccessAuditsAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Ghi audit cho hành động của bệnh nhân trên patient portal sau khi xác nhận bệnh nhân thuộc tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân phát sinh hành động portal.</param>
    /// <param name="actionType">Loại hành động cần audit.</param>
    /// <param name="surface">Màn hình patient portal phát sinh hành động.</param>
    /// <param name="targetId">Định danh đối tượng đích nếu có.</param>
    /// <param name="targetLabel">Nhãn hiển thị của đối tượng đích nếu có.</param>
    /// <param name="detail">Bối cảnh ngắn của hành động.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho hành động liên quan dữ liệu bệnh nhân.</param>
    /// <param name="actorId">Actor hiện tại nếu request có user context.</param>
    /// <param name="correlationId">Correlation id dùng để nối audit với request/log.</param>
    /// <returns>Audit entry vừa ghi, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<PatientPortalActionAuditEntry?> RegisterPatientPortalActionAsync(
        Guid tenantId,
        Guid patientId,
        string actionType,
        string surface,
        string? targetId,
        string? targetLabel,
        string? detail,
        string auditReason,
        string? actorId,
        string? correlationId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (string.IsNullOrWhiteSpace(actionType))
            throw new ArgumentException("Loai hanh dong portal bat buoc.", nameof(actionType));
        if (string.IsNullOrWhiteSpace(surface))
            throw new ArgumentException("Man hinh portal bat buoc.", nameof(surface));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi patient portal action.", nameof(auditReason));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var entry = new PatientPortalActionAuditEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            actionType.Trim(),
            surface.Trim(),
            targetId?.Trim() ?? string.Empty,
            targetLabel?.Trim() ?? string.Empty,
            detail?.Trim() ?? string.Empty,
            auditReason.Trim(),
            string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            DateTime.UtcNow);

        await _repo.InsertPatientPortalActionAuditAsync(entry);
        return entry;
    }

    /// <summary>
    /// Đọc danh sách audit hành động patient portal mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit portal.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách audit đã tenant-scope, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<IReadOnlyList<PatientPortalActionAuditEntry>?> ListPatientPortalActionAuditsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var safeLimit = Math.Clamp(limit, 1, 50);
        return await _repo.ListPatientPortalActionAuditsAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Đọc read-model kết quả xét nghiệm mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="limit">Số dòng tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách kết quả xét nghiệm, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<IReadOnlyList<PatientLabResultEntry>?> ListPatientLabResultsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var safeLimit = Math.Clamp(limit, 1, 50);
        return await _repo.ListPatientLabResultsAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Đọc chi tiết một kết quả xét nghiệm của bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đọc.</param>
    /// <returns>Kết quả xét nghiệm nếu tồn tại; null nếu bệnh nhân hoặc kết quả không thuộc tenant.</returns>
    public async Task<PatientLabResultEntry?> GetPatientLabResultAsync(
        Guid tenantId,
        Guid patientId,
        Guid labResultId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (labResultId == Guid.Empty)
            throw new ArgumentException("Lab result id bat buoc.", nameof(labResultId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        return await _repo.GetPatientLabResultAsync(tenantId, patientId, labResultId);
    }

    /// <summary>
    /// Đánh dấu kết quả xét nghiệm đã đọc và ghi audit hành động patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc kết quả.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đánh dấu đã đọc.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho hành động mark-read.</param>
    /// <param name="actorId">Actor hiện tại nếu request có user context.</param>
    /// <param name="correlationId">Correlation id dùng để nối audit với request/log.</param>
    /// <returns>Kết quả xét nghiệm sau cập nhật; null nếu bệnh nhân hoặc kết quả không thuộc tenant.</returns>
    public async Task<PatientLabResultEntry?> MarkPatientLabResultReadAsync(
        Guid tenantId,
        Guid patientId,
        Guid labResultId,
        string auditReason,
        string? actorId,
        string? correlationId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (labResultId == Guid.Empty)
            throw new ArgumentException("Lab result id bat buoc.", nameof(labResultId));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi danh dau ket qua xet nghiem da doc.", nameof(auditReason));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var auditEntry = new PatientPortalActionAuditEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            "mark-read",
            "lab-results",
            labResultId.ToString("D"),
            string.Empty,
            "Bệnh nhân đánh dấu kết quả xét nghiệm đã đọc.",
            auditReason.Trim(),
            string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            DateTime.UtcNow);

        return await _repo.MarkPatientLabResultReadAsync(tenantId, patientId, labResultId, auditEntry);
    }

    /// <summary>
    /// Đọc read-model thread tin nhắn mới nhất của một bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="limit">Số thread tối đa client yêu cầu, được clamp trong biên an toàn.</param>
    /// <returns>Danh sách thread tin nhắn, hoặc null nếu bệnh nhân không tồn tại trong tenant.</returns>
    public async Task<IReadOnlyList<PatientMessageThreadEntry>?> ListPatientMessageThreadsAsync(
        Guid tenantId,
        Guid patientId,
        int limit = 20)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var safeLimit = Math.Clamp(limit, 1, 50);
        return await _repo.ListPatientMessageThreadsAsync(tenantId, patientId, safeLimit);
    }

    /// <summary>
    /// Đọc chi tiết một thread tin nhắn của bệnh nhân trong tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần đọc.</param>
    /// <returns>Thread tin nhắn nếu tồn tại; null nếu bệnh nhân hoặc thread không thuộc tenant.</returns>
    public async Task<PatientMessageThreadEntry?> GetPatientMessageThreadAsync(
        Guid tenantId,
        Guid patientId,
        Guid threadId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (threadId == Guid.Empty)
            throw new ArgumentException("Message thread id bat buoc.", nameof(threadId));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        return await _repo.GetPatientMessageThreadAsync(tenantId, patientId, threadId);
    }

    /// <summary>
    /// Đánh dấu thread tin nhắn đã đọc và ghi audit hành động patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc thread.</param>
    /// <param name="threadId">ID thread tin nhắn cần đánh dấu đã đọc.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho hành động mark-read.</param>
    /// <param name="actorId">Actor hiện tại nếu request có user context.</param>
    /// <param name="correlationId">Correlation id dùng để nối audit với request/log.</param>
    /// <returns>Thread tin nhắn sau cập nhật; null nếu bệnh nhân hoặc thread không thuộc tenant.</returns>
    public async Task<PatientMessageThreadEntry?> MarkPatientMessageThreadReadAsync(
        Guid tenantId,
        Guid patientId,
        Guid threadId,
        string auditReason,
        string? actorId,
        string? correlationId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (threadId == Guid.Empty)
            throw new ArgumentException("Message thread id bat buoc.", nameof(threadId));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi danh dau thread tin nhan da doc.", nameof(auditReason));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var auditEntry = new PatientPortalActionAuditEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            "mark-read",
            "messages",
            threadId.ToString("D"),
            string.Empty,
            "Bệnh nhân đánh dấu thread tin nhắn đã đọc.",
            auditReason.Trim(),
            string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            DateTime.UtcNow);

        return await _repo.MarkPatientMessageThreadReadAsync(tenantId, patientId, threadId, auditEntry);
    }

    /// <summary>
    /// Thêm tin nhắn mới của bệnh nhân vào thread patient portal và ghi audit.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân gửi tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn nhận nội dung mới.</param>
    /// <param name="body">Nội dung tin nhắn từ patient portal.</param>
    /// <param name="attachmentName">Tên file đính kèm an toàn nếu request có metadata.</param>
    /// <param name="auditReason">Lý do audit bắt buộc cho hành động gửi tin nhắn.</param>
    /// <param name="actorId">Actor hiện tại nếu request có user context.</param>
    /// <param name="correlationId">Correlation id dùng để nối audit với request/log.</param>
    /// <returns>Thread tin nhắn sau cập nhật; null nếu bệnh nhân hoặc thread không thuộc tenant.</returns>
    public async Task<PatientMessageThreadEntry?> AppendPatientMessageAsync(
        Guid tenantId,
        Guid patientId,
        Guid threadId,
        string body,
        string? attachmentName,
        string auditReason,
        string? actorId,
        string? correlationId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant context bat buoc.", nameof(tenantId));
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id bat buoc.", nameof(patientId));
        if (threadId == Guid.Empty)
            throw new ArgumentException("Message thread id bat buoc.", nameof(threadId));
        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Noi dung tin nhan bat buoc.", nameof(body));
        if (string.IsNullOrWhiteSpace(auditReason))
            throw new ArgumentException("Audit reason bat buoc khi gui tin nhan patient portal.", nameof(auditReason));

        var patient = await _repo.GetByIdAsync(tenantId, patientId);
        if (patient is null)
            return null;

        var message = new PatientMessageAppendEntry(
            Guid.NewGuid(),
            body.Trim(),
            string.IsNullOrWhiteSpace(attachmentName) ? null : attachmentName.Trim(),
            DateTime.UtcNow);
        var auditEntry = new PatientPortalActionAuditEntry(
            Guid.NewGuid(),
            tenantId,
            patientId,
            "send-message",
            "messages",
            threadId.ToString("D"),
            string.Empty,
            "Bệnh nhân gửi tin nhắn trong patient portal.",
            auditReason.Trim(),
            string.IsNullOrWhiteSpace(actorId) ? null : actorId.Trim(),
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            message.SentAtUtc);

        return await _repo.AppendPatientMessageAsync(tenantId, patientId, threadId, message, auditEntry);
    }

    private static void EnsureSensitiveWriteContext(PatientSensitiveWriteContext writeContext)
    {
        if (string.IsNullOrWhiteSpace(writeContext.Operation))
            throw new ArgumentException("Sensitive write operation bat buoc.", nameof(writeContext));
        if (writeContext.FieldKeys.Count == 0)
            throw new ArgumentException("Danh sach field PII bat buoc.", nameof(writeContext));
        if (string.IsNullOrWhiteSpace(writeContext.AuditReason))
            throw new ArgumentException("Audit reason bat buoc khi ghi PII benh nhan.", nameof(writeContext));
    }

    private static string? NormalizePatientStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status) || string.Equals(status, "all", StringComparison.OrdinalIgnoreCase))
            return null;

        var normalized = status.Trim().ToLowerInvariant();
        return normalized switch
        {
            "active" => "active",
            "inactive" => "inactive",
            _ => throw new ArgumentException("Trang thai benh nhan khong hop le.", nameof(status))
        };
    }

    private static string? NormalizeLastVisitFilter(string? lastVisit)
    {
        if (string.IsNullOrWhiteSpace(lastVisit) || string.Equals(lastVisit, "all", StringComparison.OrdinalIgnoreCase))
            return null;

        var normalized = lastVisit.Trim().ToLowerInvariant();
        return normalized switch
        {
            "recent" => "recent",
            "stale" => "stale",
            "none" => "none",
            _ => throw new ArgumentException("Filter lan kham gan nhat khong hop le.", nameof(lastVisit))
        };
    }
}
