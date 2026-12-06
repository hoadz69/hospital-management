namespace ClinicSaaS.BuildingBlocks.Realtime;

/// <summary>
/// Cấu hình client gửi sự kiện realtime nội bộ sang Realtime Gateway.
/// </summary>
public sealed class RealtimeDispatcherOptions
{
    /// <summary>
    /// Tên named HttpClient dùng cho Realtime Gateway internal publish endpoint.
    /// </summary>
    public const string HttpClientName = "ClinicSaaS.RealtimeGateway";

    /// <summary>
    /// Đường dẫn tương đối endpoint publish nội bộ của Realtime Gateway.
    /// </summary>
    public const string InternalPublishPath = "/api/internal/realtime/publish";

    /// <summary>
    /// Header xác thực nội bộ gửi kèm khi publish sự kiện realtime.
    /// </summary>
    public const string InternalApiKeyHeaderName = "X-Internal-Realtime-Key";

    /// <summary>
    /// Header correlation ID chuẩn truyền kèm giữa các service.
    /// </summary>
    public const string CorrelationIdHeaderName = "X-Correlation-Id";

    /// <summary>
    /// Khóa mặc định an toàn chỉ dùng cho môi trường Development/Testing khi chưa cấu hình key riêng.
    /// </summary>
    public const string DevDefaultInternalApiKey = "dev-internal-realtime-key";

    /// <summary>
    /// Base URL của Realtime Gateway (ví dụ <c>http://127.0.0.1:5035</c>).
    /// </summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Khóa xác thực nội bộ dùng cho header <see cref="InternalApiKeyHeaderName"/>.
    /// </summary>
    public string? InternalApiKey { get; set; }

    /// <summary>
    /// Thời gian timeout tối đa cho mỗi lần gọi publish sự kiện realtime (mặc định 2 giây).
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(2);
}
