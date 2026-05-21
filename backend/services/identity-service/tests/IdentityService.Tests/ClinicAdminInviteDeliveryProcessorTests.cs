using IdentityService.Application.Invites;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho processor gửi email invite Clinic Admin trong Identity Service.
/// </summary>
public sealed class ClinicAdminInviteDeliveryProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_NoQueuedOutbox_ReturnsFalseWithoutSendingEmail()
    {
        var repository = new RecordingInviteDeliveryRepository();
        var sender = new RecordingInviteEmailSender();
        var processor = new ClinicAdminInviteDeliveryProcessor(
            repository,
            sender,
            new StaticSetupLinkBuilder());

        var processed = await processor.ProcessNextAsync(
            TimeSpan.FromMinutes(5),
            TimeSpan.FromDays(7),
            CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(0, sender.CallCount);
    }

    [Fact]
    public async Task ProcessNextAsync_EmailSent_IssuesFreshSetupTokenAndMarksOutboxSent()
    {
        var outboxId = Guid.NewGuid();
        var inviteId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var repository = new RecordingInviteDeliveryRepository(
            new ClinicAdminInviteDeliveryWorkItem(
                outboxId,
                tenantId,
                inviteId,
                userId,
                "admin@clinic.local",
                "clinic_admin_invite"));
        var sender = new RecordingInviteEmailSender(InviteEmailSendResult.Success());
        var processor = new ClinicAdminInviteDeliveryProcessor(
            repository,
            sender,
            new StaticSetupLinkBuilder());

        var processed = await processor.ProcessNextAsync(
            TimeSpan.FromMinutes(5),
            TimeSpan.FromDays(7),
            CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(tenantId, repository.LastTokenTenantId);
        Assert.Equal(userId, repository.LastTokenUserId);
        Assert.Equal(TimeSpan.FromDays(7), repository.LastTokenTtl);
        Assert.Equal("admin@clinic.local", sender.LastMessage!.RecipientEmail);
        Assert.Equal("https://owner.example.test/setup?tokenId=aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb&token=raw-token-value", sender.LastMessage.SetupUrl);
        Assert.Equal(outboxId, repository.SentOutboxId);
        Assert.Equal(inviteId, repository.SentInviteId);
        Assert.Equal(Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb"), repository.SentTokenId);
        Assert.Null(repository.FailedOutboxId);
    }

    [Fact]
    public async Task ProcessNextAsync_EmailProviderFailed_MarksOutboxFailedWithSafeError()
    {
        var outboxId = Guid.NewGuid();
        var repository = new RecordingInviteDeliveryRepository(
            new ClinicAdminInviteDeliveryWorkItem(
                outboxId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                "admin@clinic.local",
                "clinic_admin_invite"));
        var sender = new RecordingInviteEmailSender(
            InviteEmailSendResult.Failure(
                "invite_email.smtp.failed",
                "Invite email provider failed."));
        var processor = new ClinicAdminInviteDeliveryProcessor(
            repository,
            sender,
            new StaticSetupLinkBuilder());

        var processed = await processor.ProcessNextAsync(
            TimeSpan.FromMinutes(5),
            TimeSpan.FromDays(7),
            CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(outboxId, repository.FailedOutboxId);
        Assert.Equal("invite_email.smtp.failed", repository.FailedErrorCode);
        Assert.Equal("Invite email provider failed.", repository.FailedErrorMessage);
        Assert.Null(repository.SentOutboxId);
    }

    private sealed class RecordingInviteDeliveryRepository : IClinicAdminInviteDeliveryRepository
    {
        private readonly ClinicAdminInviteDeliveryWorkItem? _workItem;

        public RecordingInviteDeliveryRepository(ClinicAdminInviteDeliveryWorkItem? workItem = null)
        {
            _workItem = workItem;
        }

        public Guid? LastTokenTenantId { get; private set; }

        public Guid? LastTokenUserId { get; private set; }

        public TimeSpan? LastTokenTtl { get; private set; }

        public Guid? SentOutboxId { get; private set; }

        public Guid? SentInviteId { get; private set; }

        public Guid? SentTokenId { get; private set; }

        public Guid? FailedOutboxId { get; private set; }

        public string? FailedErrorCode { get; private set; }

        public string? FailedErrorMessage { get; private set; }

        public Task<ClinicAdminInviteDeliveryWorkItem?> ClaimNextEmailAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_workItem);
        }

        public Task<PasswordSetupTokenIssue> CreatePasswordSetupTokenAsync(
            Guid tenantId,
            Guid userId,
            TimeSpan ttl,
            CancellationToken cancellationToken)
        {
            LastTokenTenantId = tenantId;
            LastTokenUserId = userId;
            LastTokenTtl = ttl;
            return Task.FromResult(new PasswordSetupTokenIssue(
                Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb"),
                "raw-token-value",
                new DateTimeOffset(2026, 5, 22, 10, 0, 0, TimeSpan.Zero)));
        }

        public Task MarkEmailSentAsync(
            Guid outboxId,
            Guid inviteId,
            Guid setupTokenId,
            CancellationToken cancellationToken)
        {
            SentOutboxId = outboxId;
            SentInviteId = inviteId;
            SentTokenId = setupTokenId;
            return Task.CompletedTask;
        }

        public Task MarkEmailFailedAsync(
            Guid outboxId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            FailedOutboxId = outboxId;
            FailedErrorCode = errorCode;
            FailedErrorMessage = errorMessage;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingInviteEmailSender : IClinicAdminInviteEmailSender
    {
        private readonly InviteEmailSendResult _result;

        public RecordingInviteEmailSender(InviteEmailSendResult? result = null)
        {
            _result = result ?? InviteEmailSendResult.Success();
        }

        public int CallCount { get; private set; }

        public ClinicAdminInviteEmailMessage? LastMessage { get; private set; }

        public Task<InviteEmailSendResult> SendAsync(
            ClinicAdminInviteEmailMessage message,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastMessage = message;
            return Task.FromResult(_result);
        }
    }

    private sealed class StaticSetupLinkBuilder : IPasswordSetupLinkBuilder
    {
        public string BuildSetupLink(Guid tokenId, string rawToken)
        {
            return $"https://owner.example.test/setup?tokenId={tokenId}&token={rawToken}";
        }
    }
}
