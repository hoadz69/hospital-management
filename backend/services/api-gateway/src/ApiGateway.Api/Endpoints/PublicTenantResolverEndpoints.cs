using ApiGateway.Application.Domains;
using ApiGateway.Application.Security;
using ApiGateway.Application.Tenants;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Observability.Correlation;
using Microsoft.AspNetCore.Mvc;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// Public resolver routes cho website cong khai tra tenant theo domain/subdomain.
/// </summary>
public static class PublicTenantResolverEndpoints
{
    /// <summary>
    /// Map public resolver endpoint khong yeu cau tenant header.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map resolver public.</returns>
    public static IEndpointRouteBuilder MapPhase5PublicTenantResolverEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/public/tenants/resolve", async (
            string? domain,
            IDomainServiceClient domainServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(domain))
                {
                    return HttpResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["domain"] = ["Domain is required."]
                    });
                }

                using var response = await domainServiceClient.ResolveTenantAsync(
                    domain,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithMetadata(new PublicAnonymousForwardingMetadata())
            .WithTags("Public Tenant Resolver")
            .WithName("ApiGatewayResolvePublicTenant")
            .WithSummary("Forwards public domain/subdomain tenant resolver requests to Domain Service.");

        endpoints.MapGet("/api/public/tenants/{tenantId:guid}/status", async (
            Guid tenantId,
            [FromServices] ITenantServiceClient tenantServiceClient,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
            {
                if (tenantId == Guid.Empty)
                {
                    return HttpResults.BadRequest(new { error = "Tenant id is required." });
                }

                using var response = await tenantServiceClient.GetPublicTenantStatusAsync(
                    tenantId,
                    GetCorrelationId(httpContext),
                    cancellationToken);

                return await ToGatewayResultAsync(response, httpContext, cancellationToken);
            })
            .AllowPlatformScope()
            .AllowAnonymous()
            .WithMetadata(new PublicAnonymousForwardingMetadata())
            .WithTags("Public Tenant Resolver")
            .WithName("ApiGatewayGetPublicTenantStatus")
            .WithSummary("Forwards anonymous public tenant lifecycle status checks to Tenant Service.");

        return endpoints;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (response.Headers.Location is not null)
        {
            httpContext.Response.Headers.Location = response.Headers.Location.ToString();
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return HttpResults.Content(body, contentType, statusCode: (int)response.StatusCode);
    }
}
