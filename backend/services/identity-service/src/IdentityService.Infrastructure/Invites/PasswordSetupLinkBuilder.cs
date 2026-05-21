using IdentityService.Application.Invites;
using Microsoft.Extensions.Options;

namespace IdentityService.Infrastructure.Invites;

/// <summary>
/// Dựng URL đặt mật khẩu từ base URL cấu hình và token mới cấp.
/// </summary>
public sealed class PasswordSetupLinkBuilder : IPasswordSetupLinkBuilder
{
    private readonly InviteEmailDeliveryWorkerOptions _options;

    /// <summary>
    /// Khởi tạo link builder với options worker đã bind.
    /// </summary>
    /// <param name="options">Options chứa PasswordSetupBaseUrl.</param>
    public PasswordSetupLinkBuilder(IOptions<InviteEmailDeliveryWorkerOptions> options)
    {
        _options = options.Value;
    }

    /// <inheritdoc />
    public string BuildSetupLink(Guid tokenId, string rawToken)
    {
        var baseUri = _options.ResolvePasswordSetupBaseUrl();
        var builder = new UriBuilder(baseUri);
        var existingQuery = builder.Query.TrimStart('?');
        var tokenQuery = $"tokenId={Uri.EscapeDataString(tokenId.ToString())}&token={Uri.EscapeDataString(rawToken)}";
        builder.Query = string.IsNullOrWhiteSpace(existingQuery)
            ? tokenQuery
            : $"{existingQuery}&{tokenQuery}";

        return builder.Uri.ToString();
    }
}
