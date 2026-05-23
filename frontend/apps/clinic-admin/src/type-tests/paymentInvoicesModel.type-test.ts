import {
  createPaymentInvoicePdfDraft,
  buildPaymentReconciliationDraft,
  buildRevenueChartBarsForRange,
  findPaymentInvoiceById,
  recordPaymentRefundRequest,
  revenueChartBars,
  selectPaymentReconciliationRow,
  type PaymentChartRange,
  type PaymentInvoicePdfDraft,
  type PaymentReconciliationRow,
  type RevenueChartBar
} from "../components/paymentInvoicesModel";

const sevenDayBars = buildRevenueChartBarsForRange("7d");
const thirtyDayBars = buildRevenueChartBarsForRange("30d");
const twelveMonthBars = buildRevenueChartBarsForRange("12m");
const selectedInvoice = findPaymentInvoiceById("INV-2026-0583");
const missingInvoice = findPaymentInvoiceById("INV-404");
const invoicePdfDraft = selectedInvoice ? createPaymentInvoicePdfDraft(selectedInvoice) : null;
const paymentDraft = buildPaymentReconciliationDraft();
const secondPaymentDraft = buildPaymentReconciliationDraft();
const selectedPaymentDraft = selectPaymentReconciliationRow(paymentDraft, "PAY-2026-019");
const unknownPaymentDraft = selectPaymentReconciliationRow(paymentDraft, "PAY-404");
const refundRequestedDraft = recordPaymentRefundRequest(paymentDraft, "PAY-2026-018");

sevenDayBars[0].height satisfies number;
sevenDayBars[0].id satisfies string;
paymentDraft.rows[0] satisfies PaymentReconciliationRow;
invoicePdfDraft satisfies PaymentInvoicePdfDraft | null;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

function heights(rows: readonly { height: number }[]) {
  return rows.map((row) => row.height).join(",");
}

const range: PaymentChartRange["value"] = "90d";
buildRevenueChartBarsForRange(range);

assert(sevenDayBars.length === 7, "7d range should render seven local chart bars.");
assert(thirtyDayBars.length === revenueChartBars.length, "30d range should preserve the original Figma bar count.");
assert(twelveMonthBars.length === 12, "12m range should render twelve local chart bars.");
assert(heights(sevenDayBars) !== heights(thirtyDayBars), "Changing revenue range should change local chart data.");
assert(
  sevenDayBars !== revenueChartBars &&
    sevenDayBars.every((bar: RevenueChartBar) => !revenueChartBars.includes(bar)),
  "Range bars should clone data instead of returning shared fixture rows."
);
assert(selectedInvoice?.patient === "Nguyễn Văn C", "Selecting an invoice id should return the matching local invoice.");
assert(missingInvoice === null, "Unknown invoice id should return null for local detail view.");
assert(invoicePdfDraft?.invoiceId === "INV-2026-0583", "PDF draft should preserve the selected invoice id.");
assert(invoicePdfDraft?.fileName === "invoice-INV-2026-0583.pdf", "PDF draft should create a stable invoice file name.");
assert(invoicePdfDraft?.amount === selectedInvoice?.amount, "PDF draft should clone invoice amount from the selected invoice.");
assert(
  (invoicePdfDraft as unknown) !== selectedInvoice,
  "PDF draft should be a separate snapshot from the invoice row."
);
assert(paymentDraft.rows.length >= 3, "Payments tab should render local reconciliation rows.");
assert(
  paymentDraft.rows.every((row, index) => row !== secondPaymentDraft.rows[index]),
  "Payment reconciliation draft should clone fixture rows instead of reusing shared objects."
);
assert(selectedPaymentDraft.selectedPaymentId === "PAY-2026-019", "Selecting a payment row should update selected payment id.");
assert(unknownPaymentDraft.selectedPaymentId === paymentDraft.selectedPaymentId, "Unknown payment id should keep selection unchanged.");
assert(
  refundRequestedDraft.rows.find((row) => row.id === "PAY-2026-018")?.status === "refund_requested",
  "Refund request should update only the selected payment row local status."
);
assert(
  paymentDraft.rows.find((row) => row.id === "PAY-2026-018")?.status !== "refund_requested",
  "Refund request should not mutate the original payment draft."
);
