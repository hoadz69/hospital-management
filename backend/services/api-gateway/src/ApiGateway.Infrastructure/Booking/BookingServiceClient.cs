using System.Net.Http.Headers;
using ApiGateway.Application.Booking;

namespace ApiGateway.Infrastructure.Booking;

/// <summary>
/// HTTP client forward-only tu API Gateway sang BookingService.
/// </summary>
public sealed class BookingServiceClient : IBookingServiceClient
{
    private readonly HttpClient _httpClient;

    public BookingServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> ListAppointmentsAsync(
        Guid tenantId,
        string? date,
        string? from,
        string? to,
        string? staffId,
        string? serviceId,
        string? status,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var query = BuildListAppointmentsQuery(date, from, to, staffId, serviceId, status);
        var url = $"/api/tenants/{tenantId}/appointments{query}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> GetAppointmentAsync(Guid tenantId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/{appointmentId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Booking Service để đọc audit đổi trạng thái của lịch hẹn.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu lịch hẹn.</param>
    /// <param name="appointmentId">Lịch hẹn cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> ListAppointmentStatusAuditAsync(Guid tenantId, Guid appointmentId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/appointments/{appointmentId}/status-audit{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Booking Service để đọc lịch sử lịch hẹn patient portal của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc lịch sử lịch hẹn.</param>
    /// <param name="limit">Số lịch hẹn tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientAppointmentsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Booking Service để đọc chi tiết lịch hẹn patient portal của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc chi tiết lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> GetPatientAppointmentAsync(Guid tenantId, Guid patientId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Booking Service để đọc action rating/rebook intent của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc action.</param>
    /// <param name="limit">Số action tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientAppointmentActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments/actions{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Booking Service để lưu action rating/rebook intent của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân phát sinh action.</param>
    /// <param name="appointmentId">Lịch hẹn mà action gắn vào.</param>
    /// <param name="body">Body JSON gốc từ caller.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> RegisterPatientAppointmentActionAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}/actions");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi GET sang Booking Service để đọc yêu cầu rebook/giữ slot của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân cần đọc yêu cầu rebook.</param>
    /// <param name="limit">Số yêu cầu tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> ListPatientAppointmentRebookRequestsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken)
    {
        var query = limit.HasValue ? $"?limit={limit.Value}" : string.Empty;
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantId}/patients/{patientId}/appointments/rebook-requests{query}");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    /// <summary>
    /// Gửi POST sang Booking Service để lưu yêu cầu rebook/giữ slot của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">Bệnh nhân tạo yêu cầu rebook.</param>
    /// <param name="appointmentId">Lịch hẹn gốc cần đặt lại.</param>
    /// <param name="body">Body JSON gốc từ caller.</param>
    /// <param name="correlationId">Correlation id cần forward sang downstream.</param>
    /// <param name="cancellationToken">Token hủy request HTTP.</param>
    /// <returns>HttpResponseMessage do Booking Service trả về.</returns>
    public async Task<HttpResponseMessage> RegisterPatientAppointmentRebookRequestAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/patients/{patientId}/appointments/{appointmentId}/rebook-requests");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreateAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tenants/{tenantId}/appointments");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> CreatePublicAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/public/tenants/{tenantId}/appointments");
        request.Content = new StreamContent(body);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        AddHeaders(request, tenantId, correlationId);
        return await _httpClient.SendAsync(request, cancellationToken);
    }

    public async Task<HttpResponseMessage> UpdateAppointmentStatusAsync(Guid tenantId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/tenants/{tenantId}/appointments/{appointmentId}/status");
        request.Content = new StreamContent(body);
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

    private static string BuildListAppointmentsQuery(string? date, string? from, string? to, string? staffId, string? serviceId, string? status)
    {
        var values = new List<string>();
        AddQueryValue(values, "date", date);
        AddQueryValue(values, "from", from);
        AddQueryValue(values, "to", to);
        AddQueryValue(values, "staffId", staffId);
        AddQueryValue(values, "serviceId", serviceId);
        AddQueryValue(values, "status", status);
        return values.Count == 0 ? string.Empty : $"?{string.Join("&", values)}";
    }

    private static void AddQueryValue(ICollection<string> values, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            values.Add($"{name}={Uri.EscapeDataString(value)}");
        }
    }
}
