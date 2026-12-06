using ApiGateway.Application.Security;
using ClinicSaaS.BuildingBlocks.Authorization;
using Microsoft.AspNetCore.Http;

namespace ApiGateway.Infrastructure.Http;

/// <summary>
/// DelegatingHandler chuyển tiếp các header ngữ cảnh (`Authorization`, `X-Tenant-Id`, `X-Clinic-Role`, `X-Owner-Role`, `X-Correlation-Id`)
/// từ request gốc vào mọi HTTP request gửi tới downstream service mà không ghi đè header đã được client set tường minh.
/// </summary>
/// <param name="httpContextAccessor">Accessor cung cấp HttpContext của request hiện tại tại API Gateway.</param>
public sealed class GatewayForwardingHeadersHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    private const string AuthorizationHeaderName = "Authorization";
    private const string TenantIdHeaderName = "X-Tenant-Id";
    private const string ClinicRoleHeaderName = "X-Clinic-Role";
    private const string OwnerRoleHeaderName = "X-Owner-Role";
    private const string CorrelationIdHeaderName = "X-Correlation-Id";

    /// <summary>
    /// Bổ sung các header bảo mật, tenant và correlation từ HttpContext vào outgoing request trước khi gửi xuống downstream.
    /// </summary>
    /// <param name="request">Outgoing HTTP request gửi sang service đích.</param>
    /// <param name="cancellationToken">Token hủy thao tác HTTP.</param>
    /// <returns>HTTP response từ downstream handler.</returns>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is not null)
        {
            var isPublicAnonymousRoute = httpContext.GetEndpoint()?.Metadata.GetMetadata<PublicAnonymousForwardingMetadata>() is not null;
            var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);
            if (!isPublicAnonymousRoute)
            {
                CopyHeaderIfMissing(httpContext, request, AuthorizationHeaderName);
                if (allowPlaceholderHeaders)
                {
                    CopyHeaderIfMissing(httpContext, request, ClinicRoleHeaderName);
                    CopyHeaderIfMissing(httpContext, request, OwnerRoleHeaderName);
                }
                else
                {
                    request.Headers.Remove(ClinicRoleHeaderName);
                    request.Headers.Remove(OwnerRoleHeaderName);
                }
            }
            else if (!allowPlaceholderHeaders)
            {
                request.Headers.Remove(ClinicRoleHeaderName);
                request.Headers.Remove(OwnerRoleHeaderName);
            }

            CopyHeaderIfMissing(httpContext, request, TenantIdHeaderName);

            if (!request.Headers.Contains(CorrelationIdHeaderName))
            {
                var correlationId = ResolveCorrelationId(httpContext);
                if (!string.IsNullOrWhiteSpace(correlationId))
                {
                    request.Headers.TryAddWithoutValidation(CorrelationIdHeaderName, correlationId);
                }
            }
        }

        return base.SendAsync(request, cancellationToken);
    }

    private static void CopyHeaderIfMissing(
        HttpContext httpContext,
        HttpRequestMessage request,
        string headerName)
    {
        if (request.Headers.Contains(headerName))
        {
            return;
        }

        if (!httpContext.Request.Headers.TryGetValue(headerName, out var values))
        {
            return;
        }

        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                request.Headers.TryAddWithoutValidation(headerName, value);
            }
        }
    }

    private static string? ResolveCorrelationId(HttpContext httpContext)
    {
        if (httpContext.Items.TryGetValue(CorrelationIdHeaderName, out var itemValue)
            && itemValue is string correlationFromItems
            && !string.IsNullOrWhiteSpace(correlationFromItems))
        {
            return correlationFromItems;
        }

        return httpContext.Request.Headers[CorrelationIdHeaderName].FirstOrDefault();
    }
}
