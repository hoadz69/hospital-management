namespace ApiGateway.Infrastructure.Booking;

/// <summary>
/// Options cau hinh URL cua Booking Service de API Gateway forward request.
/// </summary>
public sealed class BookingServiceClientOptions
{
    public const string SectionName = "Services:BookingService";
    public string? BaseUrl { get; set; }
    public string? BaseUrlEnvironmentVariable { get; set; } = "BOOKING_SERVICE_URL";
}
