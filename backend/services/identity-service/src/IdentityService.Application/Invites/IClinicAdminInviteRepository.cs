using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.Invites;

/// <summary>
/// Port persistence cho lời mời Clinic Admin thuộc tenant trong Identity Service.
/// </summary>
public interface IClinicAdminInviteRepository
{
    /// <summary>
    /// Ghi lời mời Clinic Admin đã được Application validate.
    /// </summary>
    /// <param name="invite">Payload lời mời đã chuẩn hóa để persist.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Lời mời đã được persist và sẵn sàng cho provider gửi email sau này.</returns>
    Task<OwnerClinicAdminInviteResponse> CreateAsync(
        ClinicAdminInviteCreateModel invite,
        CancellationToken cancellationToken);
}

/// <summary>
/// Model nội bộ Application để tạo lời mời Clinic Admin đã validate.
/// </summary>
/// <param name="TenantId">Tenant nhận lời mời.</param>
/// <param name="Email">Email Clinic Admin đã chuẩn hóa.</param>
/// <param name="RequestedBy">Actor Owner Super Admin tạo lời mời.</param>
/// <param name="Reason">Lý do audit khi tạo lời mời.</param>
public sealed record ClinicAdminInviteCreateModel(
    Guid TenantId,
    string Email,
    string RequestedBy,
    string Reason);
