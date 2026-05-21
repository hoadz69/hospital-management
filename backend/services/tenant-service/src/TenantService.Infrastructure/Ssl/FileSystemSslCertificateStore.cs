namespace TenantService.Infrastructure.Ssl;

/// <summary>
/// Certificate store ghi vào mounted filesystem runtime và chỉ trả về opaque reference cho database.
/// </summary>
public sealed class FileSystemSslCertificateStore : ISslCertificateStore
{
    private readonly string _rootPath;
    private readonly string _referencePrefix;

    /// <summary>
    /// Khởi tạo adapter filesystem từ options đã được startup validate.
    /// </summary>
    /// <param name="options">Cấu hình provider/root/reference prefix cho certificate store.</param>
    public FileSystemSslCertificateStore(SslCertificateStoreOptions options)
    {
        if (!options.IsFileSystemProvider)
        {
            throw new InvalidOperationException("SslCertificateStore Provider must be FileSystem for this adapter.");
        }

        if (!options.HasValidFileSystemRoot)
        {
            throw new InvalidOperationException("SslCertificateStore RootPath must be an absolute path for FileSystem provider.");
        }

        _rootPath = Path.GetFullPath(options.RootPath!);
        _referencePrefix = NormalizeReferencePrefix(options.ReferencePrefix);
    }

    /// <inheritdoc />
    public async Task<SslCertificateStoreWriteResult> StoreAsync(
        SslCertificateStoreWriteRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DomainName);
        if (request.CertificateBytes.Length == 0)
        {
            throw new ArgumentException("CertificateBytes must not be empty.", nameof(request));
        }

        if (request.KeyBytes.Length == 0)
        {
            throw new ArgumentException("KeyBytes must not be empty.", nameof(request));
        }

        var tenantSegment = request.TenantId.ToString("N");
        var domainSegment = request.DomainId.ToString("N");
        var directory = Path.Combine(_rootPath, tenantSegment, domainSegment, "current");
        Directory.CreateDirectory(directory);

        await File.WriteAllBytesAsync(Path.Combine(directory, "cert.pem"), request.CertificateBytes, cancellationToken);
        await File.WriteAllBytesAsync(Path.Combine(directory, "key.pem"), request.KeyBytes, cancellationToken);

        if (request.ChainBytes is { Length: > 0 })
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "chain.pem"), request.ChainBytes, cancellationToken);
        }

        return new SslCertificateStoreWriteResult($"{_referencePrefix}/{tenantSegment}/{domainSegment}/current");
    }

    private static string NormalizeReferencePrefix(string referencePrefix)
    {
        return referencePrefix.Trim().Trim('/');
    }
}

