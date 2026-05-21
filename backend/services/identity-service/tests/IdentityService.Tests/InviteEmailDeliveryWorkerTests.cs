using IdentityService.Application.Invites;
using IdentityService.Infrastructure.Invites;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho hosted worker gửi email invite Clinic Admin.
/// </summary>
public sealed class InviteEmailDeliveryWorkerTests
{
    [Fact]
    public async Task ProcessOneAsync_UsesScopedProcessorWithConfiguredLeaseAndTokenTtl()
    {
        var processor = new RecordingProcessor();
        var services = new ServiceCollection();
        services.AddSingleton<ClinicAdminInviteDeliveryProcessor>(processor);
        await using var provider = services.BuildServiceProvider();
        var options = new InviteEmailDeliveryWorkerOptions
        {
            ProcessingLease = TimeSpan.FromMinutes(13),
            PasswordSetupTokenTtl = TimeSpan.FromDays(3)
        };
        var worker = new InviteEmailDeliveryWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            NullLogger<InviteEmailDeliveryWorker>.Instance);

        var processed = await worker.ProcessOneAsync(CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(TimeSpan.FromMinutes(13), processor.LastProcessingLease);
        Assert.Equal(TimeSpan.FromDays(3), processor.LastTokenTtl);
    }

    private sealed class RecordingProcessor : ClinicAdminInviteDeliveryProcessor
    {
        public RecordingProcessor()
            : base(new NoopRepository(), new NoopEmailSender(), new NoopLinkBuilder())
        {
        }

        public TimeSpan? LastProcessingLease { get; private set; }

        public TimeSpan? LastTokenTtl { get; private set; }

        public override Task<bool> ProcessNextAsync(
            TimeSpan processingLease,
            TimeSpan tokenTtl,
            CancellationToken cancellationToken)
        {
            LastProcessingLease = processingLease;
            LastTokenTtl = tokenTtl;
            return Task.FromResult(true);
        }
    }

    private sealed class NoopRepository : IClinicAdminInviteDeliveryRepository
    {
        public Task<ClinicAdminInviteDeliveryWorkItem?> ClaimNextEmailAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<PasswordSetupTokenIssue> CreatePasswordSetupTokenAsync(
            Guid tenantId,
            Guid userId,
            TimeSpan ttl,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task MarkEmailSentAsync(
            Guid outboxId,
            Guid inviteId,
            Guid setupTokenId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task MarkEmailFailedAsync(
            Guid outboxId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class NoopEmailSender : IClinicAdminInviteEmailSender
    {
        public Task<InviteEmailSendResult> SendAsync(
            ClinicAdminInviteEmailMessage message,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class NoopLinkBuilder : IPasswordSetupLinkBuilder
    {
        public string BuildSetupLink(Guid tokenId, string rawToken)
        {
            throw new NotSupportedException();
        }
    }
}
