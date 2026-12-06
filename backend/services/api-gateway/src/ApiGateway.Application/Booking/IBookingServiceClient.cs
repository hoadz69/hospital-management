namespace ApiGateway.Application.Booking;

/// <summary>
/// Port HTTP client de API Gateway forward Booking tenant-scoped requests sang BookingService.
/// </summary>
public interface IBookingServiceClient
{
    Task<HttpResponseMessage> ListAppointmentsAsync(
        Guid tenantId,
        string? date,
        string? from,
        string? to,
        string? staffId,
        string? serviceId,
        string? status,
        string? correlationId,
        CancellationToken cancellationToken);
    Task<HttpResponseMessage> GetAppointmentAsync(Guid tenantId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET timeline audit đổi trạng thái của một lịch hẹn Clinic Admin.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc audit.</param>
    /// <param name="limit">Số dòng audit tối đa cần forward trong query string.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> ListAppointmentStatusAuditAsync(Guid tenantId, Guid appointmentId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách lịch hẹn patient portal của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc lịch sử lịch hẹn.</param>
    /// <param name="limit">Số lịch hẹn tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> ListPatientAppointmentsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET chi tiết lịch hẹn patient portal của một bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc chi tiết lịch hẹn.</param>
    /// <param name="appointmentId">ID lịch hẹn cần đọc.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> GetPatientAppointmentAsync(Guid tenantId, Guid patientId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách action rating/rebook intent của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc action.</param>
    /// <param name="limit">Số action tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> ListPatientAppointmentActionsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST action rating/rebook intent của bệnh nhân trên một lịch hẹn.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân phát sinh action.</param>
    /// <param name="appointmentId">ID lịch hẹn mà action gắn vào.</param>
    /// <param name="body">Body JSON gốc từ caller cần relay sang BookingService.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> RegisterPatientAppointmentActionAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward GET danh sách yêu cầu rebook/giữ slot của bệnh nhân.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân cần đọc yêu cầu rebook.</param>
    /// <param name="limit">Số yêu cầu tối đa cần lấy.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> ListPatientAppointmentRebookRequestsAsync(Guid tenantId, Guid patientId, int? limit, string? correlationId, CancellationToken cancellationToken);

    /// <summary>
    /// Forward POST yêu cầu rebook/giữ slot của bệnh nhân trên một lịch hẹn.
    /// </summary>
    /// <param name="tenantId">ID tenant sở hữu bệnh nhân và lịch hẹn.</param>
    /// <param name="patientId">ID bệnh nhân tạo yêu cầu rebook.</param>
    /// <param name="appointmentId">ID lịch hẹn gốc cần đặt lại.</param>
    /// <param name="body">Body JSON gốc từ caller cần relay sang BookingService.</param>
    /// <param name="correlationId">Correlation ID cho tracing.</param>
    /// <param name="cancellationToken">Token hủy request.</param>
    /// <returns>HttpResponseMessage từ BookingService.</returns>
    Task<HttpResponseMessage> RegisterPatientAppointmentRebookRequestAsync(Guid tenantId, Guid patientId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken);

    Task<HttpResponseMessage> CreateAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);
    Task<HttpResponseMessage> CreatePublicAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);
    Task<HttpResponseMessage> UpdateAppointmentStatusAsync(Guid tenantId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken);
}
