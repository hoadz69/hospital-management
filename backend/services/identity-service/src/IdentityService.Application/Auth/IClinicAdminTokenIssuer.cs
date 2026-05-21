using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.Auth;

/// <summary>
/// Port phát token sau khi Clinic Admin đã được xác thực bằng read model Identity.
/// </summary>
public interface IClinicAdminTokenIssuer
{
    /// <summary>
    /// Phát access token cho thông tin đăng nhập hợp lệ, hoặc trả null khi issuer đang tắt.
    /// </summary>
    /// <param name="login">Thông tin user/tenant/role đã xác thực thành công.</param>
    /// <param name="cancellationToken">Token hủy thao tác phát token.</param>
    /// <returns>Token đã ký nếu issuer bật, hoặc null nếu login vẫn ở chế độ placeholder.</returns>
    Task<ClinicAdminLoginToken?> IssueAsync(
        ClinicAdminLoginResponse login,
        CancellationToken cancellationToken);
}

/// <summary>
/// Token đăng nhập đã được phát cho Clinic Admin.
/// </summary>
/// <param name="AccessToken">Chuỗi JWT access token đã ký.</param>
/// <param name="TokenType">Loại token để client gửi lại trong Authorization header.</param>
/// <param name="ExpiresAtUtc">Thời điểm token hết hạn theo UTC.</param>
/// <param name="ClaimsMode">Mô tả kiểu claim được đóng gói trong token.</param>
public sealed record ClinicAdminLoginToken(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    string ClaimsMode);
