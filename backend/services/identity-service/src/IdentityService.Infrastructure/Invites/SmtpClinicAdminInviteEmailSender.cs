using System.Net;
using System.Net.Mail;
using IdentityService.Application.Invites;
using Microsoft.Extensions.Options;

namespace IdentityService.Infrastructure.Invites;

/// <summary>
/// SMTP provider gửi email invite Clinic Admin khi worker được bật bằng cấu hình runtime.
/// </summary>
public sealed class SmtpClinicAdminInviteEmailSender : IClinicAdminInviteEmailSender
{
    private readonly InviteEmailDeliveryWorkerOptions _options;

    /// <summary>
    /// Khởi tạo SMTP sender với options provider đã bind.
    /// </summary>
    /// <param name="options">Options chứa SMTP host/from/credential env name.</param>
    public SmtpClinicAdminInviteEmailSender(IOptions<InviteEmailDeliveryWorkerOptions> options)
    {
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<InviteEmailSendResult> SendAsync(
        ClinicAdminInviteEmailMessage message,
        CancellationToken cancellationToken)
    {
        if (!_options.HasValidSmtpConfiguration())
        {
            return InviteEmailSendResult.Failure(
                "invite_email.smtp.config_missing",
                "Invite email SMTP configuration is missing or invalid.");
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(_options.SmtpFromEmail!, _options.SmtpFromName),
            Subject = "Set up your Clinic SaaS admin account",
            Body = BuildBody(message),
            IsBodyHtml = false
        };
        mail.To.Add(message.RecipientEmail);

        using var client = new SmtpClient(_options.SmtpHost!, _options.SmtpPort)
        {
            EnableSsl = _options.SmtpUseSsl
        };

        var password = ResolveSmtpPassword();
        if (!string.IsNullOrWhiteSpace(_options.SmtpUsername) && !string.IsNullOrWhiteSpace(password))
        {
            client.Credentials = new NetworkCredential(_options.SmtpUsername, password);
        }

        await client.SendMailAsync(mail, cancellationToken);
        return InviteEmailSendResult.Success();
    }

    private static string BuildBody(ClinicAdminInviteEmailMessage message)
    {
        return string.Join(
            Environment.NewLine,
            "You have been invited to manage a Clinic SaaS tenant.",
            string.Empty,
            "Open this link to set your password:",
            message.SetupUrl,
            string.Empty,
            $"This link expires at {message.ExpiresAtUtc:O}.");
    }

    private string? ResolveSmtpPassword()
    {
        return string.IsNullOrWhiteSpace(_options.SmtpPasswordEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(_options.SmtpPasswordEnvironmentVariable);
    }
}
