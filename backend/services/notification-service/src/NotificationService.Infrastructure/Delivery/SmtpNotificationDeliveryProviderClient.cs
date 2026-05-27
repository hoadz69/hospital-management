using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NotificationService.Application.Notifications;

namespace NotificationService.Infrastructure.Delivery;

/// <summary>
/// SMTP provider gửi email và xác nhận local in-app delivery khi worker được bật bằng cấu hình runtime.
/// </summary>
public sealed class SmtpNotificationDeliveryProviderClient : INotificationDeliveryProviderClient
{
    private readonly NotificationDeliveryWorkerOptions _options;

    /// <summary>
    /// Khởi tạo SMTP provider với options đã bind/validate.
    /// </summary>
    /// <param name="options">Options chứa SMTP host/from/credential env name.</param>
    public SmtpNotificationDeliveryProviderClient(IOptions<NotificationDeliveryWorkerOptions> options)
    {
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<NotificationDeliveryProviderResult> DeliverAsync(
        NotificationDeliveryWorkItem item,
        CancellationToken cancellationToken)
    {
        if (string.Equals(item.Channel, "in-app", StringComparison.OrdinalIgnoreCase))
        {
            return NotificationDeliveryProviderResult.Success($"local-in-app:{item.OutboxId:N}");
        }

        if (!string.Equals(item.Channel, "email", StringComparison.OrdinalIgnoreCase))
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.channel_unsupported",
                $"Notification delivery provider does not support channel '{item.Channel}'.");
        }

        if (!_options.HasUsableSmtpConfiguration())
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.smtp_config_missing",
                "Notification delivery SMTP configuration is missing or invalid.");
        }

        var mailResult = TryBuildMailMessage(item, out var mail);
        if (!mailResult.IsSuccess)
        {
            return mailResult;
        }

        using (var mailMessage = mail!)
        using (var client = new SmtpClient(_options.SmtpHost!, _options.SmtpPort)
        {
            EnableSsl = _options.SmtpUseSsl
        })
        {
            var password = ResolveSmtpPassword();
            if (!string.IsNullOrWhiteSpace(_options.SmtpUsername) && !string.IsNullOrWhiteSpace(password))
            {
                client.Credentials = new NetworkCredential(_options.SmtpUsername, password);
            }

            await client.SendMailAsync(mailMessage, cancellationToken);
        }

        return NotificationDeliveryProviderResult.Success($"smtp:{item.OutboxId:N}");
    }

    private NotificationDeliveryProviderResult TryBuildMailMessage(
        NotificationDeliveryWorkItem item,
        out MailMessage? mail)
    {
        mail = null;

        try
        {
            using var payload = JsonDocument.Parse(item.ProviderPayloadJson);
            var root = payload.RootElement;
            var recipient = GetString(root, "recipientEmail")
                ?? GetString(root, "toEmail")
                ?? GetString(root, "email");

            if (string.IsNullOrWhiteSpace(recipient) || !recipient.Contains('@', StringComparison.Ordinal))
            {
                return NotificationDeliveryProviderResult.Failure(
                    "notification_delivery_provider.recipient_missing",
                    "Notification delivery email recipient is missing from provider payload.");
            }

            var subject = GetString(root, "title")
                ?? item.EventLabel
                ?? item.EventId;
            var body = BuildBody(item, root);

            mail = new MailMessage
            {
                From = new MailAddress(_options.SmtpFromEmail!, _options.SmtpFromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            mail.To.Add(recipient);

            return NotificationDeliveryProviderResult.Success("mail-message-ready");
        }
        catch (JsonException)
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.payload_invalid",
                "Notification delivery provider payload is not valid JSON.");
        }
        catch (FormatException)
        {
            return NotificationDeliveryProviderResult.Failure(
                "notification_delivery_provider.email_invalid",
                "Notification delivery email address format is invalid.");
        }
    }

    private static string BuildBody(NotificationDeliveryWorkItem item, JsonElement root)
    {
        var message = GetString(root, "message") ?? $"Notification event {item.EventId} is ready.";
        return string.Join(
            Environment.NewLine,
            message,
            string.Empty,
            $"Event: {item.EventLabel}",
            $"Tenant: {item.TenantId}",
            $"Source: {item.SourceType}/{item.SourceId}",
            $"Outbox: {item.OutboxId}");
    }

    private static string? GetString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private string? ResolveSmtpPassword()
    {
        return string.IsNullOrWhiteSpace(_options.SmtpPasswordEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(_options.SmtpPasswordEnvironmentVariable);
    }
}
