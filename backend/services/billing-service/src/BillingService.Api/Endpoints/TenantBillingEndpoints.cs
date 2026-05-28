using BillingService.Application.Billing;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Billing;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace BillingService.Api.Endpoints;

/// <summary>
/// HTTP endpoints read-only cho Owner Admin xem billing cua tenant.
/// </summary>
public static class TenantBillingEndpoints
{
    /// <summary>
    /// Map endpoint billing detail theo tenant cho Owner Super Admin.
    /// </summary>
    /// <param name="endpoints">Endpoint route builder cua Billing Service.</param>
    /// <returns>Endpoint route builder sau khi map Billing routes.</returns>
    public static IEndpointRouteBuilder MapTenantBillingEndpoints(this IEndpointRouteBuilder endpoints)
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
            TenantBillingReadModelHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.GetTenantBillingAsync(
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
                ct);
            if (result.IsFailure)
            {
                var statusCode = string.Equals(result.Error.Code, "billing.not_found", StringComparison.Ordinal)
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status400BadRequest;

                return HttpResults.Problem(
                    detail: result.Error.Message,
                    statusCode: statusCode,
                    title: result.Error.Code);
            }

            return HttpResults.Ok(result.Value);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingDetail");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/invoices/{invoiceId}", async (
            string tenantId,
            string invoiceId,
            TenantBillingReadModelHandler handler,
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

            var result = await handler.GetTenantInvoiceAsync(parsedTenantId, parsedInvoiceId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingInvoice");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/payments/{paymentId}", async (
            string tenantId,
            string paymentId,
            TenantBillingReadModelHandler handler,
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

            var result = await handler.GetTenantPaymentAsync(parsedTenantId, parsedPaymentId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingPayment");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/plan-changes/{planChangeId}", async (
            string tenantId,
            string planChangeId,
            TenantBillingReadModelHandler handler,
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

            var result = await handler.GetTenantPlanChangeAsync(parsedTenantId, parsedPlanChangeId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingPlanChange");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/usage/{usageId}", async (
            string tenantId,
            string usageId,
            TenantBillingReadModelHandler handler,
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

            var result = await handler.GetTenantUsageAsync(parsedTenantId, parsedUsageId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingUsage");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/export-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            TenantBillingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestExportAsync(parsedTenantId, request, ct)))
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantBillingExportRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/reminder-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            TenantBillingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestReminderAsync(parsedTenantId, request, ct)))
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantBillingReminderRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            TenantBillingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestRefundAsync(parsedTenantId, request, ct)))
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantBillingRefundRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/plan-change-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            TenantBillingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestPlanChangeAsync(parsedTenantId, request, ct)))
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantBillingPlanChangeRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/suspension-requests", async (
            string tenantId,
            TenantBillingOperationRequest request,
            TenantBillingOperationHandler handler,
            CancellationToken ct) => await ToOperationResultAsync(
                tenantId,
                parsedTenantId => handler.RequestSuspensionReviewAsync(parsedTenantId, request, ct)))
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CreateTenantBillingSuspensionRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests", async (
            string tenantId,
            int? limit,
            string? status,
            string? operationType,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.ListOperationRequestsAsync(parsedTenantId, limit, status, operationType, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("ListTenantBillingOperationRequests");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/summary", async (
            string tenantId,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.GetOperationSummaryAsync(parsedTenantId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingOperationSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}", async (
            string tenantId,
            string operationId,
            TenantBillingOperationHandler handler,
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

            var result = await handler.GetOperationRequestAsync(parsedTenantId, parsedOperationId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingOperationRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/metadata", async (
            string tenantId,
            string operationId,
            TenantBillingOperationHandler handler,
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

            var result = await handler.GetOperationMetadataAsync(parsedTenantId, parsedOperationId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingOperationMetadata");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/cancel", async (
            string tenantId,
            string operationId,
            TenantBillingOperationCancelRequest request,
            TenantBillingOperationHandler handler,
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

            var result = await handler.CancelOperationRequestAsync(parsedTenantId, parsedOperationId, request, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CancelTenantBillingOperationRequest");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/operation-requests/{operationId}/retry", async (
            string tenantId,
            string operationId,
            TenantBillingOperationRetryRequest request,
            TenantBillingOperationHandler handler,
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

            var result = await handler.RetryOperationRequestAsync(parsedTenantId, parsedOperationId, request, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("RetryTenantBillingOperationRequest");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger", async (
            string tenantId,
            int? limit,
            string? status,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.ListRefundLedgerAsync(parsedTenantId, limit, status, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("ListTenantBillingRefundLedger");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger/summary", async (
            string tenantId,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.GetRefundLedgerSummaryAsync(parsedTenantId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingRefundLedgerSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-ledger/{refundLedgerId}", async (
            string tenantId,
            string refundLedgerId,
            TenantBillingOperationHandler handler,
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

            var result = await handler.GetRefundLedgerAsync(parsedTenantId, parsedRefundLedgerId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingRefundLedger");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox", async (
            string tenantId,
            int? limit,
            string? status,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.ListRefundProviderOutboxAsync(parsedTenantId, limit, status, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("ListTenantBillingRefundProviderOutbox");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/summary", async (
            string tenantId,
            TenantBillingOperationHandler handler,
            CancellationToken ct) =>
        {
            if (!Guid.TryParse(tenantId, out var parsedTenantId))
            {
                return HttpResults.Problem(
                    detail: "Tenant id must be a valid GUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid tenant id");
            }

            var result = await handler.GetRefundProviderOutboxSummaryAsync(parsedTenantId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingRefundProviderOutboxSummary");

        endpoints.MapGet("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}", async (
            string tenantId,
            string outboxId,
            TenantBillingOperationHandler handler,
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

            var result = await handler.GetRefundProviderOutboxAsync(parsedTenantId, parsedOutboxId, ct);
            return result.IsSuccess
                ? HttpResults.Ok(result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("GetTenantBillingRefundProviderOutbox");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/retry", async (
            string tenantId,
            string outboxId,
            TenantBillingRefundProviderOutboxRetryRequest request,
            TenantBillingOperationHandler handler,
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

            var result = await handler.RetryRefundProviderOutboxAsync(parsedTenantId, parsedOutboxId, request, ct);
            return result.IsSuccess
                ? HttpResults.Accepted($"/api/owner/tenants/{parsedTenantId}/billing/refund-provider-outbox/{parsedOutboxId}", result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("RetryTenantBillingRefundProviderOutbox");

        endpoints.MapPost("/api/owner/tenants/{tenantId}/billing/refund-provider-outbox/{outboxId}/cancel", async (
            string tenantId,
            string outboxId,
            TenantBillingRefundProviderOutboxCancelRequest request,
            TenantBillingOperationHandler handler,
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

            var result = await handler.CancelRefundProviderOutboxAsync(parsedTenantId, parsedOutboxId, request, ct);
            return result.IsSuccess
                ? HttpResults.Accepted($"/api/owner/tenants/{parsedTenantId}/billing/refund-provider-outbox/{parsedOutboxId}", result.Value)
                : ToErrorResult(result.Error);
        })
            .WithTags("Billing")
            .RequireRole(RoleNames.OwnerSuperAdmin)
            .AddEndpointFilter(RequireOwnerSuperAdminAsync)
            .WithName("CancelTenantBillingRefundProviderOutbox");

        return endpoints;
    }

    private static async Task<IResult> ToOperationResultAsync(
        string tenantId,
        Func<Guid, Task<ClinicSaaS.BuildingBlocks.Results.Result<TenantBillingOperationResponse>>> operation)
    {
        if (!Guid.TryParse(tenantId, out var parsedTenantId))
        {
            return HttpResults.Problem(
                detail: "Tenant id must be a valid GUID.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid tenant id");
        }

        var result = await operation(parsedTenantId);
        return result.IsSuccess && result.Value is not null
            ? HttpResults.Accepted($"/api/owner/tenants/{parsedTenantId}/billing/operation-requests", result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(ClinicSaaS.BuildingBlocks.Results.Error error)
    {
        return error.Code switch
        {
            "billing.validation" => HttpResults.ValidationProblem(ToValidationDetails(error)),
            "billing.not_found" => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status404NotFound, title: error.Code),
            _ => HttpResults.Problem(error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code)
        };
    }

    private static IDictionary<string, string[]> ToValidationDetails(ClinicSaaS.BuildingBlocks.Results.Error error)
    {
        return error.Details is null
            ? new Dictionary<string, string[]> { ["request"] = [error.Message] }
            : error.Details.ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    private static ValueTask<object?> RequireOwnerSuperAdminAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var ownerRoleHeader = httpContext.Request.Headers["X-Owner-Role"].FirstOrDefault();
        var userContext = httpContext.RequestServices.GetService<IUserContextAccessor>()?.Current;

        if (IsOwnerSuperAdmin(ownerRoleHeader) || userContext?.HasRole(RoleNames.OwnerSuperAdmin) == true)
            return next(context);

        return ValueTask.FromResult<object?>(HttpResults.Problem(
            detail: "Owner Super Admin role is required for tenant billing.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "Owner role required"));
    }

    private static bool IsOwnerSuperAdmin(string? role)
    {
        return string.Equals(role, RoleNames.OwnerSuperAdmin, StringComparison.Ordinal)
            || string.Equals(role, "OwnerSuperAdmin", StringComparison.Ordinal);
    }
}
