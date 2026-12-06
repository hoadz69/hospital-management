using System.Net.Http.Headers;
using ApiGateway.Application.Customer;

namespace ApiGateway.Infrastructure.Customer;

/// <summary>
/// HTTP client forward-only tu API Gateway sang CustomerService.
/// Gateway khong xu ly business logic, chi relay request/response.
/// </summary>
public sealed class CustomerServiceClient : ICustomerServiceClient
{
    private readonly HttpClient _httpClient;

    public CustomerServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> ListPatientsAsync(
        Guid tenantId,
        string? correlationId,
        CancellationToken cancellationToken,
        string? query = null,
        string? status = null,
        string? lastVisit = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients{BuildListPatientsQuery(query, status, lastVisit)}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetPatientAsync(Guid tenantId, Guid patientId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc audit mở hồ sơ PII của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientProfileAccessesAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/profile-accesses{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để ghi audit đọc hồ sơ PII của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân có hồ sơ được đọc.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> RegisterPatientProfileAccessAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/profile-accesses");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreatePatientAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientInsuranceAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/insurance");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientEmergencyContactAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/emergency-contact");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdatePatientMedicalBackgroundAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/medical-background");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc audit hành động patient portal của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc audit portal.</param>
    /// <param name="limit">Số dòng audit tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientPortalActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/portal-actions{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để ghi audit hành động patient portal.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân phát sinh hành động portal.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> RegisterPatientPortalActionAsync(Guid tenantId, Guid patientId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/portal-actions");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc danh sách kết quả xét nghiệm của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="limit">Số dòng kết quả tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientLabResultsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/lab-results{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc chi tiết một kết quả xét nghiệm của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc kết quả xét nghiệm.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đọc.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> GetPatientLabResultAsync(Guid tenantId, Guid patientId, Guid labResultId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/lab-results/{labResultId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi PUT sang Customer Service để đánh dấu một kết quả xét nghiệm đã đọc.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="labResultId">ID kết quả xét nghiệm cần đánh dấu đã đọc.</param>
    /// <param name="body">Request body JSON chứa audit reason.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> MarkPatientLabResultReadAsync(Guid tenantId, Guid patientId, Guid labResultId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/lab-results/{labResultId}/read");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc danh sách thread tin nhắn của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="limit">Số thread tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientMessageThreadsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/messages{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc chi tiết một thread tin nhắn của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần đọc thread tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn cần đọc.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> GetPatientMessageThreadAsync(Guid tenantId, Guid patientId, Guid threadId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi PUT sang Customer Service để đánh dấu một thread tin nhắn đã đọc.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân cần cập nhật trạng thái đọc.</param>
    /// <param name="threadId">ID thread tin nhắn cần đánh dấu đã đọc.</param>
    /// <param name="body">Request body JSON chứa audit reason.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> MarkPatientMessageThreadReadAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/read");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để append tin nhắn patient vào thread hiện có.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân.</param>
    /// <param name="patientId">Bệnh nhân gửi tin nhắn.</param>
    /// <param name="threadId">ID thread tin nhắn nhận nội dung mới.</param>
    /// <param name="body">Request body JSON chứa nội dung tin nhắn và audit reason.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> SendPatientMessageAsync(Guid tenantId, Guid patientId, Guid threadId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/messages/{threadId}/messages");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc danh sách hồ sơ khám bệnh APSO của tenant.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="patientId">ID bệnh nhân cần lọc nếu có.</param>
    /// <param name="limit">Số hồ sơ tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> ListClinicalRecordsAsync(
        Guid tenantId,
        string? patientId,
        int? limit,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var values = new List<string>();
        AddQueryValue(values, "patientId", patientId);
        if (limit.HasValue)
        {
            values.Add($"limit={limit.Value}");
        }

        var query = values.Count == 0 ? string.Empty : $"?{string.Join("&", values)}";
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Customer Service để đọc chi tiết một hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần đọc.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> GetClinicalRecordAsync(
        Guid tenantId,
        Guid recordId,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/clinical-records/{recordId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để tạo mới hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> CreateClinicalRecordAsync(
        Guid tenantId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi PUT sang Customer Service để cập nhật nội dung APSO của hồ sơ khám bệnh.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần cập nhật.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> UpdateClinicalRecordAsync(
        Guid tenantId,
        Guid recordId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tenants/{tenantId}/clinical-records/{recordId}")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để ký xác nhận hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cần ký.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> SignClinicalRecordAsync(
        Guid tenantId,
        Guid recordId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/sign")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để tạo đơn thuốc điện tử cho hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cha.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> CreateClinicalPrescriptionAsync(
        Guid tenantId,
        Guid recordId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/prescriptions")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Customer Service để lưu metadata tệp đính kèm cho hồ sơ khám bệnh APSO.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu hồ sơ khám bệnh.</param>
    /// <param name="recordId">ID hồ sơ khám bệnh cha.</param>
    /// <param name="body">Request body JSON nhận từ client.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Customer Service trả về.</returns>
    public async Task<HttpResponseMessage> CreateClinicalRecordAttachmentAsync(
        Guid tenantId,
        Guid recordId,
        Stream body,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/clinical-records/{recordId}/attachments")
        {
            Content = new StreamContent(body)
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    private static void AddHeaders(HttpRequestMessage request, Guid tenantId, string? correlationId)
    {
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", tenantId.ToString());
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
    }

    private static string BuildListPatientsQuery(string? query, string? status, string? lastVisit)
    {
        var values = new List<string>();
        AddQueryValue(values, "query", query);
        AddQueryValue(values, "status", status);
        AddQueryValue(values, "lastVisit", lastVisit);
        return values.Count == 0 ? string.Empty : $"?{string.Join("&", values)}";
    }

    private static void AddQueryValue(ICollection<string> values, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
        }
    }
}
