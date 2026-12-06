using ApiGateway.Application.Billing;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using ClinicSaaS.Observability.Correlation;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace ApiGateway.Api.Endpoints;

/// <summary>
/// API Gateway forward-only routes cho Owner Admin billing tenant detail.
/// </summary>
public static class OwnerBillingGatewayEndpoints
{
    /// <summary>
    /// Map route Owner billing tai gateway.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua API Gateway.</param>
    /// <returns>Endpoint route builder sau khi map Owner billing route.</returns>
    public static IEndpointRouteBuilder MapOwnerBillingGatewayEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing", async (
            string tenantId,
            string? paymentStatus,
            string? paymentMethod,
            string? paymentWindow,
            string? paymentAmountBand,
            string? invoiceStatus,
            string? invoiceDueState,
            string? invoiceIssuedWindow,
            string? invoiceAmountBand,
            string? planChangeToPlan,
            string? planChangeFromPlan,
            string? planChangeReason,
            string? planChangeDirection,
            string? planChangeWindow,
            string? usageMetric,
            string? usageLimitState,
            string? usageUnit,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.GetTenantBillingAsync(
                parsedTenantId,
                paymentStatus,
                paymentMethod,
                paymentWindow,
                paymentAmountBand,
                invoiceStatus,
                invoiceDueState,
                invoiceIssuedWindow,
                invoiceAmountBand,
                planChangeToPlan,
                planChangeFromPlan,
                planChangeReason,
                planChangeDirection,
                planChangeWindow,
                usageMetric,
                usageLimitState,
                usageUnit,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingDetail");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}", async (
            string tenantId,
            string invoiceId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(invoiceId, out var parsedInvoiceId))
            {
                return HttpResults.Problem(
                    detail: "Invoice id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid invoice id");
            }

            using var response = await client.GetTenantBillingInvoiceAsync(
                parsedTenantId,
                parsedInvoiceId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingInvoice");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/payments/{paymentId}", async (
            string tenantId,
            string paymentId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(paymentId, out var parsedPaymentId))
            {
                return HttpResults.Problem(
                    detail: "Payment id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid payment id");
            }

            using var response = await client.GetTenantBillingPaymentAsync(
                parsedTenantId,
                parsedPaymentId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingPayment");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}", async (
            string tenantId,
            string planChangeId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(planChangeId, out var parsedPlanChangeId))
            {
                return HttpResults.Problem(
                    detail: "Plan change id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid plan change id");
            }

            using var response = await client.GetTenantBillingPlanChangeAsync(
                parsedTenantId,
                parsedPlanChangeId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingPlanChange");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/usage/{usageId}", async (
            string tenantId,
            string usageId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(usageId, out var parsedUsageId))
            {
                return HttpResults.Problem(
                    detail: "Usage id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid usage id");
            }

            using var response = await client.GetTenantBillingUsageAsync(
                parsedTenantId,
                parsedUsageId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingUsage");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/export-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "export", request, client, httpContext, ct))
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantBillingExportRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/reminder-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "reminder", request, client, httpContext, ct))
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantBillingReminderRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "refund", request, client, httpContext, ct))
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantBillingRefundRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/plan-change-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "plan-change", request, client, httpContext, ct))
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantBillingPlanChangeRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/suspension-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) => await ForwardOperationAsync(tenantId, "suspension-review", request, client, httpContext, ct))
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCreateTenantBillingSuspensionRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests", async (
            string tenantId,
            int? limit,
            string? status,
            string? operationType,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.ListBillingOperationsAsync(
                parsedTenantId,
                limit,
                status,
                operationType,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayListTenantBillingOperationRequests");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/summary", async (
            string tenantId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.GetBillingOperationSummaryAsync(
                parsedTenantId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingOperationSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}", async (
            string tenantId,
            string operationId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(operationId, out var parsedOperationId))
            {
                return HttpResults.Problem(
                    detail: "Operation id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid operation id");
            }

            using var response = await client.GetBillingOperationAsync(
                parsedTenantId,
                parsedOperationId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingOperationRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/metadata", async (
            string tenantId,
            string operationId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(operationId, out var parsedOperationId))
            {
                return HttpResults.Problem(
                    detail: "Operation id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid operation id");
            }

            using var response = await client.GetBillingOperationMetadataAsync(
                parsedTenantId,
                parsedOperationId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingOperationMetadata");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/cancel", async (
            string tenantId,
            string operationId,
            TenantBillingOperationCancelRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(operationId, out var parsedOperationId))
            {
                return HttpResults.Problem(
                    detail: "Operation id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid operation id");
            }

            using var response = await client.CancelBillingOperationAsync(
                parsedTenantId,
                parsedOperationId,
                request,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCancelTenantBillingOperationRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/retry", async (
            string tenantId,
            string operationId,
            TenantBillingOperationRetryRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(operationId, out var parsedOperationId))
            {
                return HttpResults.Problem(
                    detail: "Operation id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid operation id");
            }

            using var response = await client.RetryBillingOperationAsync(
                parsedTenantId,
                parsedOperationId,
                request,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayRetryTenantBillingOperationRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger", async (
            string tenantId,
            int? limit,
            string? status,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.ListBillingRefundLedgerAsync(
                parsedTenantId,
                limit,
                status,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayListTenantBillingRefundLedger");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger/summary", async (
            string tenantId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.GetBillingRefundLedgerSummaryAsync(
                parsedTenantId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingRefundLedgerSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger/{refundLedgerId}", async (
            string tenantId,
            string refundLedgerId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(refundLedgerId, out var parsedRefundLedgerId))
            {
                return HttpResults.Problem(
                    detail: "Refund ledger id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid refund ledger id");
            }

            using var response = await client.GetBillingRefundLedgerAsync(
                parsedTenantId,
                parsedRefundLedgerId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingRefundLedger");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox", async (
            string tenantId,
            int? limit,
            string? status,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.ListBillingRefundProviderOutboxAsync(
                parsedTenantId,
                limit,
                status,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayListTenantBillingRefundProviderOutbox");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/summary", async (
            string tenantId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            using var response = await client.GetBillingRefundProviderOutboxSummaryAsync(
                parsedTenantId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingRefundProviderOutboxSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}", async (
            string tenantId,
            string outboxId,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(outboxId, out var parsedOutboxId))
            {
                return HttpResults.Problem(
                    detail: "Refund provider outbox id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid outbox id");
            }

            using var response = await client.GetBillingRefundProviderOutboxAsync(
                parsedTenantId,
                parsedOutboxId,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayGetTenantBillingRefundProviderOutbox");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/retry", async (
            string tenantId,
            string outboxId,
            TenantBillingRefundProviderOutboxRetryRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(outboxId, out var parsedOutboxId))
            {
                return HttpResults.Problem(
                    detail: "Refund provider outbox id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid outbox id");
            }

            using var response = await client.RetryBillingRefundProviderOutboxAsync(
                parsedTenantId,
                parsedOutboxId,
                request,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayRetryTenantBillingRefundProviderOutbox");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/cancel", async (
            string tenantId,
            string outboxId,
            TenantBillingRefundProviderOutboxCancelRequest request,
            IBillingServiceClient client,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            if (!Guid.TryParse(outboxId, out var parsedOutboxId))
            {
                return HttpResults.Problem(
                    detail: "Refund provider outbox id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid outbox id");
            }

            using var response = await client.CancelBillingRefundProviderOutboxAsync(
                parsedTenantId,
                parsedOutboxId,
                request,
                GetOwnerRole(httpContext),
                GetCorrelationId(httpContext),
                ct);
            return await ToGatewayResultAsync(response, ct);
        })
            .WithTags("OwnerBilling")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GatewayCancelTenantBillingRefundProviderOutbox");

        return endpoints;
    }

    private static async Task<IResult> ForwardOperationAsync(
        string tenantId,
        string operationType,
        TenantBillingOperationRequest request,
        IBillingServiceClient client,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return HttpResults.Problem(
                detail: "Tenant id must be a valid GUID.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid tenant id");
        }

        using var response = await client.CreateBillingOperationAsync(
            parsedTenantId,
            operationType,
            request,
            GetOwnerRole(httpContext),
            GetCorrelationId(httpContext),
            ct);
        return await ToGatewayResultAsync(response, ct);
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        var allowPlaceholderHeaders = ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext);

        if (!allowPlaceholderHeaders)
        {
            if (userContext is { IsAuthenticated: true }
                && !userContext.HasRole(RoleNames.Patient)
                && userContext.HasRole(RoleNames.OwnerSuperAdmin))
            {
                return next(context);
            }

            return ForbiddenOwnerResult();
        }

        var ownerRoleHeader = GetOwnerRole(httpContext);
        var clinicRoleHeader = httpContext.Request.Headers["X-Clinic-Role"].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(clinicRoleHeader) && !IsOwnerSuperAdmin(clinicRoleHeader))
        {
            return ForbiddenOwnerResult();
        }

        if (userContext is not null && userContext.Roles.Count > 0)
        {
            if (!userContext.HasRole(RoleNames.OwnerSuperAdmin)
                || userContext.HasRole(RoleNames.Patient)
                || (!string.IsNullOrWhiteSpace(ownerRoleHeader) && !IsOwnerSuperAdmin(ownerRoleHeader)))
            {
                return ForbiddenOwnerResult();
            }

            return next(context);
        }

        if (IsOwnerSuperAdmin(ownerRoleHeader))
            return next(context);

        return ForbiddenOwnerResult();
    }

    private static ValueTask<object?> ForbiddenOwnerResult()
    {
        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant billing.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static string? GetOwnerRole(HttpContext httpContext)
    {
        if (ClinicJwtValidationPolicy.IsPlaceholderHeaderFallbackAllowed(httpContext))
        {
            var header = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(header))
            {
                return header;
            }
        }

        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;
        return userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true
            ? RoleNames.OwnerSuperAdmin
            : null;
    }

    private static string? GetCorrelationId(HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var value)
            ? value as string
            : httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault();
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }

    private static async Task<IResult> ToGatewayResultAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrEmpty(body))
        {
            return HttpResults.StatusCode((int)response.StatusCode);
        }

        return HttpResults.Text(body, "application/json", statusCode: (int)response.StatusCode);
    }
}
