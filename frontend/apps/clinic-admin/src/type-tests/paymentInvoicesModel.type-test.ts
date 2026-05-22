import {
  buildRevenueChartBarsForRange,
  findPaymentInvoiceById,
  revenueChartBars,
  type PaymentChartRange,
  type RevenueChartBar
} from "../components/paymentInvoicesModel";

const sevenDayBars = buildRevenueChartBarsForRange("7d");
const thirtyDayBars = buildRevenueChartBarsForRange("30d");
const twelveMonthBars = buildRevenueChartBarsForRange("12m");
const selectedInvoice = findPaymentInvoiceById("INV-2026-0583");
const missingInvoice = findPaymentInvoiceById("INV-404");

sevenDayBars[0].height satisfies number;
sevenDayBars[0].id satisfies string;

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
