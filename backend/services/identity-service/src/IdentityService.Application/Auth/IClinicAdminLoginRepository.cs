using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.Auth;

/// <summary>
/// Port persistence cho luồng Clinic Admin đăng nhập bằng email/password trong Identity Service.
/// </summary>
public interface IClinicAdminLoginRepository
{
    /// <summary>
    /// Xác thực Clinic Admin active trong tenant bằng email đã chuẩn hóa và mật khẩu plaintext.
    /// </summary>
    /// <param name="model">Dữ liệu đăng nhập đã qua validation ở Application layer.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Thông tin đăng nhập provider-free nếu hợp lệ, hoặc null cho mọi trường hợp invalid credentials.</returns>
    Task<ClinicAdminLoginResponse?> LoginAsync(
        ClinicAdminLoginModel model,
        CancellationToken cancellationToken);
}

/// <summary>
/// Dữ liệu nội bộ dùng để xác thực Clinic Admin bằng read model Identity.
/// </summary>
/// <param name="TenantId">Tenant cần giới hạn khi tìm user.</param>
/// <param name="Email">Email đã chuẩn hóa lower-case để lookup trong tenant.</param>
/// <param name="Password">Mật khẩu plaintext từ request để kiểm tra với stored hash.</param>
public sealed record ClinicAdminLoginModel(
    Guid TenantId,
    string Email,
    string Password);
