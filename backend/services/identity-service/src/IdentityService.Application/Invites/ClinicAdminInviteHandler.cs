using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.Invites;

/// <summary>
/// Handler provider-free cho contract Owner Super Admin mời Clinic Admin vào tenant.
/// </summary>
public sealed class ClinicAdminInviteHandler
{
    private readonly IClinicAdminInviteRepository _repository;

    /// <summary>
    /// Khởi tạo handler với repository lời mời Clinic Admin.
    /// </summary>
    /// <param name="repository">Repository persistence thuộc Identity Service.</param>
    public ClinicAdminInviteHandler(IClinicAdminInviteRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Tạo lời mời Clinic Admin sau khi validate input bắt buộc.
    /// </summary>
    /// <param name="tenantId">Tenant được Owner Super Admin chọn để mời Clinic Admin.</param>
    /// <param name="request">Payload lời mời gồm email, actor và lý do audit.</param>
    /// <param name="cancellationToken">Token hủy thao tác persistence.</param>
    /// <returns>Kết quả chứa lời mời đã persist hoặc lỗi validation.</returns>
    public async Task<Result<OwnerClinicAdminInviteResponse>> CreateClinicAdminInviteAsync(
        Guid tenantId,
        OwnerClinicAdminInviteRequest request,
        CancellationToken cancellationToken)
    {
        var validation = Validate(request);
        if (validation is not null)
        {
            return Result<OwnerClinicAdminInviteResponse>.Failure(validation);
        }

        var invite = new ClinicAdminInviteCreateModel(
            tenantId,
            request.Email.Trim().ToLowerInvariant(),
            request.RequestedBy.Trim(),
            request.Reason.Trim());

        var response = await _repository.CreateAsync(invite, cancellationToken);
        return Result<OwnerClinicAdminInviteResponse>.Success(response);
    }

    private static Error? Validate(OwnerClinicAdminInviteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return Validation("email", "Clinic Admin invite email is required.");
        }

        if (!request.Email.Contains('@', StringComparison.Ordinal))
        {
            return Validation("email", "Clinic Admin invite email must be valid.");
        }

        if (string.IsNullOrWhiteSpace(request.RequestedBy))
        {
            return Validation("requestedBy", "Requested by is required.");
        }

        return string.IsNullOrWhiteSpace(request.Reason)
            ? Validation("reason", "Reason is required.")
            : null;
    }

    private static Error Validation(string field, string message)
    {
        return new Error(
            "identity.invite.validation",
            message,
            new Dictionary<string, string[]> { [field] = [message] });
    }
}
