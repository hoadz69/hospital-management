namespace TenantService.Application.Domains;

/// <summary>
/// Queue application boundary cho viec dua domain SSL pending sang worker xu ly nen.
/// </summary>
public interface ISslIssuanceQueue
{
    /// <summary>
    /// Dua mot domain da duoc mark SSL pending vao hang doi xu ly nen.
    /// </summary>
    /// <param name="item">Tenant/domain id can worker xu ly.</param>
    /// <param name="cancellationToken">Token huy thao tac enqueue.</param>
    /// <returns>Task hoan tat khi item da duoc ghi vao queue.</returns>
    ValueTask EnqueueAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken);

    /// <summary>
    /// Lay item tiep theo de worker xu ly; thao tac co the cho den khi co item moi.
    /// </summary>
    /// <param name="cancellationToken">Token huy thao tac dequeue.</param>
    /// <returns>Tenant/domain id can worker xu ly.</returns>
    ValueTask<SslIssuanceWorkItem> DequeueAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Ghi nhan item da xu ly thanh cong de durable queue co the ket thuc job an toan.
    /// </summary>
    /// <param name="item">Tenant/domain id va attempt vua xu ly thanh cong.</param>
    /// <param name="cancellationToken">Token huy thao tac complete.</param>
    /// <returns>Task hoan tat khi job da duoc complete.</returns>
    ValueTask CompleteAsync(SslIssuanceWorkItem item, CancellationToken cancellationToken);

    /// <summary>
    /// Dua item khong the xu ly tiep vao dead-letter noi bo de operator co the audit an toan.
    /// </summary>
    /// <param name="item">Thong tin tenant/domain va ly do fail, khong chua certificate/private key.</param>
    /// <param name="cancellationToken">Token huy thao tac ghi dead-letter.</param>
    /// <returns>Task hoan tat khi dead-letter da duoc ghi nhan.</returns>
    ValueTask DeadLetterAsync(SslIssuanceDeadLetterItem item, CancellationToken cancellationToken);
}

/// <summary>
/// Payload queue toi thieu cho SSL issuance, khong chua secret/certificate/private key.
/// </summary>
/// <param name="TenantId">Tenant so huu domain dang cho cap SSL.</param>
/// <param name="DomainId">Domain dang o trang thai SSL pending.</param>
/// <param name="Attempt">So lan worker da thu xu ly item nay trong queue noi bo.</param>
public sealed record SslIssuanceWorkItem(Guid TenantId, Guid DomainId, int Attempt = 1);

/// <summary>
/// Metadata dead-letter an toan cho SSL issuance item da vuot gioi han retry.
/// </summary>
/// <param name="TenantId">Tenant so huu domain fail.</param>
/// <param name="DomainId">Domain fail khi xu ly SSL issuance.</param>
/// <param name="Attempt">So lan da thu xu ly truoc khi dua vao dead-letter.</param>
/// <param name="Reason">Ma loi an toan de audit, khong chua secret/provider payload.</param>
public sealed record SslIssuanceDeadLetterItem(
    Guid TenantId,
    Guid DomainId,
    int Attempt,
    string Reason);
