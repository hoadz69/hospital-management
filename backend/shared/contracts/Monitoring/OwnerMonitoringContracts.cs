namespace ClinicSaaS.Contracts.Monitoring;

/// <summary>
/// Trạng thái sức khỏe và chỉ số vận hành của một microservice trong hệ sinh thái Clinic SaaS.
/// </summary>
/// <param name="Id">Mã định danh service chuẩn hóa (ví dụ `api-gateway`, `tenant-service`).</param>
/// <param name="Name">Tên kỹ thuật của service tương ứng với thư mục dịch vụ.</param>
/// <param name="DisplayName">Tên hiển thị thân thiện trên bảng giám sát Owner Admin.</param>
/// <param name="Group">Nhóm service: `gateway`, `core`, `clinical` hoặc `commerce`.</param>
/// <param name="GroupLabel">Nhãn tiếng Việt của nhóm service.</param>
/// <param name="Runtime">Nền tảng runtime vận hành service (ví dụ `.NET 9`).</param>
/// <param name="Port">Cổng mạng đang lắng nghe hoặc cổng mặc định của service.</param>
/// <param name="Status">Trạng thái sức khỏe hiện tại: `healthy`, `degraded` hoặc `offline`.</param>
/// <param name="LatencyMs">Độ trễ phản hồi endpoint `/health` tính bằng mili-giây.</param>
/// <param name="ErrorRatePercent">Tỷ lệ lỗi ước tính hoặc đo được theo phần trăm.</param>
/// <param name="UptimePercent">Tỷ lệ sẵn sàng theo phần trăm trong phiên kiểm tra.</param>
/// <param name="Note">Ghi chú chẩn đoán hoặc thông báo tình trạng kết nối gần nhất.</param>
/// <param name="CheckedAtUtc">Thời điểm kiểm tra trạng thái service gần nhất theo UTC.</param>
public sealed record OwnerMicroserviceHealthItemResponse(
    string Id,
    string Name,
    string DisplayName,
    string Group,
    string GroupLabel,
    string Runtime,
    int Port,
    string Status,
    int LatencyMs,
    double ErrorRatePercent,
    double UptimePercent,
    string Note,
    DateTimeOffset CheckedAtUtc);

/// <summary>
/// Trạng thái giám sát của một thành phần hạ tầng nền tảng (PostgreSQL, MongoDB, Redis, Kafka).
/// </summary>
/// <param name="Name">Tên node hạ tầng hiển thị trên giao diện.</param>
/// <param name="Engine">Công nghệ/engine tương ứng của thành phần hạ tầng.</param>
/// <param name="Status">Trạng thái node hạ tầng: `healthy`, `degraded`, `offline` hoặc `unprobed`.</param>
/// <param name="MetricLabel">Nhãn chỉ số đại diện hiển thị trên thẻ hạ tầng.</param>
/// <param name="MetricValue">Giá trị chỉ số đại diện hoặc trạng thái chưa gắn probe.</param>
/// <param name="Detail">Thông tin mô tả chi tiết về khả năng probe tại API Gateway.</param>
public sealed record OwnerInfrastructureHealthItemResponse(
    string Name,
    string Engine,
    string Status,
    string MetricLabel,
    string MetricValue,
    string Detail);

/// <summary>
/// Response tổng hợp trạng thái sức khỏe toàn bộ 13 microservices và các node hạ tầng cho Owner Admin.
/// </summary>
/// <param name="OverallStatus">Trạng thái tổng thể toàn hệ thống: `healthy`, `degraded` hoặc `offline`.</param>
/// <param name="HealthyCount">Số lượng microservice đang ở trạng thái `healthy`.</param>
/// <param name="DegradedCount">Số lượng microservice đang ở trạng thái `degraded`.</param>
/// <param name="OfflineCount">Số lượng microservice đang ở trạng thái `offline`.</param>
/// <param name="TotalCount">Tổng số microservice khớp bộ lọc hoặc trong registry.</param>
/// <param name="GatewayLatencyMs">Độ trễ xử lý tổng hợp tại API Gateway tính bằng mili-giây.</param>
/// <param name="AverageErrorRatePercent">Tỷ lệ lỗi trung bình trên các microservice được kiểm tra.</param>
/// <param name="CheckedAtUtc">Thời điểm tổng hợp kết quả kiểm tra sức khỏe theo UTC.</param>
/// <param name="Services">Danh sách chi tiết trạng thái từng microservice.</param>
/// <param name="Infrastructure">Danh sách trạng thái các thành phần hạ tầng.</param>
/// <param name="Source">Nguồn dữ liệu trả về để FE hiển thị trạng thái kết nối API.</param>
public sealed record OwnerMonitoringHealthResponse(
    string OverallStatus,
    int HealthyCount,
    int DegradedCount,
    int OfflineCount,
    int TotalCount,
    int GatewayLatencyMs,
    double AverageErrorRatePercent,
    DateTimeOffset CheckedAtUtc,
    IReadOnlyList<OwnerMicroserviceHealthItemResponse> Services,
    IReadOnlyList<OwnerInfrastructureHealthItemResponse> Infrastructure,
    string Source);
