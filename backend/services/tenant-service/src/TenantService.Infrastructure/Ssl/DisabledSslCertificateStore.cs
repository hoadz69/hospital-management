namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Store mặc định khi chưa bật provider lưu certificate material thật.
/// </summary>
public sealed class DisabledSslCertificateStore : ISslCertificateStore
{
    /// <summary>
    /// Instance stateless dùng trong DI khi `SslCertificateStore.Provider=Disabled`.
    /// </summary>
    public static readonly DisabledSslCertificateStore Instance = new();

    private DisabledSslCertificateStore()
    {
    }

    /// <inheritdoc />
    public Task<SslCertificateStoreWriteResult> StoreAsync(
        SslCertificateStoreWriteRequest request,
        CancellationToken cancellationToken)
    {
        throw new InvalidOperationException("SSL certificate store is disabled.");
    }
}
