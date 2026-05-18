namespace ClinicSaaS.BuildingBlocks.Options;

/// <summary>
/// Cau hinh MongoDB dung chung, chi chua placeholder/env binding chu khong chua secret that.
/// </summary>
public sealed class MongoDbOptions
{
    /// <summary>
    /// Ten section cau hinh MongoDB trong appsettings.
    /// </summary>
    public const string SectionName = OptionsSectionNames.MongoDb;

    /// <summary>
    /// Cho biet service co bat cau hinh MongoDB hay chi giu placeholder.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Ten provider database de system endpoint hoac log noi bo hien thi.
    /// </summary>
    public string Provider { get; init; } = "MongoDB";

    /// <summary>
    /// Connection string fallback tu appsettings, khong dung cho secret production that.
    /// </summary>
    public string? ConnectionString { get; init; }

    /// <summary>
    /// Ten bien moi truong uu tien de lay connection string that trong runtime local/staging.
    /// </summary>
    public string? ConnectionStringEnvironmentVariable { get; init; }

    /// <summary>
    /// Ten database MongoDB cua bounded context.
    /// </summary>
    public string? DatabaseName { get; init; }

    /// <summary>
    /// Ten bien moi truong uu tien de override ten database MongoDB.
    /// </summary>
    public string? DatabaseNameEnvironmentVariable { get; init; }
}
