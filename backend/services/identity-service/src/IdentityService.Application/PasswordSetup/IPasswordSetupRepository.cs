using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.PasswordSetup;

/// <summary>
/// Port persistence cho luồng đặt mật khẩu lần đầu của user pending trong Identity Service.
/// </summary>
public interface IPasswordSetupRepository
{
    /// <summary>
    /// Xác thực token đặt mật khẩu, lưu password hash và kích hoạt user nếu token hợp lệ.
    /// </summary>
    /// <param name="model">Dữ liệu token và mật khẩu mới đã qua validation ở Application layer.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Thông tin user đã kích hoạt, hoặc null nếu token không hợp lệ/hết hạn/đã dùng.</returns>
    Task<CompletePasswordSetupResponse?> CompleteAsync(
        PasswordSetupCompleteModel model,
        CancellationToken cancellationToken);
}

/// <summary>
/// Dữ liệu nội bộ dùng để hoàn tất đặt mật khẩu lần đầu.
/// </summary>
/// <param name="TokenId">Định danh token đặt mật khẩu.</param>
/// <param name="RawToken">Raw token từ link/email để hash và đối chiếu với database.</param>
/// <param name="NewPassword">Mật khẩu mới cần hash trước khi lưu.</param>
public sealed record PasswordSetupCompleteModel(
    Guid TokenId,
    string RawToken,
    string NewPassword);
