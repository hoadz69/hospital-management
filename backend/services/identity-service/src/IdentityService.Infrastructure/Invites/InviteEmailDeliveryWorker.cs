using IdentityService.Application.Invites;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IdentityService.Infrastructure.Invites;

/// <summary>
/// Hosted worker gửi email invite Clinic Admin từ outbox Identity Service.
/// </summary>
public sealed class InviteEmailDeliveryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly InviteEmailDeliveryWorkerOptions _options;
    private readonly ILogger<InviteEmailDeliveryWorker> _logger;

    /// <summary>
    /// Khởi tạo worker với scoped processor và options đã validate.
    /// </summary>
    /// <param name="scopeFactory">Factory tạo scope mới cho mỗi lần claim outbox.</param>
    /// <param name="options">Options polling, lease, token TTL và provider.</param>
    /// <param name="logger">Logger structured, không ghi raw token/password/provider secret.</param>
    public InviteEmailDeliveryWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<InviteEmailDeliveryWorkerOptions> options,
        ILogger<InviteEmailDeliveryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Xử lý tối đa một outbox message để unit test không cần chạy vòng lặp vô hạn.
    /// </summary>
    /// <param name="cancellationToken">Token hủy claim/xử lý.</param>
    /// <returns>True nếu processor đã xử lý một outbox message.</returns>
    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<ClinicAdminInviteDeliveryProcessor>();
        return await processor.ProcessNextAsync(
            _options.ProcessingLease,
            _options.PasswordSetupTokenTtl,
            cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Invite email delivery worker is disabled.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessOneAsync(stoppingToken);
                if (!processed)
                {
                    await Task.Delay(_options.PollDelay, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Invite email delivery worker failed while processing outbox.");
                await Task.Delay(_options.PollDelay, stoppingToken);
            }
        }
    }
}
