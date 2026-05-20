namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Cau hinh retry/backoff/lease cho durable SSL issuance queue.
/// </summary>
public sealed class SslIssuanceQueueOptions
{
    /// <summary>
    /// Ten section cau hinh trong appsettings/env binding cua Tenant Service.
    /// </summary>
    public const string SectionName = "SslIssuanceQueue";

    /// <summary>
    /// So lan toi da worker thu xu ly truoc khi dua job vao dead-letter.
    /// </summary>
    public int MaxAttempts { get; init; } = 3;

    /// <summary>
    /// Khoang cho giua cac lan worker poll queue khi chua co job san sang.
    /// </summary>
    public TimeSpan PollDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Khoang tre truoc khi retry mot job bi loi transient.
    /// </summary>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Thoi gian lease toi da cho job dang processing truoc khi duoc coi la stale.
    /// </summary>
    public TimeSpan ProcessingLease { get; init; } = TimeSpan.FromMinutes(15);
}
