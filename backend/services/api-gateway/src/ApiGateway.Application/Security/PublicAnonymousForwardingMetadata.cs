namespace ApiGateway.Application.Security;

/// <summary>
/// Marker metadata gắn lên các public anonymous route để GatewayForwardingHeadersHandler không chuyển tiếp
/// header xác thực/vai trò (`Authorization`, `X-Clinic-Role`, `X-Owner-Role`) sang dịch vụ phía sau.
/// </summary>
public sealed class PublicAnonymousForwardingMetadata
{
}
