using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.PasswordSetup;

/// <summary>
/// Use case hoàn tất đặt mật khẩu lần đầu cho user pending được tạo từ Clinic Admin invite.
/// </summary>
public sealed class PasswordSetupHandler
{
    private const int MinimumPasswordLength = 12;
    private readonly IPasswordSetupRepository _repository;

    /// <summary>
    /// Tạo handler với repository đặt mật khẩu của Identity Service.
    /// </summary>
    /// <param name="repository">Repository thực hiện transaction xác thực token và kích hoạt user.</param>
    public PasswordSetupHandler(IPasswordSetupRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Hoàn tất đặt mật khẩu nếu token hợp lệ và chưa hết hạn.
    /// </summary>
    /// <param name="request">Request từ link đặt mật khẩu.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả chứa user đã active hoặc lỗi validation/token không hợp lệ.</returns>
    public async Task<Result<CompletePasswordSetupResponse>> CompletePasswordSetupAsync(
        CompletePasswordSetupRequest request,
        CancellationToken cancellationToken)
    {
        var validation = Validate(request);
        if (validation is not null)
        {
            return Result<CompletePasswordSetupResponse>.Failure(validation);
        }

        var model = new PasswordSetupCompleteModel(
            request.TokenId,
            request.Token.Trim(),
            request.NewPassword);
        var response = await _repository.CompleteAsync(model, cancellationToken);

        return response is null
            ? Result<CompletePasswordSetupResponse>.Failure(new Error(
                "identity.password_setup.invalid_token",
                "Password setup token is invalid, expired, or already used."))
            : Result<CompletePasswordSetupResponse>.Success(response);
    }

    private static Error? Validate(CompletePasswordSetupRequest request)
    {
        var details = new Dictionary<string, string[]>();

        if (request.TokenId == Guid.Empty)
        {
            details["tokenId"] = ["Token id is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            details["token"] = ["Token is required."];
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword)
            || request.NewPassword.Length < MinimumPasswordLength)
        {
            details["newPassword"] = [$"Password must contain at least {MinimumPasswordLength} characters."];
        }

        return details.Count == 0
            ? null
            : new Error(
                "identity.password_setup.validation",
                "Password setup request is invalid.",
                details);
    }
}
