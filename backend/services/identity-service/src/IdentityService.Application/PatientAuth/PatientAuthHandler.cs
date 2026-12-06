using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Auth;

namespace IdentityService.Application.PatientAuth;

/// <summary>
/// Use case đăng ký, đăng nhập, quên mật khẩu và xác thực OTP cho tài khoản bệnh nhân theo từng tenant.
/// </summary>
public sealed class PatientAuthHandler
{
    private const int MinimumPasswordLength = 8;

    private static readonly HashSet<string> AllowedOtpPurposes = new(StringComparer.Ordinal)
    {
        "register_verify",
        "password_reset",
        "login_otp"
    };

    private readonly IPatientAuthRepository _repository;
    private readonly ICustomerPatientLinker _patientLinker;
    private readonly IPatientTokenIssuer _tokenIssuer;
    private readonly IPatientPasswordHasher _passwordHasher;
    private readonly IPatientOtpDeliveryPolicy _otpPolicy;
    private readonly IRefreshTokenService? _refreshTokenService;

    public PatientAuthHandler(
        IPatientAuthRepository repository,
        ICustomerPatientLinker patientLinker,
        IPatientTokenIssuer tokenIssuer,
        IPatientPasswordHasher passwordHasher,
        IPatientOtpDeliveryPolicy otpPolicy,
        IRefreshTokenService? refreshTokenService = null)
    {
        _repository = repository;
        _patientLinker = patientLinker;
        _tokenIssuer = tokenIssuer;
        _passwordHasher = passwordHasher;
        _otpPolicy = otpPolicy;
        _refreshTokenService = refreshTokenService;
    }

