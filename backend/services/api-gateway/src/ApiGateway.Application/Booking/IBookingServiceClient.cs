namespace ApiGateway.Application.Booking;

/// <summary>
/// Port HTTP client de API Gateway forward Booking tenant-scoped requests sang BookingService.
/// </summary>
public interface IBookingServiceClient
{
    Task<HttpResponseMessage> ListAppointmentsAsync(Guid tenantId, string? date, string? from, string? to, string? correlationId, CancellationToken cancellationToken);
    Task<HttpResponseMessage> GetAppointmentAsync(Guid tenantId, Guid appointmentId, string? correlationId, CancellationToken cancellationToken);
    Task<HttpResponseMessage> CreateAppointmentAsync(Guid tenantId, Stream body, string? correlationId, CancellationToken cancellationToken);
    Task<HttpResponseMessage> UpdateAppointmentStatusAsync(Guid tenantId, Guid appointmentId, Stream body, string? correlationId, CancellationToken cancellationToken);
}
