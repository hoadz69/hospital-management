import type {
  OwnerTenantBillingDetail,
  OwnerBillingInvoiceStatus,
  TenantDetail,
  TenantPlanCode
} from "@clinic-saas/shared-types";
import { formatModuleCode, formatPlanLabel } from "../services/labels";

export type TenantBillingTab = "Invoices" | "Payment history" | "Plan changes" | "Usage";

export type TenantInvoiceStatus = OwnerBillingInvoiceStatus;

export type TenantBillingInvoice = {
  id: string;
  period: string;
  amount: number;
  dueDate: string;
  status: TenantInvoiceStatus;
};

export type TenantBillingPayment = {
  id: string;
  date: string;
  amount: number;
  method: string;
  status: "Succeeded" | "Pending" | "Failed";
  receipt: string;
};

export type TenantBillingPlanChange = {
  id: string;
  date: string;
  fromPlan: string;
  toPlan: string;
  actor: string;
};

export type TenantBillingUsageMetric = {
  id: string;
  label: string;
  value: string;
  helper: string;
};

export type TenantBillingDetail = {
  tenantId: string;
  tenantName: string;
  planName: string;
  planCode: TenantPlanCode;
  mrr: number;
  outstanding: number;
  nextInvoiceDate: string;
  invoices: TenantBillingInvoice[];
  payments: TenantBillingPayment[];
  planChanges: TenantBillingPlanChange[];
  usage: TenantBillingUsageMetric[];
  source: string;
};

export const tenantBillingTabs = ["Invoices", "Payment history", "Plan changes", "Usage"] as const satisfies readonly TenantBillingTab[];

const planMrr: Record<TenantPlanCode, number> = {
  starter: 199,
  growth: 499,
  premium: 899
};

function addDays(base: Date, days: number) {
  const next = new Date(base);
  next.setDate(next.getDate() + days);
  return next.toISOString();
}

export function buildTenantBillingDetail(tenant: TenantDetail): TenantBillingDetail {
  const baseDate = new Date(tenant.createdAt);
  const currentMrr = planMrr[tenant.planCode];
  const previousPlan = tenant.planCode === "premium" ? formatPlanLabel("growth") : formatPlanLabel("starter");
  const currentPlanLabel = formatPlanLabel(tenant.planCode, tenant.planDisplayName);
  const failedInvoice: TenantBillingInvoice | undefined =
    tenant.status === "Suspended"
      ? {
          id: `${tenant.id}-inv-overdue`,
          period: "Tháng 05/2026",
          amount: currentMrr,
          dueDate: addDays(baseDate, 28),
          status: "Overdue"
        }
      : undefined;

  return {
    tenantId: tenant.id,
    tenantName: tenant.displayName,
    planName: currentPlanLabel,
    planCode: tenant.planCode,
    mrr: currentMrr,
    outstanding: failedInvoice ? failedInvoice.amount : 0,
    nextInvoiceDate: addDays(baseDate, 42),
    invoices: [
      {
        id: `${tenant.id}-inv-current`,
        period: "Tháng 06/2026",
        amount: currentMrr,
        dueDate: addDays(baseDate, 42),
        status: tenant.status === "Draft" ? "Pending" : "Paid"
      },
      failedInvoice,
      {
        id: `${tenant.id}-inv-prev`,
        period: "Tháng 04/2026",
        amount: Math.max(currentMrr - 120, 99),
        dueDate: addDays(baseDate, 14),
        status: "Paid"
      }
    ].filter((invoice): invoice is TenantBillingInvoice => Boolean(invoice)),
    payments: [
      {
        id: `${tenant.id}-pay-card`,
        date: addDays(baseDate, 43),
        amount: currentMrr,
        method: "Thẻ thanh toán (**** 4242)",
        status: tenant.status === "Draft" ? "Pending" : "Succeeded",
        receipt: "Đang chờ xuất biên lai"
      },
      {
        id: `${tenant.id}-pay-bank`,
        date: addDays(baseDate, 15),
        amount: Math.max(currentMrr - 120, 99),
        method: "Chuyển khoản ngân hàng",
        status: "Succeeded",
        receipt: "RCPT-2026-04"
      }
    ],
    planChanges: [
      {
        id: `${tenant.id}-plan-current`,
        date: addDays(baseDate, 7),
        fromPlan: previousPlan,
        toPlan: currentPlanLabel,
        actor: tenant.ownerName ?? tenant.contactEmail
      }
    ],
    usage: [
      {
        id: `${tenant.id}-usage-api-calls`,
        label: "Lượt truy cập hệ thống",
        value: tenant.planCode === "premium" ? "1,2 triệu" : "320 nghìn",
        helper: "Thống kê theo chu kỳ thanh toán hiện tại"
      },
      {
        id: `${tenant.id}-usage-storage`,
        label: "Dung lượng lưu trữ",
        value: tenant.planCode === "starter" ? "18 GB" : "86 GB",
        helper: "Bao gồm hình ảnh website và hồ sơ đính kèm"
      },
      {
        id: `${tenant.id}-usage-bandwidth`,
        label: "Băng thông truy cập",
        value: tenant.planCode === "premium" ? "920 GB" : "210 GB",
        helper: "Lưu lượng truy cập website công khai và hệ thống quản trị"
      },
      {
        id: `${tenant.id}-usage-modules`,
        label: "Tính năng đang bật",
        value: `${tenant.moduleCodes.length}`,
        helper: tenant.moduleCodes.map((code) => formatModuleCode(code)).join(", ")
      }
    ],
    source: "ui-derived"
  };
}

export function buildTenantBillingDetailFromContract(
  tenant: TenantDetail | undefined,
  billing: OwnerTenantBillingDetail
): TenantBillingDetail {
  return {
    tenantId: billing.tenantId,
    tenantName: tenant?.displayName || tenant?.clinicName || billing.tenantId,
    planName: formatPlanLabel(billing.planCode, billing.planName),
    planCode: billing.planCode,
    mrr: billing.mrr,
    outstanding: billing.outstanding,
    nextInvoiceDate: billing.nextInvoiceDate,
    invoices: billing.invoices,
    payments: billing.payments,
    planChanges: billing.planChanges.map((item) => ({
      ...item,
      fromPlan: item.fromPlan ? formatPlanLabel(item.fromPlan, item.fromPlan) : "Khởi tạo ban đầu",
      toPlan: formatPlanLabel(item.toPlan, item.toPlan)
    })),
    usage: billing.usage,
    source: billing.source
  };
}
