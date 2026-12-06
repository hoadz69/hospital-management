export type ClinicInvoiceStatus =
  | "pending"
  | "paid"
  | "partially_paid"
  | "overdue"
  | "refunded"
  | "void";

export type ClinicPaymentMethod =
  | "Cash"
  | "VietQR"
  | "VNPay"
  | "MoMo"
  | "Card"
  | "Insurance";

export type ClinicPaymentStatus =
  | "matched"
  | "pending"
  | "refund_requested"
  | "refunded";

export type ClinicRevenueRange = "7d" | "30d" | "90d" | "12m";

export type ClinicInvoiceLineItem = {
  description: string;
  quantity: number;
  unitPriceVnd: number;
  lineTotalVnd: number;
  serviceId?: string | null;
};

export type ClinicInvoice = {
  id: string;
  tenantId: string;
  invoiceNumber: string;
  patientId: string | null;
  patientName: string;
  appointmentId: string | null;
  issuedDate: string;
  dueDate: string | null;
  subtotalVnd: number;
  discountVnd: number;
  totalVnd: number;
  paidVnd: number;
  status: ClinicInvoiceStatus;
  lineItems: ClinicInvoiceLineItem[];
  notes: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  source: string;
};

export type ClinicInvoiceListResponse = {
  items: ClinicInvoice[];
  total: number;
  source: string;
};

export type ClinicInvoiceListQuery = {
  status?: ClinicInvoiceStatus | "all";
  search?: string;
  limit?: number;
};

export type CreateClinicInvoiceRequest = {
  patientId?: string | null;
  patientName: string;
  appointmentId?: string | null;
  issuedDate?: string | null;
  dueDate?: string | null;
  discountVnd: number;
  lineItems: ClinicInvoiceLineItem[];
  notes?: string | null;
  invoiceNumber?: string | null;
};

export type ClinicPayment = {
  id: string;
  tenantId: string;
  paymentNumber: string;
  invoiceId: string;
  invoiceNumber: string | null;
  patientName: string;
  method: ClinicPaymentMethod;
  amountVnd: number;
  status: ClinicPaymentStatus;
  collectedAtUtc: string;
  referenceCode: string | null;
  note: string;
  refundReason: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  source: string;
};

export type ClinicPaymentListResponse = {
  items: ClinicPayment[];
  total: number;
  source: string;
};

export type ClinicPaymentListQuery = {
  status?: ClinicPaymentStatus | "all";
  limit?: number;
};

export type CollectClinicPaymentRequest = {
  method: ClinicPaymentMethod;
  amountVnd: number;
  referenceCode?: string | null;
  note?: string | null;
  paymentNumber?: string | null;
};

export type RequestClinicPaymentRefundRequest = {
  reason: string;
  requestedBy?: string | null;
};

export type CompleteClinicPaymentRefundRequest = {
  note?: string | null;
  completedBy?: string | null;
  auditReason?: string | null;
};

export type ClinicPaymentSettlementResponse = {
  payment: ClinicPayment;
  invoiceId: string;
  paidVnd: number;
  totalVnd: number;
  invoiceStatus: ClinicInvoiceStatus;
  source: string;
};

export type ClinicRevenueBar = {
  bucketKey: string;
  label: string;
  revenueVnd: number;
  invoiceCount: number;
  paymentCount: number;
};

export type ClinicRevenueSummaryResponse = {
  tenantId: string;
  range: ClinicRevenueRange;
  totalRevenueVnd: number;
  collectedVnd: number;
  outstandingVnd: number;
  refundedVnd: number;
  invoiceCount: number;
  paidInvoiceCount: number;
  bars: ClinicRevenueBar[];
  source: string;
};
