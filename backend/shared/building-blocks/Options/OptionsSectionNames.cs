namespace ClinicSaaS.BuildingBlocks.Options;

/// <summary>
/// Tên section cấu hình dùng chung giữa các service.
/// </summary>
public static class OptionsSectionNames
{
    /// <summary>
    /// Section cấu hình PostgreSQL dùng chung.
    /// </summary>
    public const string PostgreSql = "PostgreSql";

    /// <summary>
    /// Section cau hinh MongoDB dung cho cac service so huu du lieu CMS/template JSON.
    /// </summary>
    public const string MongoDb = "MongoDb";

    /// <summary>
    /// Section cấu hình xác thực JWT HMAC-SHA256 và khóa header placeholder dùng chung.
    /// </summary>
    public const string JwtValidation = "JwtValidation";
}
