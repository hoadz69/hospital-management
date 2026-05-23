export type PaymentInvoiceStatus = "paid" | "pending" | "refunded" | "overdue";
export type PaymentReconciliationStatus = "matched" | "pending" | "refund_requested";

export type PaymentInvoiceRow = {
  id: string;
  patient: string;
  date: string;
  amount: string;
  status: PaymentInvoiceStatus;
  statusLabel: string;
};

export type PaymentInvoicePdfDraft = {
  invoiceId: string;
  patient: string;
  amount: string;
  statusLabel: string;
  fileName: string;
  exportedAtLabel: string;
};

export type PaymentReconciliationRow = {
  id: string;
  invoiceId: string;
  patient: string;
  method: string;
  collectedAt: string;
  amount: string;
  status: PaymentReconciliationStatus;
  statusLabel: string;
  note: string;
};

export type PaymentReconciliationDraft = {
  rows: PaymentReconciliationRow[];
  selectedPaymentId: string;
};

export type PaymentChartRange = {
  value: "7d" | "30d" | "90d" | "12m";
  label: string;
};

export type RevenueChartBar = {
  id: string;
  height: number;
};

export const paymentChartRanges: PaymentChartRange[] = [
  { value: "7d", label: "7d" },
  { value: "30d", label: "30d" },
  { value: "90d", label: "90d" },
  { value: "12m", label: "12m" }
];

export const revenueChartBars: RevenueChartBar[] = [
  { id: "bar-00", height: 48 },
  { id: "bar-01", height: 78 },
  { id: "bar-02", height: 60 },
  { id: "bar-03", height: 96 },
  { id: "bar-04", height: 84 },
  { id: "bar-05", height: 108 },
  { id: "bar-06", height: 120 },
  { id: "bar-07", height: 90 },
  { id: "bar-08", height: 102 },
  { id: "bar-09", height: 114 },
  { id: "bar-10", height: 132 },
  { id: "bar-11", height: 126 },
  { id: "bar-12", height: 108 },
  { id: "bar-13", height: 106 }
];

const revenueChartBarsByRange: Record<PaymentChartRange["value"], readonly number[]> = {
  "7d": [54, 72, 64, 98, 86, 118, 132],
  "30d": revenueChartBars.map((bar) => bar.height),
  "90d": [48, 64, 70, 88, 76, 96, 108, 102, 124, 116, 136, 128],
  "12m": [58, 66, 72, 84, 92, 104, 126, 118, 110, 132, 142, 150]
};

const paymentReconciliationRows: PaymentReconciliationRow[] = [
  {
    id: "PAY-2026-019",
    invoiceId: "INV-2026-0584",
    patient: "Trần Thị B",
    method: "VNPay",
    collectedAt: "10/05 09:12",
    amount: "150.000đ",
    status: "matched",
    statusLabel: "Matched",
    note: "Khớp invoice và đã đối soát trong snapshot local."
  },
  {
    id: "PAY-2026-018",
    invoiceId: "INV-2026-0581",
    patient: "Phạm Thị E",
    method: "Cash",
    collectedAt: "09/05 16:35",
    amount: "1.200.000đ",
    status: "pending",
    statusLabel: "Needs review",
    note: "Cần xác nhận hoàn tiền khi billing refund API sẵn sàng."
  },
  {
    id: "PAY-2026-017",
    invoiceId: "INV-2026-0582",
    patient: "Lê Hoàng D",
    method: "Insurance",
    collectedAt: "09/05 11:20",
    amount: "450.000đ",
    status: "matched",
    statusLabel: "Matched",
    note: "Đối soát bảo hiểm đã được ghi nhận trong local ledger."
  }
];

export function buildRevenueChartBarsForRange(range: PaymentChartRange["value"]): RevenueChartBar[] {
  return revenueChartBarsByRange[range].map((height, index) => ({
    id: `${range}-bar-${index.toString().padStart(2, "0")}`,
    height
  }));
}

export function buildPaymentInvoiceRows(): PaymentInvoiceRow[] {
  return [
    {
      id: "INV-2026-0584",
      patient: "Trần Thị B",
      date: "10/05",
      amount: "150.000đ",
      status: "paid",
      statusLabel: "Paid"
    },
    {
      id: "INV-2026-0583",
      patient: "Nguyễn Văn C",
      date: "10/05",
      amount: "750.000đ",
      status: "pending",
      statusLabel: "Pending"
    },
    {
      id: "INV-2026-0582",
      patient: "Lê Hoàng D",
      date: "09/05",
      amount: "450.000đ",
      status: "paid",
      statusLabel: "Paid"
    },
    {
      id: "INV-2026-0581",
      patient: "Phạm Thị E",
      date: "09/05",
      amount: "1.200.000đ",
      status: "refunded",
      statusLabel: "Refunded"
    },
    {
      id: "INV-2026-0580",
      patient: "Hoàng Văn F",
      date: "08/05",
      amount: "350.000đ",
      status: "overdue",
      statusLabel: "Overdue"
    }
  ];
}

export function findPaymentInvoiceById(invoiceId: string): PaymentInvoiceRow | null {
  const invoice = buildPaymentInvoiceRows().find((row) => row.id === invoiceId);
  return invoice ? { ...invoice } : null;
}

export function createPaymentInvoicePdfDraft(invoice: PaymentInvoiceRow): PaymentInvoicePdfDraft {
  return {
    invoiceId: invoice.id,
    patient: invoice.patient,
    amount: invoice.amount,
    statusLabel: invoice.statusLabel,
    fileName: `invoice-${invoice.id}.pdf`,
    exportedAtLabel: "Local PDF draft"
  };
}

export function buildPaymentReconciliationDraft(): PaymentReconciliationDraft {
  const rows = paymentReconciliationRows.map((row) => ({ ...row }));

  return {
    rows,
    selectedPaymentId: rows[0]?.id ?? ""
  };
}

export function selectPaymentReconciliationRow(
  draft: PaymentReconciliationDraft,
  paymentId: string
): PaymentReconciliationDraft {
  if (!draft.rows.some((row) => row.id === paymentId)) {
    return {
      rows: draft.rows.map((row) => ({ ...row })),
      selectedPaymentId: draft.selectedPaymentId
    };
  }

  return {
    rows: draft.rows.map((row) => ({ ...row })),
    selectedPaymentId: paymentId
  };
}

export function recordPaymentRefundRequest(
  draft: PaymentReconciliationDraft,
  paymentId: string
): PaymentReconciliationDraft {
  if (!draft.rows.some((row) => row.id === paymentId)) {
    return {
      rows: draft.rows.map((row) => ({ ...row })),
      selectedPaymentId: draft.selectedPaymentId
    };
  }

  return {
    rows: draft.rows.map((row) =>
      row.id === paymentId
        ? {
            ...row,
            status: "refund_requested",
            statusLabel: "Refund requested",
            note: "Đã ghi nhận refund request trong local draft; billing refund API vẫn là backend slice sau."
          }
        : { ...row }
    ),
    selectedPaymentId: paymentId
  };
}
