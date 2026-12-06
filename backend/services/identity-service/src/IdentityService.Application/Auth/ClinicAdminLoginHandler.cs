using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Application.Auth;

/// <summary>
/// Use case provider-free cho Clinic Admin đăng nhập sau khi hoàn tất invite password setup.
/// </summary>
public sealed class ClinicAdminLoginHandler
{
    private readonly IClinicAdminLoginRepository _repository;
    private readonly IClinicAdminTokenIssuer? _tokenIssuer;
    private readonly IRefreshTokenService? _refreshTokenService;

    /// <summary>
    /// Tạo handler với repository xác thực Clinic Admin của Identity Service.
    /// </summary>
    /// <param name="repository">Repository đọc user/role/password hash tenant-scoped.</param>
    public ClinicAdminLoginHandler(IClinicAdminLoginRepository repository)
        : this(repository, tokenIssuer: null, refreshTokenService: null)
    {
    }

    /// <summary>
    /// Tạo handler với repository xác thực, issuer token và refresh token service tùy chọn.
    /// </summary>
    /// <param name="repository">Repository đọc user/role/password hash tenant-scoped.</param>
    /// <param name="tokenIssuer">Issuer phát JWT nội bộ nếu runtime đã bật cấu hình.</param>
    /// <param name="refreshTokenService">Service cấp refresh token khi phát JWT access token.</param>
    public ClinicAdminLoginHandler(
        IClinicAdminLoginRepository repository,
        IClinicAdminTokenIssuer? tokenIssuer,
        IRefreshTokenService? refreshTokenService = null)
    {
        _repository = repository;
        _tokenIssuer = tokenIssuer;
        _refreshTokenService = refreshTokenService;
    }

    /// <summary>
    /// Xác thực Clinic Admin bằng tenant, email và mật khẩu.
    /// </summary>
    /// <param name="request">Payload login do client gửi lên public Identity endpoint.</param>
    /// <param name="cancellationToken">Token hủy thao tác persistence.</param>
    /// <returns>Kết quả login provider-free hoặc lỗi validation/invalid credentials generic.</returns>
    public async Task<Result<ClinicAdminLoginResponse>> LoginAsync(
        ClinicAdminLoginRequest request,
        CancellationToken cancellationToken)
    {
        var validation = Validate(request);
        if (validation is not null)
        {
            return Result<ClinicAdminLoginResponse>.Failure(validation);
        }

        var model = new ClinicAdminLoginModel(
            request.TenantId,
            request.Email.Trim().ToLowerInvariant(),
            request.Password);
        var response = await _repository.LoginAsync(model, cancellationToken);

        if (response is null)
        {
            return Result<ClinicAdminLoginResponse>.Failure(new Error(
                "identity.clinic_admin_login.invalid_credentials",
                "Invalid credentials."));
        }

        if (_tokenIssuer is null)
        {
            return Result<ClinicAdminLoginResponse>.Success(response);
        }

        var token = await _tokenIssuer.IssueAsync(response, cancellationToken);
        if (token is null)
        {
            return Result<ClinicAdminLoginResponse>.Success(response);
        }

        string? refreshToken = null;
        if (_refreshTokenService is not null)
        {
            var issuedRefresh = await _refreshTokenService.IssueAsync(
                response.TenantId,
                response.UserId,
                RefreshTokenSubjectTypes.ClinicAdmin,
                response.Role,
                cancellationToken);
            refreshToken = issuedRefresh.RefreshToken;
        }

        return Result<ClinicAdminLoginResponse>.Success(response with
        {
            AuthMode = "jwt-internal",
            AccessToken = token.AccessToken,
            TokenType = token.TokenType,
            ExpiresAtUtc = token.ExpiresAtUtc,
            ClaimsMode = token.ClaimsMode,
            RefreshToken = refreshToken
        });
    }

    private static Error? Validate(ClinicAdminLoginRequest request)
    {
        var details = new Dictionary<string, string[]>();

        if (request.TenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            details["email"] = ["Email is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            details["password"] = ["Password is required."];
        }

        return details.Count == 0
            ? null
            : new Error(
                "identity.clinic_admin_login.validation",
                "Clinic Admin login request is invalid.",
                details);
    }
}