    /// <summary>
    /// Đăng ký tài khoản bệnh nhân mới, liên kết `patient_id` sang Customer Service và tạo thử thách OTP 6 chữ số.
    /// </summary>
    public async Task<Result<PatientRegisterResponse>> RegisterAsync(
        Guid tenantId,
        PatientRegisterRequest request,
        CancellationToken cancellationToken)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id is required."];
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            details["fullName"] = ["Full name is required."];
        }

        if (!IsValidEmail(request.Email))
        {
            details["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinimumPasswordLength)
        {
            details["password"] = [$"Password must be at least {MinimumPasswordLength} characters."];
        }

        if (details.Count > 0)
        {
            return Result<PatientRegisterResponse>.Failure(new Error(
                "identity.patient_auth.validation",
                "Patient registration request is invalid.",
                details));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var existing = await _repository.GetAccountByEmailAsync(tenantId, normalizedEmail, cancellationToken);
        if (existing is not null)
        {
            return Result<PatientRegisterResponse>.Failure(new Error(
                "identity.patient_auth.email_exists",
                "An account with this email already exists for the clinic."));
        }

        var fullName = request.FullName.Trim();
        var phone = request.Phone?.Trim() ?? string.Empty;
        var patientId = await _patientLinker.ResolvePatientIdAsync(
            tenantId,
            fullName,
            normalizedEmail,
            phone,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var accountId = Guid.NewGuid();
        var account = new PatientAccountRecord(
            accountId,
            tenantId,
            patientId,
            fullName,
            normalizedEmail,
            phone,
            _passwordHasher.HashPassword(request.Password),
            IsVerified: false,
            Status: "pending_verification",
            LastLoginAtUtc: null,
            CreatedAtUtc: now,
            UpdatedAtUtc: now);

        var otpCode = GenerateSixDigitOtp();
        var expiresAtUtc = now.Add(_otpPolicy.OtpTtl);
        var deliveryMode = _otpPolicy.ExternalProviderEnabled ? "external-provider" : "dev-sandbox";
        var challenge = new PatientOtpChallengeRecord(
            Guid.NewGuid(),
            tenantId,
            accountId,
            normalizedEmail,
            "register_verify",
            ComputeSha256Hex(otpCode),
            expiresAtUtc,
            ConsumedAtUtc: null,
            AttemptCount: 0,
            DeliveryChannel: _otpPolicy.ExternalProviderEnabled ? "email" : "dev-sandbox",
            OutboxStatus: _otpPolicy.ExternalProviderEnabled ? "queued" : "queued_provider_free",
            CreatedAtUtc: now);

        var created = await _repository.CreateAccountWithOtpAsync(account, challenge, cancellationToken);
        if (!created)
        {
            return Result<PatientRegisterResponse>.Failure(new Error(
                "identity.patient_auth.email_exists",
                "An account with this email already exists for the clinic."));
        }

        return Result<PatientRegisterResponse>.Success(new PatientRegisterResponse(
            account.Id,
            account.PatientId,
            account.TenantId,
            account.FullName,
            account.Email,
            account.Status,
            VerificationRequired: true,
            expiresAtUtc,
            DevSandboxOtp: _otpPolicy.ExternalProviderEnabled ? null : otpCode,
            deliveryMode));
    }

    /// <summary>
    /// Đăng nhập tài khoản bệnh nhân, bảo đảm `patient_id` đã được liên kết và cấp JWT có `role = "patient"`.
    /// </summary>
    public async Task<Result<PatientLoginResponse>> LoginAsync(
        Guid tenantId,
        PatientLoginRequest request,
        CancellationToken cancellationToken)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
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

        if (details.Count > 0)
        {
            return Result<PatientLoginResponse>.Failure(new Error(
                "identity.patient_auth.validation",
                "Patient login request is invalid.",
                details));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var account = await _repository.GetAccountByEmailAsync(tenantId, normalizedEmail, cancellationToken);
        if (account is null
            || string.Equals(account.Status, "locked", StringComparison.OrdinalIgnoreCase)
            || !_passwordHasher.VerifyPassword(request.Password, account.PasswordHash))
        {
            return Result<PatientLoginResponse>.Failure(new Error(
                "identity.patient_auth.invalid_credentials",
                "Invalid email or password."));
        }

        if (account.PatientId is null || account.PatientId == Guid.Empty)
        {
            var resolvedPatientId = await _patientLinker.ResolvePatientIdAsync(
                tenantId,
                account.FullName,
                account.Email,
                account.Phone,
                cancellationToken);
            if (resolvedPatientId is null || resolvedPatientId == Guid.Empty)
            {
                return Result<PatientLoginResponse>.Failure(new Error(
                    "identity.patient_auth.patient_link_unavailable",
                    "Patient profile linkage is currently unavailable."));
            }

            await _repository.UpdatePatientIdAsync(tenantId, account.Id, resolvedPatientId.Value, cancellationToken);
            account = account with { PatientId = resolvedPatientId.Value };
        }

        var now = DateTimeOffset.UtcNow;
        await _repository.UpdateLastLoginAsync(tenantId, account.Id, now, cancellationToken);
        var token = await _tokenIssuer.IssueAsync(account, cancellationToken);

        string? refreshToken = null;
        if (_refreshTokenService is not null)
        {
            var issuedRefresh = await _refreshTokenService.IssueAsync(
                account.TenantId,
                account.Id,
                RefreshTokenSubjectTypes.Patient,
                RoleNames.Patient,
                cancellationToken);
            refreshToken = issuedRefresh.RefreshToken;
        }

        return Result<PatientLoginResponse>.Success(new PatientLoginResponse(
            token.AccessToken,
            token.TokenType,
            token.ExpiresAtUtc,
            account.TenantId,
            account.Id,
            account.PatientId!.Value,
            account.FullName,
            account.Email,
            RoleNames.Patient,
            token.AuthMode,
            token.ClaimsMode,
            refreshToken));
    }

    /// <summary>
    /// Tạo thử thách OTP khôi phục mật khẩu; phản hồi đồng nhất anti-enumeration ngay cả khi email không tồn tại.
    /// </summary>
    public async Task<Result<PatientForgotPasswordResponse>> ForgotPasswordAsync(
        Guid tenantId,
        PatientForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id is required."];
        }

        if (!IsValidEmail(request.Email))
        {
            details["email"] = ["A valid email address is required."];
        }

        if (details.Count > 0)
        {
            return Result<PatientForgotPasswordResponse>.Failure(new Error(
                "identity.patient_auth.validation",
                "Forgot password request is invalid.",
                details));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var deliveryMode = _otpPolicy.ExternalProviderEnabled ? "external-provider" : "dev-sandbox";
        const string neutralMessage = "If the email is registered with this clinic, a 6-digit recovery OTP has been generated.";

        var account = await _repository.GetAccountByEmailAsync(tenantId, normalizedEmail, cancellationToken);
        if (account is null)
        {
            return Result<PatientForgotPasswordResponse>.Success(new PatientForgotPasswordResponse(
                tenantId,
                normalizedEmail,
                Accepted: true,
                ExpiresAtUtc: null,
                DevSandboxOtp: null,
                deliveryMode,
                neutralMessage));
        }

        var now = DateTimeOffset.UtcNow;
        var otpCode = GenerateSixDigitOtp();
        var expiresAtUtc = now.Add(_otpPolicy.OtpTtl);
        var challenge = new PatientOtpChallengeRecord(
            Guid.NewGuid(),
            tenantId,
            account.Id,
            normalizedEmail,
            "password_reset",
            ComputeSha256Hex(otpCode),
            expiresAtUtc,
            ConsumedAtUtc: null,
            AttemptCount: 0,
            DeliveryChannel: _otpPolicy.ExternalProviderEnabled ? "email" : "dev-sandbox",
            OutboxStatus: _otpPolicy.ExternalProviderEnabled ? "queued" : "queued_provider_free",
            CreatedAtUtc: now);

        await _repository.CreateOtpChallengeAsync(challenge, cancellationToken);

        return Result<PatientForgotPasswordResponse>.Success(new PatientForgotPasswordResponse(
            tenantId,
            normalizedEmail,
            Accepted: true,
            expiresAtUtc,
            DevSandboxOtp: _otpPolicy.ExternalProviderEnabled ? null : otpCode,
            deliveryMode,
            neutralMessage));
    }

    /// <summary>
    /// Xác thực mã OTP 6 chữ số (giới hạn số lần thử và thời hạn), kích hoạt tài khoản hoặc đặt lại mật khẩu và phát JWT khi đăng ký.
    /// </summary>
    public async Task<Result<PatientVerifyOtpResponse>> VerifyOtpAsync(
        Guid tenantId,
        PatientVerifyOtpRequest request,
        CancellationToken cancellationToken)
    {
        var details = new Dictionary<string, string[]>();
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id is required."];
        }

        if (!IsValidEmail(request.Email))
        {
            details["email"] = ["A valid email address is required."];
        }

        var normalizedPurpose = request.Purpose?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!AllowedOtpPurposes.Contains(normalizedPurpose))
        {
            details["purpose"] = ["Purpose must be register_verify, password_reset or login_otp."];
        }

        var normalizedOtp = request.OtpCode?.Trim() ?? string.Empty;
        if (normalizedOtp.Length != 6 || !normalizedOtp.All(char.IsDigit))
        {
            details["otpCode"] = ["OTP code must be a 6-digit numeric value."];
        }

        string? newPasswordHash = null;
        if (string.Equals(normalizedPurpose, "password_reset", StringComparison.Ordinal)
            && !string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Length < MinimumPasswordLength)
            {
                details["newPassword"] = [$"New password must be at least {MinimumPasswordLength} characters."];
            }
            else
            {
                newPasswordHash = _passwordHasher.HashPassword(request.NewPassword);
            }
        }

        if (details.Count > 0)
        {
            return Result<PatientVerifyOtpResponse>.Failure(new Error(
                "identity.patient_otp.validation",
                "OTP verification request is invalid.",
                details));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var challenge = await _repository.GetLatestActiveOtpChallengeAsync(
            tenantId,
            normalizedEmail,
            normalizedPurpose,
            cancellationToken);
        if (challenge is null || challenge.ConsumedAtUtc is not null)
        {
            return Result<PatientVerifyOtpResponse>.Failure(new Error(
                "identity.patient_otp.invalid_or_expired",
                "OTP challenge was not found or has already been used."));
        }

        var now = DateTimeOffset.UtcNow;
        if (challenge.ExpiresAtUtc <= now)
        {
            return Result<PatientVerifyOtpResponse>.Failure(new Error(
                "identity.patient_otp.expired",
                "OTP code has expired."));
        }

        if (challenge.AttemptCount >= _otpPolicy.MaxAttempts)
        {
            return Result<PatientVerifyOtpResponse>.Failure(new Error(
                "identity.patient_otp.max_attempts_exceeded",
                "Maximum OTP verification attempts exceeded."));
        }

        var expectedBytes = Encoding.UTF8.GetBytes(challenge.OtpHash);
        var actualBytes = Encoding.UTF8.GetBytes(ComputeSha256Hex(normalizedOtp));
        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
        {
            await _repository.IncrementOtpAttemptAsync(tenantId, challenge.Id, cancellationToken);
            return Result<PatientVerifyOtpResponse>.Failure(new Error(
                "identity.patient_otp.invalid_code",
                "OTP code is incorrect."));
        }

        var account = await _repository.GetAccountByEmailAsync(tenantId, normalizedEmail, cancellationToken);
        Guid? resolvedPatientId = account?.PatientId;
        if (account is not null && (resolvedPatientId is null || resolvedPatientId == Guid.Empty))
        {
            resolvedPatientId = await _patientLinker.ResolvePatientIdAsync(
                tenantId,
                account.FullName,
                account.Email,
                account.Phone,
                cancellationToken);
        }

        await _repository.CompleteOtpVerificationAsync(
            tenantId,
            challenge.Id,
            account?.Id,
            normalizedPurpose,
            newPasswordHash,
            resolvedPatientId,
            now,
            cancellationToken);

        PatientIssuedToken? issuedToken = null;
        if (account is not null
            && normalizedPurpose is "register_verify" or "login_otp"
            && resolvedPatientId is not null
            && resolvedPatientId != Guid.Empty)
        {
            var updatedAccount = account with
            {
                PatientId = resolvedPatientId,
                IsVerified = true,
                Status = "active"
            };
            issuedToken = await _tokenIssuer.IssueAsync(updatedAccount, cancellationToken);
        }

        return Result<PatientVerifyOtpResponse>.Success(new PatientVerifyOtpResponse(
            tenantId,
            account?.Id,
            resolvedPatientId,
            normalizedEmail,
            normalizedPurpose,
            Verified: true,
            PasswordUpdated: newPasswordHash is not null,
            issuedToken?.AccessToken,
            issuedToken?.TokenType,
            issuedToken?.ExpiresAtUtc,
            account?.FullName,
            issuedToken is null ? null : RoleNames.Patient,
            issuedToken?.AuthMode ?? "none",
            issuedToken?.ClaimsMode ?? "none"));
    }

    private static string GenerateSixDigitOtp()
    {
        return RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString("D6");
    }

    private static string ComputeSha256Hex(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }

    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var trimmed = email.Trim();
        try
        {
            var addr = new MailAddress(trimmed);
            return string.Equals(addr.Address, trimmed, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
