namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Adapter lưu certificate material trong runtime store bên ngoài PostgreSQL và durable queue.
/// </summary>
public interface ISslCertificateStore
{
    /// <summary>
    /// Lưu certificate material đã được issuer tạo vào store an toàn và trả về opaque reference.
    /// </summary>
    /// <param name="request">Payload certificate cần lưu cho tenant/domain đã được validate.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O khi ghi store.</param>
    /// <returns>Opaque reference dùng để persist metadata, không chứa filesystem root hay material.</returns>
    Task<SslCertificateStoreWriteResult> StoreAsync(
        SslCertificateStoreWriteRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Payload ghi certificate vào store runtime; object này không được persist vào PostgreSQL/log/queue.
/// </summary>
/// <param name="TenantId">Tenant sở hữu domain cần lưu certificate.</param>
/// <param name="DomainId">Domain cần gắn certificate.</param>
/// <param name="DomainName">Tên domain dùng cho audit nội bộ của adapter.</param>
/// <param name="CertificateBytes">Nội dung certificate do issuer trả về.</param>
/// <param name="KeyBytes">Nội dung key do issuer trả về.</param>
/// <param name="ChainBytes">Nội dung chain/intermediate nếu issuer có trả về.</param>
public sealed record SslCertificateStoreWriteRequest(
    Guid TenantId,
    Guid DomainId,
    string DomainName,
    byte[] CertificateBytes,
    byte[] KeyBytes,
    byte[]? ChainBytes);

/// <summary>
/// Kết quả ghi certificate store đã được rút gọn còn reference an toàn.
/// </summary>
/// <param name="CertificateReference">Opaque reference được persist vào tenant domain metadata.</param>
public sealed record SslCertificateStoreWriteResult(string CertificateReference);

