import type {
  Appointment,
  AppointmentListQuery,
  AppointmentListResponse,
  AppointmentStatus,
  AppointmentStatusAuditEntry,
  AppointmentStatusAuditListResponse,
  BookingSource,
  CancelTenantNotificationDeliveryOutboxRequest,
  ClinicInvoice,
  ClinicInvoiceLineItem,
  ClinicInvoiceListQuery,
  ClinicInvoiceListResponse,
  ClinicInvoiceStatus,
  ClinicPayment,
  ClinicPaymentListQuery,
  ClinicPaymentListResponse,
  ClinicPaymentMethod,
  ClinicPaymentSettlementResponse,
  ClinicPaymentStatus,
  ClinicRevenueBar,
  ClinicRevenueRange,
  ClinicRevenueSummaryResponse,
  ClinicService,
  ClinicalPrescription,
  ClinicalPrescriptionItem,
  ClinicalPrescriptionStatus,
  ClinicalRecordAttachment,
  ClinicalRecordDetail,
  ClinicalRecordListQuery,
  ClinicalRecordListResponse,
  ClinicalRecordStatus,
  ClinicalRecordSummary,
  CollectClinicPaymentRequest,
  CompleteClinicPaymentRefundRequest,
  CreateAppointmentRequest,
  CreateClinicInvoiceRequest,
  CreateClinicalPrescriptionRequest,
  CreateClinicalRecordAttachmentRequest,
  CreateClinicalRecordRequest,
  CreatePatientRequest,
  CreateStaffRequest,
  DashboardKpiSummary,
  DashboardOverviewResponse,
  DashboardRecentPatient,
  DashboardTimelineSlot,
  DashboardTimelineTone,
  Patient,
  MarkTenantNotificationsReadRequest,
  MarkTenantNotificationsReadResponse,
  PatientAppointmentActionAudit,
  PatientAppointmentActionListResponse,
  PatientAppointmentHistory,
  PatientAppointmentHistoryListResponse,
  PatientAppointmentRebookRequest,
  PatientAppointmentRebookRequestListResponse,
  PatientLabResult,
  PatientLabResultListResponse,
  PatientLabResultStatus,
  MarkPatientMessageThreadReadRequest,
  PatientMessageItem,
  PatientMessageSender,
  PatientMessageThread,
  PatientMessageThreadListResponse,
  SendPatientMessageRequest,
  PatientPortalActionAudit,
  PatientPortalActionListResponse,
  PatientGender,
  PatientAppointmentAction,
  PatientAppointmentStatusGroup,
  RequestClinicPaymentRefundRequest,
  RetryTenantNotificationDeliveryOutboxRequest,
  RegisterTenantNotificationTestProbeRequest,
  ReportExportListResponse,
  ReportExportRequest,
  ReportExportResponse,
  RegisterPatientAppointmentActionRequest,
  RegisterPatientAppointmentRebookRequest,
  RegisterPatientProfileAccessRequest,
  RegisterPatientPortalActionRequest,
  PatientProfileAccessAudit,
  PatientProfileAccessAuditListResponse,
  ServiceCategory,
  ServiceListResponse,
  ServiceStatus,
  SignClinicalRecordRequest,
  StaffListResponse,
  StaffMember,
  StaffRole,
  StaffStatus,
  TenantNotificationDeliveryOutboxDetailResponse,
  TenantNotificationDeliveryOutboxItem,
  TenantNotificationDeliveryOutboxListResponse,
  TenantNotificationDeliveryOutboxListQuery,
  TenantNotificationDeliveryOutboxSummaryResponse,
  TenantNotificationInboxItem,
  TenantNotificationInboxResponse,
  TenantNotificationListQuery,
  TenantNotificationPreferenceItem,
  TenantNotificationPreferencesResponse,
  TenantNotificationQuietHoursPreference,
  TenantNotificationTestProbeListResponse,
  TenantNotificationTestProbeResponse,
  TenantNotificationTone,
  TenantNotificationType,
  TenantSystemSettings,
  UpdateClinicalRecordRequest,
  UpdatePatientEmergencyContactRequest,
  UpdatePatientInsuranceRequest,
  UpdatePatientMedicalBackgroundRequest,
  PatientListResponse,
  PatientListQuery,
  PatientStatus,
  UpdateTenantNotificationPreferencesRequest,
  UpdateTenantNotificationPreferencesResponse,
  UpdatePatientRequest,
  UpdateStaffScheduleRequest,
  UpdateStaffRequest,
  UpsertServiceRequest,
  UpsertTenantSystemSettingsRequest
} from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";

type ClinicOperationsClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

type ItemsEnvelope<T> = {
  items?: T[];
  total?: unknown;
};

type BackendClinicService = Partial<Record<keyof ClinicService, unknown>> & {
  durationMinutes?: unknown;
};

type BackendStaffMember = Partial<Record<keyof StaffMember, unknown>>;

type BackendAppointment = Partial<Record<keyof Appointment, unknown>>;

type BackendAppointmentStatusAuditEntry = Partial<Record<keyof AppointmentStatusAuditEntry, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendPatientAppointmentHistory = Partial<Record<keyof PatientAppointmentHistory, unknown>> & {
  appointmentDate?: unknown;
  startTime?: unknown;
  endTime?: unknown;
  serviceName?: unknown;
};

type BackendPatientAppointmentActionAudit = Partial<Record<keyof PatientAppointmentActionAudit, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendPatientAppointmentRebookRequest = Partial<Record<keyof PatientAppointmentRebookRequest, unknown>> & {
  requestedDate?: unknown;
  preferredStartTime?: unknown;
  preferredEndTime?: unknown;
  slotHoldExpiresAtUtc?: unknown;
  createdAtUtc?: unknown;
  updatedAtUtc?: unknown;
};

type BackendPatientLabResult = Partial<Record<keyof PatientLabResult, unknown>> & {
  resultDate?: unknown;
  releasedAtUtc?: unknown;
};

type BackendPatientMessageItem = Partial<Record<keyof PatientMessageItem, unknown>> & {
  sentAtUtc?: unknown;
  attachmentName?: unknown;
};

type BackendPatientMessageThread = Partial<Record<keyof PatientMessageThread, unknown>> & {
  lastMessageAtUtc?: unknown;
  messages?: unknown;
};

type BackendPatientPortalActionAudit = Partial<Record<keyof PatientPortalActionAudit, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendPatientProfileAccessAudit = Partial<Record<keyof PatientProfileAccessAudit, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendTenantNotificationInboxItem = Partial<Record<keyof TenantNotificationInboxItem, unknown>> & {
  createdAtUtc?: unknown;
  readAtUtc?: unknown;
};

type BackendTenantNotificationPreferenceItem = Partial<Record<keyof TenantNotificationPreferenceItem, unknown>> & {
  eventId?: unknown;
  eventLabel?: unknown;
  eventDescription?: unknown;
  enabledChannels?: unknown;
};

type BackendTenantNotificationPreferencesResponse = Partial<Record<keyof TenantNotificationPreferencesResponse, unknown>> & {
  items?: unknown;
  quietHours?: unknown;
  digestMode?: unknown;
};

type BackendTenantNotificationTestProbeResponse = Partial<Record<keyof TenantNotificationTestProbeResponse, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendTenantNotificationTestProbeListResponse = ItemsEnvelope<BackendTenantNotificationTestProbeResponse>;

type BackendTenantNotificationDeliveryOutboxItem = Partial<Record<keyof TenantNotificationDeliveryOutboxItem, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendTenantNotificationDeliveryOutboxDetailResponse =
  Partial<Record<keyof TenantNotificationDeliveryOutboxDetailResponse, unknown>> & {
    createdAtUtc?: unknown;
    providerPayloadJson?: unknown;
  };

type BackendTenantNotificationDeliveryOutboxListResponse = ItemsEnvelope<BackendTenantNotificationDeliveryOutboxItem>;

type BackendTenantNotificationDeliveryOutboxSummaryResponse =
  Partial<Record<keyof TenantNotificationDeliveryOutboxSummaryResponse, unknown>> & {
    oldestQueuedAtUtc?: unknown;
    lastFailedAtUtc?: unknown;
  };

type BackendReportExportResponse = Partial<Record<keyof ReportExportResponse, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendReportExportListResponse = ItemsEnvelope<BackendReportExportResponse>;

type BackendPatient = Partial<Record<keyof Patient, unknown>> & {
  insuranceProvider?: unknown;
  insurancePolicyCode?: unknown;
  insuranceExpiresAt?: unknown;
  insurancePlan?: unknown;
  insuranceVerifyStatus?: unknown;
  emergencyContactName?: unknown;
  emergencyContactRelationship?: unknown;
  emergencyContactPhone?: unknown;
  medicalHistoryChronic?: unknown;
  medicalHistorySurgeries?: unknown;
  medicalHistoryFamily?: unknown;
  allergyDrug?: unknown;
  allergyFood?: unknown;
  allergyEnvironmental?: unknown;
};

export type ClinicOperationsClient = {
  listServices(): Promise<ServiceListResponse>;
  createService(request: UpsertServiceRequest): Promise<ClinicService>;
  updateService(serviceId: string, request: UpsertServiceRequest): Promise<ClinicService>;
  listStaff(): Promise<StaffListResponse>;
  createStaff(request: CreateStaffRequest): Promise<StaffMember>;
  updateStaff(staffId: string, request: UpdateStaffRequest): Promise<StaffMember>;
  updateStaffSchedule(staffId: string, request: UpdateStaffScheduleRequest): Promise<StaffMember>;
  listAppointments(query: AppointmentListQuery): Promise<AppointmentListResponse>;
  listAppointmentStatusAudit(appointmentId: string, limit?: number): Promise<AppointmentStatusAuditListResponse>;
  listPatientAppointments(patientId: string, limit?: number): Promise<PatientAppointmentHistoryListResponse>;
  getPatientAppointment(patientId: string, appointmentId: string): Promise<PatientAppointmentHistory>;
  listPatientAppointmentActions(patientId: string, limit?: number): Promise<PatientAppointmentActionListResponse>;
  registerPatientAppointmentAction(
    patientId: string,
    appointmentId: string,
    request: RegisterPatientAppointmentActionRequest
  ): Promise<PatientAppointmentActionAudit>;
  listPatientAppointmentRebookRequests(patientId: string, limit?: number): Promise<PatientAppointmentRebookRequestListResponse>;
  registerPatientAppointmentRebookRequest(
    patientId: string,
    appointmentId: string,
    request: RegisterPatientAppointmentRebookRequest
  ): Promise<PatientAppointmentRebookRequest>;
  listPatientLabResults(patientId: string, limit?: number): Promise<PatientLabResultListResponse>;
  getPatientLabResult(patientId: string, labResultId: string): Promise<PatientLabResult>;
  markPatientLabResultRead(patientId: string, labResultId: string, auditReason: string): Promise<PatientLabResult>;
  listPatientMessageThreads(patientId: string, limit?: number): Promise<PatientMessageThreadListResponse>;
  getPatientMessageThread(patientId: string, threadId: string): Promise<PatientMessageThread>;
  markPatientMessageThreadRead(
    patientId: string,
    threadId: string,
    request: MarkPatientMessageThreadReadRequest
  ): Promise<PatientMessageThread>;
  sendPatientMessage(
    patientId: string,
    threadId: string,
    request: SendPatientMessageRequest
  ): Promise<PatientMessageThread>;
  listPatientPortalActions(patientId: string, limit?: number): Promise<PatientPortalActionListResponse>;
  registerPatientPortalAction(
    patientId: string,
    request: RegisterPatientPortalActionRequest
  ): Promise<PatientPortalActionAudit>;
  listTenantNotifications(query?: TenantNotificationListQuery): Promise<TenantNotificationInboxResponse>;
  markTenantNotificationsRead(request: MarkTenantNotificationsReadRequest): Promise<MarkTenantNotificationsReadResponse>;
  listTenantNotificationPreferences(limit?: number): Promise<TenantNotificationPreferencesResponse>;
  updateTenantNotificationPreferences(
    request: UpdateTenantNotificationPreferencesRequest
  ): Promise<UpdateTenantNotificationPreferencesResponse>;
  listTenantNotificationTestProbes(limit?: number): Promise<TenantNotificationTestProbeListResponse>;
  listTenantNotificationDeliveryOutbox(
    query?: TenantNotificationDeliveryOutboxListQuery
  ): Promise<TenantNotificationDeliveryOutboxListResponse>;
  getTenantNotificationDeliveryOutboxSummary(): Promise<TenantNotificationDeliveryOutboxSummaryResponse>;
  getTenantNotificationDeliveryOutbox(outboxId: string): Promise<TenantNotificationDeliveryOutboxDetailResponse>;
  retryTenantNotificationDeliveryOutbox(
    outboxId: string,
    request: RetryTenantNotificationDeliveryOutboxRequest
  ): Promise<TenantNotificationDeliveryOutboxItem>;
  cancelTenantNotificationDeliveryOutbox(
    outboxId: string,
    request: CancelTenantNotificationDeliveryOutboxRequest
  ): Promise<TenantNotificationDeliveryOutboxItem>;
  registerTenantNotificationTestProbe(
    request: RegisterTenantNotificationTestProbeRequest
  ): Promise<TenantNotificationTestProbeResponse>;
  listReportExportRequests(limit?: number): Promise<ReportExportListResponse>;
  getReportExportRequest(exportRequestId: string): Promise<ReportExportResponse>;
  registerReportExportRequest(request: ReportExportRequest): Promise<ReportExportResponse>;
  createAppointment(request: CreateAppointmentRequest): Promise<Appointment>;
  getAppointment(appointmentId: string): Promise<Appointment>;
  createPatient(request: CreatePatientRequest): Promise<Patient>;
  updateAppointmentStatus(appointmentId: string, status: AppointmentStatus, auditReason?: string): Promise<Appointment>;
  listPatients(query?: PatientListQuery): Promise<PatientListResponse>;
  getPatient(patientId: string): Promise<Patient>;
  listPatientProfileAccesses(patientId: string, limit?: number): Promise<PatientProfileAccessAuditListResponse>;
  registerPatientProfileAccess(patientId: string, request: RegisterPatientProfileAccessRequest): Promise<PatientProfileAccessAudit>;
  updatePatient(patientId: string, request: UpdatePatientRequest): Promise<Patient>;
  updatePatientInsurance(patientId: string, request: UpdatePatientInsuranceRequest): Promise<Patient>;
  updatePatientEmergencyContact(patientId: string, request: UpdatePatientEmergencyContactRequest): Promise<Patient>;
  updatePatientMedicalBackground(patientId: string, request: UpdatePatientMedicalBackgroundRequest): Promise<Patient>;
  listClinicalRecords(query?: ClinicalRecordListQuery): Promise<ClinicalRecordListResponse>;
  getClinicalRecord(recordId: string): Promise<ClinicalRecordDetail>;
  createClinicalRecord(request: CreateClinicalRecordRequest): Promise<ClinicalRecordDetail>;
  updateClinicalRecord(recordId: string, request: UpdateClinicalRecordRequest): Promise<ClinicalRecordDetail>;
  signClinicalRecord(recordId: string, request: SignClinicalRecordRequest): Promise<ClinicalRecordDetail>;
  createClinicalPrescription(
    recordId: string,
    request: CreateClinicalPrescriptionRequest
  ): Promise<ClinicalPrescription>;
  createClinicalRecordAttachment(
    recordId: string,
    request: CreateClinicalRecordAttachmentRequest
  ): Promise<ClinicalRecordAttachment>;
  listClinicInvoices(query?: ClinicInvoiceListQuery): Promise<ClinicInvoiceListResponse>;
  getClinicInvoice(invoiceId: string): Promise<ClinicInvoice>;
  createClinicInvoice(request: CreateClinicInvoiceRequest): Promise<ClinicInvoice>;
  listClinicPayments(query?: ClinicPaymentListQuery): Promise<ClinicPaymentListResponse>;
  collectClinicPayment(
    invoiceId: string,
    request: CollectClinicPaymentRequest
  ): Promise<ClinicPaymentSettlementResponse>;
  requestClinicPaymentRefund(
    paymentId: string,
    request: RequestClinicPaymentRefundRequest
  ): Promise<ClinicPayment>;
  completeClinicPaymentRefund(
    paymentId: string,
    request?: CompleteClinicPaymentRefundRequest
  ): Promise<ClinicPaymentSettlementResponse>;
  getClinicBillingRevenue(range?: ClinicRevenueRange): Promise<ClinicRevenueSummaryResponse>;
  getDashboardOverview(): Promise<DashboardOverviewResponse>;
  getSystemSettings(): Promise<TenantSystemSettings>;
  updateSystemSettings(request: UpsertTenantSystemSettingsRequest): Promise<TenantSystemSettings>;
};

function resolveTenantId(source: ClinicTenantContext): string {
  const tenantId = typeof source === "function" ? source() : source;
  if (!tenantId || tenantId.trim() === "") {
    throw new Error("Clinic operations client requires tenant context.");
  }

  return tenantId.trim();
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function toString(value: unknown, fallback: string) {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toNumber(value: unknown, fallback = 0) {
  if (typeof value === "number" && Number.isFinite(value)) {
    return value;
  }

  if (typeof value === "string") {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }

  return fallback;
}

function toNullableString(value: unknown) {
  return typeof value === "string" && value.trim() !== "" ? value : null;
}

function toServiceCategory(value: unknown): ServiceCategory {
  const category = toString(value, "other");
  const allowed: ServiceCategory[] = [
    "general",
    "specialist",
    "dental",
    "dermatology",
    "nutrition",
    "rehabilitation",
    "laboratory",
    "imaging",
    "other"
  ];
  return allowed.includes(category as ServiceCategory) ? category as ServiceCategory : "other";
}

function toServiceStatus(value: unknown): ServiceStatus {
  const status = toString(value, "draft").toLowerCase();
  return status === "active" || status === "inactive" || status === "draft" ? status : "draft";
}

function toStaffRole(value: unknown): StaffRole {
  const role = toString(value, "other");
  const allowed: StaffRole[] = ["doctor", "nurse", "technician", "receptionist", "pharmacist", "therapist", "other"];
  return allowed.includes(role as StaffRole) ? role as StaffRole : "other";
}

function toStaffStatus(value: unknown): StaffStatus {
  const status = toString(value, "active").toLowerCase();
  return status === "active" || status === "on_leave" || status === "inactive" ? status : "active";
}

function toAppointmentStatus(value: unknown): AppointmentStatus {
  const status = toString(value, "confirmed");
  const allowed: AppointmentStatus[] = ["confirmed", "waiting", "in_progress", "completed", "cancelled", "no_show"];
  return allowed.includes(status as AppointmentStatus) ? status as AppointmentStatus : "confirmed";
}

function toBookingSource(value: unknown): BookingSource {
  const source = toString(value, "online");
  return source === "online" || source === "phone" || source === "walk_in" || source === "referral"
    ? source
    : "online";
}

function toPatientAppointmentStatusGroup(value: unknown): PatientAppointmentStatusGroup {
  const statusGroup = toString(value, "upcoming");
  return statusGroup === "upcoming" || statusGroup === "done" || statusGroup === "cancelled"
    ? statusGroup
    : "upcoming";
}

function toPatientAppointmentAction(value: unknown): PatientAppointmentAction | null {
  return value === "detail" || value === "rebook" || value === "rate" ? value : null;
}

function toPatientAppointmentActionAuditType(value: unknown): PatientAppointmentActionAudit["actionType"] {
  return value === "rating" || value === "rebook" ? value : "rebook";
}

function toPatientAppointmentRebookStatus(value: unknown): PatientAppointmentRebookRequest["status"] {
  return value === "hold_requested" || value === "confirmed" || value === "cancelled" || value === "expired"
    ? value
    : "requested";
}

function toPatientLabResultStatus(value: unknown): PatientLabResultStatus {
  const status = toString(value, "pending");
  return status === "normal" || status === "abnormal" || status === "pending" ? status : "pending";
}

function toPatientMessageSender(value: unknown): PatientMessageSender {
  return value === "patient" || value === "doctor" ? value : "doctor";
}

function toPatientGender(value: unknown): PatientGender {
  const gender = toString(value, "other");
  return gender === "male" || gender === "female" || gender === "other" ? gender : "other";
}

function toPatientStatus(value: unknown): PatientStatus {
  const status = toString(value, "active");
  return status === "active" || status === "inactive" ? status : "active";
}

function toTenantNotificationType(value: unknown): TenantNotificationType {
  const type = toString(value, "alert");
  return type === "booking" || type === "payment" || type === "alert" ? type : "alert";
}

function toTenantNotificationTone(value: unknown): TenantNotificationTone {
  const tone = toString(value, "info");
  return tone === "success" || tone === "payment" || tone === "danger" || tone === "warning" || tone === "info"
    ? tone
    : "info";
}

function toNotificationPreferenceChannel(value: unknown): TenantNotificationPreferenceItem["enabledChannels"][number] | null {
  return value === "in-app" || value === "email" || value === "sms" || value === "zalo-oa" ? value : null;
}

function toNotificationDigestMode(value: unknown): TenantNotificationPreferencesResponse["digestMode"] {
  return value === "hourly" || value === "daily-summary" ? value : "realtime";
}

function unwrapItems<T>(payload: ItemsEnvelope<T> | T[]): T[] {
  if (Array.isArray(payload)) {
    return payload;
  }

  return Array.isArray(payload.items) ? payload.items : [];
}

function unwrapTotal<T>(payload: ItemsEnvelope<T> | T[], fallback: number): number {
  if (Array.isArray(payload)) {
    return fallback;
  }

  return toNumber(payload.total, fallback);
}

function buildAppointmentQuery(query: AppointmentListQuery): string {
  const params = new URLSearchParams();
  if (typeof query === "string") {
    params.set("date", query);
  } else {
    if (query.date) {
      params.set("date", query.date);
    }

    if (query.from) {
      params.set("from", query.from);
    }

    if (query.to) {
      params.set("to", query.to);
    }

    if (query.staffId && query.staffId !== "all") {
      params.set("staffId", query.staffId);
    }

    if (query.serviceId && query.serviceId !== "all") {
      params.set("serviceId", query.serviceId);
    }

    if (query.status && query.status !== "all") {
      params.set("status", query.status);
    }
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildTenantNotificationQuery(query?: TenantNotificationListQuery): string {
  const params = new URLSearchParams();
  if (query?.type) {
    params.set("type", query.type);
  }

  if (typeof query?.unreadOnly === "boolean") {
    params.set("unreadOnly", String(query.unreadOnly));
  }

  if (typeof query?.limit === "number" && Number.isFinite(query.limit)) {
    params.set("limit", String(Math.trunc(query.limit)));
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildLimitQuery(limit?: number): string {
  const params = new URLSearchParams();
  if (typeof limit === "number" && Number.isFinite(limit)) {
    params.set("limit", String(Math.trunc(limit)));
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildNotificationDeliveryOutboxQuery(query?: TenantNotificationDeliveryOutboxListQuery): string {
  const params = new URLSearchParams();
  if (typeof query?.limit === "number" && Number.isFinite(query.limit)) {
    params.set("limit", String(Math.trunc(query.limit)));
  }

  if (query?.status) {
    params.set("status", query.status);
  }

  if (query?.channel) {
    params.set("channel", query.channel);
  }

  if (query?.digestMode) {
    params.set("digestMode", query.digestMode);
  }

  if (query?.createdWindow) {
    params.set("createdWindow", query.createdWindow);
  }

  if (query?.eventId) {
    params.set("eventId", query.eventId);
  }

  if (query?.quietHoursState) {
    params.set("quietHoursState", query.quietHoursState);
  }

  if (query?.sourceType) {
    params.set("sourceType", query.sourceType);
  }

  if (query?.sourceId) {
    params.set("sourceId", query.sourceId);
  }

  if (query?.deliveryCorrelationId) {
    params.set("deliveryCorrelationId", query.deliveryCorrelationId);
  }

  if (query?.deliveryActorId) {
    params.set("deliveryActorId", query.deliveryActorId);
  }

  if (query?.lastErrorState) {
    params.set("lastErrorState", query.lastErrorState);
  }

  if (query?.claimState) {
    params.set("claimState", query.claimState);
  }

  if (query?.completionState) {
    params.set("completionState", query.completionState);
  }

  if (query?.providerReferenceState) {
    params.set("providerReferenceState", query.providerReferenceState);
  }

  if (query?.retryState) {
    params.set("retryState", query.retryState);
  }

  if (query?.cancelState) {
    params.set("cancelState", query.cancelState);
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildPatientListQuery(query?: PatientListQuery): string {
  const params = new URLSearchParams();
  const search = query?.query?.trim();
  if (search) {
    params.set("query", search);
  }

  if (query?.status && query.status !== "all") {
    params.set("status", query.status);
  }

  if (query?.lastVisit && query.lastVisit !== "all") {
    params.set("lastVisit", query.lastVisit);
  }

  const serialized = params.toString();
  return serialized ? `?${serialized}` : "";
}

function adaptService(raw: BackendClinicService): ClinicService {
  return {
    id: toString(raw.id, "unknown-service"),
    tenantId: toString(raw.tenantId, ""),
    name: toString(raw.name, "Dich vu"),
    category: toServiceCategory(raw.category),
    description: toString(raw.description, ""),
    duration: toNumber(raw.duration, toNumber(raw.durationMinutes)),
    price: toNumber(raw.price),
    currency: toString(raw.currency, "VND"),
    status: toServiceStatus(raw.status),
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function adaptStaff(raw: BackendStaffMember): StaffMember {
  return {
    id: toString(raw.id, "unknown-staff"),
    tenantId: toString(raw.tenantId, ""),
    fullName: toString(raw.fullName, "Nhan su"),
    role: toStaffRole(raw.role),
    specialization: toString(raw.specialization, ""),
    phone: toString(raw.phone, ""),
    email: toString(raw.email, ""),
    avatarUrl: toNullableString(raw.avatarUrl),
    status: toStaffStatus(raw.status),
    schedule: Array.isArray(raw.schedule) ? raw.schedule as StaffMember["schedule"] : [],
    assignedServices: Array.isArray(raw.assignedServices) ? raw.assignedServices.filter((item): item is string => typeof item === "string") : [],
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function adaptAppointment(raw: BackendAppointment): Appointment {
  return {
    id: toString(raw.id, "unknown-appointment"),
    tenantId: toString(raw.tenantId, ""),
    patientName: toString(raw.patientName, "Benh nhan"),
    patientPhone: toString(raw.patientPhone, ""),
    serviceId: toString(raw.serviceId, ""),
    serviceName: toString(raw.serviceName, ""),
    staffId: toString(raw.staffId, ""),
    staffName: toString(raw.staffName, ""),
    date: toString(raw.date, ""),
    startTime: toString(raw.startTime, ""),
    endTime: toString(raw.endTime, ""),
    status: toAppointmentStatus(raw.status),
    source: toBookingSource(raw.source),
    notes: toString(raw.notes, ""),
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function adaptAppointmentStatusAuditEntry(raw: BackendAppointmentStatusAuditEntry): AppointmentStatusAuditEntry {
  return {
    id: toString(raw.id, "unknown-appointment-status-audit"),
    tenantId: toString(raw.tenantId, ""),
    appointmentId: toString(raw.appointmentId, ""),
    previousStatus: toAppointmentStatus(raw.previousStatus),
    newStatus: toAppointmentStatus(raw.newStatus),
    requestedBy: toString(raw.requestedBy, "clinic-admin"),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptPatientAppointmentHistory(raw: BackendPatientAppointmentHistory): PatientAppointmentHistory {
  const fallbackActions: PatientAppointmentAction[] = ["detail"];
  const actions = Array.isArray(raw.actions)
    ? raw.actions.map(toPatientAppointmentAction).filter((item): item is PatientAppointmentAction => item !== null)
    : fallbackActions;

  return {
    id: toString(raw.id, "unknown-patient-appointment"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    appointmentDate: toString(raw.appointmentDate, ""),
    startTime: toString(raw.startTime, ""),
    endTime: toString(raw.endTime, ""),
    doctorName: toString(raw.doctorName, "Bac si phu trach"),
    doctorInitials: toString(raw.doctorInitials, ""),
    serviceName: toString(raw.serviceName, "Lich hen"),
    status: toString(raw.status, "Sap toi"),
    statusGroup: toPatientAppointmentStatusGroup(raw.statusGroup),
    actions: actions.length > 0 ? actions : fallbackActions,
    notes: toString(raw.notes, "")
  };
}

function adaptPatientAppointmentActionAudit(raw: BackendPatientAppointmentActionAudit): PatientAppointmentActionAudit {
  return {
    id: toString(raw.id, "unknown-appointment-action"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    appointmentId: toString(raw.appointmentId, ""),
    actionType: toPatientAppointmentActionAuditType(raw.actionType),
    ratingScore: typeof raw.ratingScore === "number" && Number.isFinite(raw.ratingScore) ? raw.ratingScore : null,
    detail: toString(raw.detail, ""),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptPatientAppointmentRebookRequest(raw: BackendPatientAppointmentRebookRequest): PatientAppointmentRebookRequest {
  return {
    id: toString(raw.id, "unknown-rebook-request"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    sourceAppointmentId: toString(raw.sourceAppointmentId, ""),
    requestedDate: toNullableString(raw.requestedDate),
    preferredStartTime: toNullableString(raw.preferredStartTime),
    preferredEndTime: toNullableString(raw.preferredEndTime),
    preferredDoctorName: toString(raw.preferredDoctorName, ""),
    preferredServiceName: toString(raw.preferredServiceName, ""),
    note: toString(raw.note, ""),
    status: toPatientAppointmentRebookStatus(raw.status),
    slotHoldExpiresAtUtc: toNullableString(raw.slotHoldExpiresAtUtc),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    updatedAtUtc: toString(raw.updatedAtUtc, "")
  };
}

function adaptPatientLabResult(raw: BackendPatientLabResult): PatientLabResult {
  return {
    id: toString(raw.id, "unknown-lab-result"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    name: toString(raw.name, "Ket qua xet nghiem"),
    resultDate: toString(raw.resultDate, ""),
    orderingDoctor: toString(raw.orderingDoctor, ""),
    status: toPatientLabResultStatus(raw.status),
    unread: typeof raw.unread === "boolean" ? raw.unread : false,
    values: Array.isArray(raw.values) ? raw.values.filter(isRecord).map((value) => ({
      label: toString(value.label, ""),
      value: toString(value.value, ""),
      reference: toString(value.reference, "")
    })) : [],
    notes: toString(raw.notes, ""),
    releasedAtUtc: toNullableString(raw.releasedAtUtc)
  };
}

function adaptPatientMessageItem(raw: BackendPatientMessageItem): PatientMessageItem {
  return {
    id: toString(raw.id, "unknown-message"),
    sender: toPatientMessageSender(raw.sender),
    body: toString(raw.body, ""),
    sentAtUtc: toString(raw.sentAtUtc, ""),
    attachmentName: toNullableString(raw.attachmentName)
  };
}

function adaptPatientMessageThread(raw: BackendPatientMessageThread): PatientMessageThread {
  return {
    id: toString(raw.id, "unknown-thread"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    doctorName: toString(raw.doctorName, "Phong kham"),
    specialty: toString(raw.specialty, "Cham soc"),
    lastMessage: toString(raw.lastMessage, ""),
    lastMessageAtUtc: toString(raw.lastMessageAtUtc, ""),
    unreadCount: toNumber(raw.unreadCount, 0),
    messages: Array.isArray(raw.messages) ? raw.messages.filter(isRecord).map(adaptPatientMessageItem) : []
  };
}

function adaptPatientPortalActionAudit(raw: BackendPatientPortalActionAudit): PatientPortalActionAudit {
  return {
    id: toString(raw.id, "unknown-portal-action"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    actionType: toString(raw.actionType, ""),
    surface: toString(raw.surface, ""),
    targetId: toString(raw.targetId, ""),
    targetLabel: toString(raw.targetLabel, ""),
    detail: toString(raw.detail, ""),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptPatientProfileAccessAudit(raw: BackendPatientProfileAccessAudit): PatientProfileAccessAudit {
  return {
    id: toString(raw.id, "unknown-profile-access"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    section: toString(raw.section, ""),
    detail: toString(raw.detail, ""),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptTenantNotification(raw: BackendTenantNotificationInboxItem): TenantNotificationInboxItem {
  return {
    id: toString(raw.id, "unknown-notification"),
    tenantId: toString(raw.tenantId, ""),
    title: toString(raw.title, "Notification"),
    message: toString(raw.message, ""),
    type: toTenantNotificationType(raw.type),
    tone: toTenantNotificationTone(raw.tone),
    icon: toString(raw.icon, "i"),
    isRead: typeof raw.isRead === "boolean" ? raw.isRead : false,
    createdAtUtc: toString(raw.createdAtUtc, ""),
    readAtUtc: toNullableString(raw.readAtUtc),
    source: toString(raw.source, "read-model")
  };
}

function adaptNotificationPreference(raw: BackendTenantNotificationPreferenceItem): TenantNotificationPreferenceItem {
  const channels = Array.isArray(raw.enabledChannels)
    ? raw.enabledChannels.map(toNotificationPreferenceChannel).filter((item): item is TenantNotificationPreferenceItem["enabledChannels"][number] => item !== null)
    : [];

  return {
    eventId: toString(raw.eventId, ""),
    eventLabel: toString(raw.eventLabel, "Notification"),
    eventDescription: toString(raw.eventDescription, ""),
    enabledChannels: channels
  };
}

function adaptQuietHours(raw: unknown): TenantNotificationQuietHoursPreference {
  if (!isRecord(raw)) {
    return { enabled: true, start: "22:00", end: "07:00" };
  }

  return {
    enabled: typeof raw.enabled === "boolean" ? raw.enabled : true,
    start: toString(raw.start, "22:00"),
    end: toString(raw.end, "07:00")
  };
}

function adaptNotificationPreferences(raw: BackendTenantNotificationPreferencesResponse): TenantNotificationPreferencesResponse {
  const items = Array.isArray(raw.items)
    ? raw.items.filter(isRecord).map(adaptNotificationPreference)
    : [];

  return {
    items,
    quietHours: adaptQuietHours(raw.quietHours),
    digestMode: toNotificationDigestMode(raw.digestMode),
    source: toString(raw.source, "read-model")
  };
}

function adaptNotificationTestProbe(raw: BackendTenantNotificationTestProbeResponse): TenantNotificationTestProbeResponse {
  const channels = Array.isArray(raw.channels)
    ? raw.channels.map(toNotificationPreferenceChannel).filter((item): item is TenantNotificationTestProbeResponse["channels"][number] => item !== null)
    : [];

  return {
    id: toString(raw.id, "unknown-notification-test-probe"),
    tenantId: toString(raw.tenantId, ""),
    eventId: toString(raw.eventId, ""),
    eventLabel: toString(raw.eventLabel, "Notification"),
    channels,
    digestMode: toNotificationDigestMode(raw.digestMode),
    quietHoursEnabled: typeof raw.quietHoursEnabled === "boolean" ? raw.quietHoursEnabled : false,
    status: toString(raw.status, "queued-provider-free"),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    source: toString(raw.source, "read-model")
  };
}

function adaptNotificationTestProbeList(
  raw: BackendTenantNotificationTestProbeListResponse | BackendTenantNotificationTestProbeResponse[]
): TenantNotificationTestProbeListResponse {
  const items = unwrapItems(raw).filter(isRecord).map(adaptNotificationTestProbe);
  return {
    items,
    total: unwrapTotal(raw, items.length)
  };
}

function adaptNotificationDeliveryOutboxItem(raw: BackendTenantNotificationDeliveryOutboxItem): TenantNotificationDeliveryOutboxItem {
  return {
    id: toString(raw.id, "unknown-notification-delivery-outbox"),
    tenantId: toString(raw.tenantId, ""),
    sourceType: toString(raw.sourceType, "test-probe"),
    sourceId: toString(raw.sourceId, ""),
    eventId: toString(raw.eventId, ""),
    eventLabel: toString(raw.eventLabel, "Notification"),
    channel: toNotificationPreferenceChannel(raw.channel) ?? "in-app",
    digestMode: toNotificationDigestMode(raw.digestMode),
    quietHoursEnabled: typeof raw.quietHoursEnabled === "boolean" ? raw.quietHoursEnabled : false,
    status: toString(raw.status, "queued-provider-free"),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    source: toString(raw.source, "read-model")
  };
}

function adaptNotificationDeliveryOutboxDetail(
  raw: BackendTenantNotificationDeliveryOutboxDetailResponse
): TenantNotificationDeliveryOutboxDetailResponse {
  return {
    ...adaptNotificationDeliveryOutboxItem(raw),
    providerPayloadJson: toString(raw.providerPayloadJson, "{}")
  };
}

function adaptNotificationDeliveryOutboxList(
  raw: BackendTenantNotificationDeliveryOutboxListResponse | BackendTenantNotificationDeliveryOutboxItem[]
): TenantNotificationDeliveryOutboxListResponse {
  const items = unwrapItems(raw).filter(isRecord).map(adaptNotificationDeliveryOutboxItem);
  return {
    items,
    total: unwrapTotal(raw, items.length)
  };
}

function adaptNotificationDeliveryOutboxSummary(
  raw: BackendTenantNotificationDeliveryOutboxSummaryResponse
): TenantNotificationDeliveryOutboxSummaryResponse {
  return {
    tenantId: toString(raw.tenantId, ""),
    total: toNumber(raw.total),
    queuedProviderFree: toNumber(raw.queuedProviderFree),
    claimed: toNumber(raw.claimed),
    failed: toNumber(raw.failed),
    sent: toNumber(raw.sent),
    cancelled: toNumber(raw.cancelled),
    oldestQueuedAtUtc: toNullableString(raw.oldestQueuedAtUtc),
    lastFailedAtUtc: toNullableString(raw.lastFailedAtUtc),
    source: toString(raw.source, "read-model")
  };
}

function adaptReportExport(raw: BackendReportExportResponse): ReportExportResponse {
  return {
    id: toString(raw.id, "unknown-report-export"),
    tenantId: toString(raw.tenantId, ""),
    reportKey: toString(raw.reportKey, "overview"),
    rangeKey: toString(raw.rangeKey, "month"),
    format: "csv",
    fileName: toString(raw.fileName, "clinic-reports.csv"),
    metricCount: toNumber(raw.metricCount),
    status: toString(raw.status, "recorded-provider-free"),
    requestedBy: toNullableString(raw.requestedBy),
    auditReason: toString(raw.auditReason, ""),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    source: toString(raw.source, "read-model")
  };
}

function adaptReportExportList(raw: BackendReportExportListResponse | BackendReportExportResponse[]): ReportExportListResponse {
  const items = unwrapItems(raw).filter(isRecord).map(adaptReportExport);
  return {
    items,
    total: unwrapTotal(raw, items.length)
  };
}

function adaptPatient(raw: BackendPatient): Patient {
  return {
    id: toString(raw.id, "unknown-patient"),
    tenantId: toString(raw.tenantId, ""),
    fullName: toString(raw.fullName, "Benh nhan"),
    gender: toPatientGender(raw.gender),
    dateOfBirth: toString(raw.dateOfBirth, ""),
    phone: toString(raw.phone, ""),
    email: toString(raw.email, ""),
    address: toString(raw.address, ""),
    status: toPatientStatus(raw.status),
    insurance: {
      provider: toString(raw.insuranceProvider, ""),
      policyCode: toString(raw.insurancePolicyCode, ""),
      expiresAt: toNullableString(raw.insuranceExpiresAt),
      plan: toString(raw.insurancePlan, ""),
      verifyStatus: toString(raw.insuranceVerifyStatus, "")
    },
    emergencyContact: {
      name: toString(raw.emergencyContactName, ""),
      relationship: toString(raw.emergencyContactRelationship, ""),
      phone: toString(raw.emergencyContactPhone, "")
    },
    medicalBackground: {
      history: {
        chronic: toString(raw.medicalHistoryChronic, ""),
        surgeries: toString(raw.medicalHistorySurgeries, ""),
        family: toString(raw.medicalHistoryFamily, "")
      },
      allergies: {
        drug: toString(raw.allergyDrug, ""),
        food: toString(raw.allergyFood, ""),
        environmental: toString(raw.allergyEnvironmental, "")
      }
    },
    medicalNotes: Array.isArray(raw.medicalNotes) ? raw.medicalNotes as Patient["medicalNotes"] : [],
    lastVisit: toNullableString(raw.lastVisit),
    totalVisits: toNumber(raw.totalVisits),
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function toBoolean(value: unknown, fallback = false): boolean {
  return typeof value === "boolean" ? value : fallback;
}

function toClinicalRecordStatus(value: unknown): ClinicalRecordStatus {
  const status = toString(value, "draft");
  return status === "draft" || status === "in_review" || status === "signed" || status === "amended"
    ? status
    : "draft";
}

function toClinicalPrescriptionStatus(value: unknown): ClinicalPrescriptionStatus {
  const status = toString(value, "active");
  return status === "draft" || status === "active" || status === "dispensed" || status === "cancelled"
    ? status
    : "active";
}

function toClinicInvoiceStatus(value: unknown): ClinicInvoiceStatus {
  const status = toString(value, "pending");
  return status === "pending" ||
    status === "paid" ||
    status === "partially_paid" ||
    status === "overdue" ||
    status === "refunded" ||
    status === "void"
    ? status
    : "pending";
}

function toClinicPaymentMethod(value: unknown): ClinicPaymentMethod {
  const method = toString(value, "Cash");
  return method === "Cash" ||
    method === "VietQR" ||
    method === "VNPay" ||
    method === "MoMo" ||
    method === "Card" ||
    method === "Insurance"
    ? method
    : "Cash";
}

function toClinicPaymentStatus(value: unknown): ClinicPaymentStatus {
  const status = toString(value, "matched");
  return status === "matched" || status === "pending" || status === "refund_requested" || status === "refunded"
    ? status
    : "matched";
}

function toClinicRevenueRange(value: unknown): ClinicRevenueRange {
  const range = toString(value, "30d");
  return range === "7d" || range === "30d" || range === "90d" || range === "12m" ? range : "30d";
}

function toDashboardTimelineTone(value: unknown): DashboardTimelineTone {
  const tone = toString(value, "confirmed");
  return tone === "confirmed" || tone === "checkedIn" || tone === "pending" || tone === "noShow"
    ? tone
    : "confirmed";
}

function buildClinicalRecordQuery(query?: ClinicalRecordListQuery): string {
  const params = new URLSearchParams();
  if (query?.patientId && query.patientId.trim() !== "") {
    params.set("patientId", query.patientId.trim());
  }

  if (typeof query?.limit === "number" && Number.isFinite(query.limit)) {
    params.set("limit", String(Math.trunc(query.limit)));
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildClinicInvoiceQuery(query?: ClinicInvoiceListQuery): string {
  const params = new URLSearchParams();
  if (query?.status && query.status !== "all") {
    params.set("status", query.status);
  }

  if (query?.search && query.search.trim() !== "") {
    params.set("search", query.search.trim());
  }

  if (typeof query?.limit === "number" && Number.isFinite(query.limit)) {
    params.set("limit", String(Math.trunc(query.limit)));
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function buildClinicPaymentQuery(query?: ClinicPaymentListQuery): string {
  const params = new URLSearchParams();
  if (query?.status && query.status !== "all") {
    params.set("status", query.status);
  }

  if (typeof query?.limit === "number" && Number.isFinite(query.limit)) {
    params.set("limit", String(Math.trunc(query.limit)));
  }

  const search = params.toString();
  return search ? `?${search}` : "";
}

function adaptPrescriptionItem(raw: Record<string, unknown>): ClinicalPrescriptionItem {
  return {
    medicationName: toString(raw.medicationName, ""),
    dosage: toString(raw.dosage, ""),
    frequency: toString(raw.frequency, ""),
    durationDays: toNumber(raw.durationDays, 1),
    instructions: toString(raw.instructions, "")
  };
}

function adaptClinicalPrescription(raw: Record<string, unknown>): ClinicalPrescription {
  return {
    id: toString(raw.id, "unknown-prescription"),
    tenantId: toString(raw.tenantId, ""),
    clinicalRecordId: toString(raw.clinicalRecordId, ""),
    patientId: toString(raw.patientId, ""),
    prescribedBy: toString(raw.prescribedBy, ""),
    diagnosis: toString(raw.diagnosis, ""),
    items: Array.isArray(raw.items) ? raw.items.filter(isRecord).map(adaptPrescriptionItem) : [],
    notes: toString(raw.notes, ""),
    status: toClinicalPrescriptionStatus(raw.status),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    updatedAtUtc: toString(raw.updatedAtUtc, "")
  };
}

function adaptClinicalRecordAttachment(raw: Record<string, unknown>): ClinicalRecordAttachment {
  return {
    id: toString(raw.id, "unknown-attachment"),
    tenantId: toString(raw.tenantId, ""),
    clinicalRecordId: toString(raw.clinicalRecordId, ""),
    fileName: toString(raw.fileName, ""),
    contentType: toString(raw.contentType, "application/octet-stream"),
    fileSizeBytes: toNumber(raw.fileSizeBytes, 0),
    storageKey: toString(raw.storageKey, ""),
    category: toString(raw.category, "diagnostic"),
    uploadedBy: toString(raw.uploadedBy, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptClinicalRecordSummary(raw: Record<string, unknown>): ClinicalRecordSummary {
  return {
    id: toString(raw.id, "unknown-clinical-record"),
    tenantId: toString(raw.tenantId, ""),
    patientId: toString(raw.patientId, ""),
    patientName: toString(raw.patientName, "Benh nhan"),
    visitCode: toString(raw.visitCode, ""),
    visitSummary: toString(raw.visitSummary, ""),
    doctorName: toString(raw.doctorName, ""),
    visitDate: toString(raw.visitDate, ""),
    status: toClinicalRecordStatus(raw.status),
    assessmentText: toString(raw.assessmentText, ""),
    planText: toString(raw.planText, ""),
    subjectiveText: toString(raw.subjectiveText, ""),
    objectiveText: toString(raw.objectiveText, ""),
    signedBy: toNullableString(raw.signedBy),
    signedAtUtc: toNullableString(raw.signedAtUtc),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    updatedAtUtc: toString(raw.updatedAtUtc, "")
  };
}

function adaptClinicalRecordDetail(raw: Record<string, unknown>): ClinicalRecordDetail {
  return {
    ...adaptClinicalRecordSummary(raw),
    prescriptions: Array.isArray(raw.prescriptions)
      ? raw.prescriptions.filter(isRecord).map(adaptClinicalPrescription)
      : [],
    attachments: Array.isArray(raw.attachments)
      ? raw.attachments.filter(isRecord).map(adaptClinicalRecordAttachment)
      : [],
    source: toString(raw.source, "postgresql-live")
  };
}

function adaptClinicInvoiceLineItem(raw: Record<string, unknown>): ClinicInvoiceLineItem {
  return {
    description: toString(raw.description, ""),
    quantity: toNumber(raw.quantity, 1),
    unitPriceVnd: toNumber(raw.unitPriceVnd, 0),
    lineTotalVnd: toNumber(raw.lineTotalVnd, 0),
    serviceId: toNullableString(raw.serviceId)
  };
}

function adaptClinicInvoice(raw: Record<string, unknown>): ClinicInvoice {
  return {
    id: toString(raw.id, "unknown-invoice"),
    tenantId: toString(raw.tenantId, ""),
    invoiceNumber: toString(raw.invoiceNumber, ""),
    patientId: toNullableString(raw.patientId),
    patientName: toString(raw.patientName, ""),
    appointmentId: toNullableString(raw.appointmentId),
    issuedDate: toString(raw.issuedDate, ""),
    dueDate: toNullableString(raw.dueDate),
    subtotalVnd: toNumber(raw.subtotalVnd, 0),
    discountVnd: toNumber(raw.discountVnd, 0),
    totalVnd: toNumber(raw.totalVnd, 0),
    paidVnd: toNumber(raw.paidVnd, 0),
    status: toClinicInvoiceStatus(raw.status),
    lineItems: Array.isArray(raw.lineItems)
      ? raw.lineItems.filter(isRecord).map(adaptClinicInvoiceLineItem)
      : [],
    notes: toString(raw.notes, ""),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    updatedAtUtc: toString(raw.updatedAtUtc, ""),
    source: toString(raw.source, "postgresql-live")
  };
}

function adaptClinicPayment(raw: Record<string, unknown>): ClinicPayment {
  return {
    id: toString(raw.id, "unknown-payment"),
    tenantId: toString(raw.tenantId, ""),
    paymentNumber: toString(raw.paymentNumber, ""),
    invoiceId: toString(raw.invoiceId, ""),
    invoiceNumber: toNullableString(raw.invoiceNumber),
    patientName: toString(raw.patientName, ""),
    method: toClinicPaymentMethod(raw.method),
    amountVnd: toNumber(raw.amountVnd, 0),
    status: toClinicPaymentStatus(raw.status),
    collectedAtUtc: toString(raw.collectedAtUtc, ""),
    referenceCode: toNullableString(raw.referenceCode),
    note: toString(raw.note, ""),
    refundReason: toNullableString(raw.refundReason),
    createdAtUtc: toString(raw.createdAtUtc, ""),
    updatedAtUtc: toString(raw.updatedAtUtc, ""),
    source: toString(raw.source, "postgresql-live")
  };
}

function adaptClinicPaymentSettlement(raw: Record<string, unknown>): ClinicPaymentSettlementResponse {
  return {
    payment: adaptClinicPayment(isRecord(raw.payment) ? raw.payment : {}),
    invoiceId: toString(raw.invoiceId, ""),
    paidVnd: toNumber(raw.paidVnd, 0),
    totalVnd: toNumber(raw.totalVnd, 0),
    invoiceStatus: toClinicInvoiceStatus(raw.invoiceStatus),
    source: toString(raw.source, "postgresql-live")
  };
}

function adaptClinicRevenueBar(raw: Record<string, unknown>): ClinicRevenueBar {
  return {
    bucketKey: toString(raw.bucketKey, ""),
    label: toString(raw.label, ""),
    revenueVnd: toNumber(raw.revenueVnd, 0),
    invoiceCount: toNumber(raw.invoiceCount, 0),
    paymentCount: toNumber(raw.paymentCount, 0)
  };
}

function adaptClinicRevenueSummary(raw: Record<string, unknown>): ClinicRevenueSummaryResponse {
  return {
    tenantId: toString(raw.tenantId, ""),
    range: toClinicRevenueRange(raw.range),
    totalRevenueVnd: toNumber(raw.totalRevenueVnd, 0),
    collectedVnd: toNumber(raw.collectedVnd, 0),
    outstandingVnd: toNumber(raw.outstandingVnd, 0),
    refundedVnd: toNumber(raw.refundedVnd, 0),
    invoiceCount: toNumber(raw.invoiceCount, 0),
    paidInvoiceCount: toNumber(raw.paidInvoiceCount, 0),
    bars: Array.isArray(raw.bars) ? raw.bars.filter(isRecord).map(adaptClinicRevenueBar) : [],
    source: toString(raw.source, "postgresql-live")
  };
}

function adaptDashboardKpis(raw: unknown): DashboardKpiSummary {
  const kpis = isRecord(raw) ? raw : {};
  return {
    todayAppointments: toNumber(kpis.todayAppointments, 0),
    pendingAppointments: toNumber(kpis.pendingAppointments, 0),
    revenueTodayVnd: toNumber(kpis.revenueTodayVnd, 0),
    noShowRatePercent: toNumber(kpis.noShowRatePercent, 0),
    newPatientsThisWeek: toNumber(kpis.newPatientsThisWeek, 0),
    activeDoctors: toNumber(kpis.activeDoctors, 0),
    totalDoctors: toNumber(kpis.totalDoctors, 0)
  };
}

function adaptDashboardTimelineSlot(raw: Record<string, unknown>): DashboardTimelineSlot {
  return {
    appointmentId: toString(raw.appointmentId, "unknown-appointment"),
    time: toString(raw.time, ""),
    endTime: toNullableString(raw.endTime),
    patientName: toString(raw.patientName, ""),
    doctorName: toString(raw.doctorName, ""),
    serviceName: toString(raw.serviceName, ""),
    status: toString(raw.status, "confirmed"),
    tone: toDashboardTimelineTone(raw.tone),
    summary: toString(raw.summary, "")
  };
}

function adaptDashboardRecentPatient(raw: Record<string, unknown>): DashboardRecentPatient {
  return {
    patientId: toString(raw.patientId, "unknown-patient"),
    fullName: toString(raw.fullName, "Benh nhan"),
    phone: toNullableString(raw.phone),
    registeredDate: toString(raw.registeredDate, ""),
    createdAtUtc: toString(raw.createdAtUtc, "")
  };
}

function adaptDashboardOverview(raw: Record<string, unknown>): DashboardOverviewResponse {
  return {
    tenantId: toString(raw.tenantId, ""),
    date: toString(raw.date, ""),
    kpis: adaptDashboardKpis(raw.kpis),
    timelineSlots: Array.isArray(raw.timelineSlots)
      ? raw.timelineSlots.filter(isRecord).map(adaptDashboardTimelineSlot)
      : [],
    recentPatients: Array.isArray(raw.recentPatients)
      ? raw.recentPatients.filter(isRecord).map(adaptDashboardRecentPatient)
      : [],
    source: toString(raw.source, "postgresql-live"),
    generatedAtUtc: toString(raw.generatedAtUtc, "")
  };
}

function adaptTenantSystemSettings(raw: Record<string, unknown>): TenantSystemSettings {
  const clinicInfo = isRecord(raw.clinicInfo) ? raw.clinicInfo : {};
  const analyticsTracker = isRecord(raw.analyticsTracker) ? raw.analyticsTracker : {};

  return {
    tenantId: toString(raw.tenantId, ""),
    clinicInfo: {
      clinicName: toString(clinicInfo.clinicName, ""),
      taxCode: toString(clinicInfo.taxCode, ""),
      licenseNumber: toString(clinicInfo.licenseNumber, ""),
      address: toString(clinicInfo.address, ""),
      hotline: toString(clinicInfo.hotline, ""),
      contactEmail: toString(clinicInfo.contactEmail, "")
    },
    workingHours: Array.isArray(raw.workingHours)
      ? raw.workingHours.filter(isRecord).map((row, index) => ({
          id: toString(row.id, `day-${index + 1}`),
          label: toString(row.label, ""),
          hours: toString(row.hours, ""),
          enabled: toBoolean(row.enabled, true)
        }))
      : [],
    holidayCalendar: Array.isArray(raw.holidayCalendar)
      ? raw.holidayCalendar.filter(isRecord).map((row, index) => ({
          id: toString(row.id, `holiday-${index + 1}`),
          label: toString(row.label, ""),
          dateRange: toString(row.dateRange, ""),
          staffing: toString(row.staffing, ""),
          enabled: toBoolean(row.enabled, false)
        }))
      : [],
    integrations: Array.isArray(raw.integrations)
      ? raw.integrations.filter(isRecord).map((row, index) => ({
          id: toString(row.id, `integration-${index + 1}`),
          label: toString(row.label, ""),
          channel: toString(row.channel, ""),
          helper: toString(row.helper, ""),
          enabled: toBoolean(row.enabled, false)
        }))
      : [],
    paymentProviders: Array.isArray(raw.paymentProviders)
      ? raw.paymentProviders.filter(isRecord).map((row, index) => ({
          id: toString(row.id, `provider-${index + 1}`),
          label: toString(row.label, ""),
          provider: toString(row.provider, ""),
          helper: toString(row.helper, ""),
          enabled: toBoolean(row.enabled, false)
        }))
      : [],
    analyticsTracker: {
      gaMeasurementId: toString(analyticsTracker.gaMeasurementId, ""),
      fbPixelId: toString(analyticsTracker.fbPixelId, ""),
      consentBannerEnabled: toBoolean(analyticsTracker.consentBannerEnabled, false),
      anonymizeIp: toBoolean(analyticsTracker.anonymizeIp, true),
      publishValidationRequired: toBoolean(analyticsTracker.publishValidationRequired, false)
    },
    securityPolicies: Array.isArray(raw.securityPolicies)
      ? raw.securityPolicies.filter(isRecord).map((row, index) => ({
          id: toString(row.id, `policy-${index + 1}`),
          label: toString(row.label, ""),
          description: toString(row.description, ""),
          enabled: toBoolean(row.enabled, false)
        }))
      : [],
    auditReason: toNullableString(raw.auditReason),
    updatedBy: toNullableString(raw.updatedBy),
    updatedAtUtc: toString(raw.updatedAtUtc, ""),
    source: toString(raw.source, "postgresql-live")
  };
}

export function createClinicOperationsApiClient(options: ClinicOperationsClientOptions): ClinicOperationsClient {
  const tenantId = () => resolveTenantId(options.tenantId);
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId,
    headers: options.headers,
    refreshAccessToken: options.refreshAccessToken
  });

  return {
    async listServices() {
      const raw = await http.request<ItemsEnvelope<BackendClinicService>>(
        `/api/tenants/${tenantId()}/catalog/services`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptService);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async createService(request) {
      const raw = await http.request<BackendClinicService>(
        `/api/tenants/${tenantId()}/catalog/services`,
        {
          method: "POST",
          body: {
            name: request.name,
            category: request.category,
            description: request.description,
            durationMinutes: request.duration,
            price: request.price,
            currency: request.currency
          }
        }
      );
      return adaptService(raw);
    },

    async updateService(serviceId, request) {
      const raw = await http.request<BackendClinicService>(
        `/api/tenants/${tenantId()}/catalog/services/${encodeURIComponent(serviceId)}`,
        {
          method: "PUT",
          body: {
            name: request.name,
            category: request.category,
            description: request.description,
            durationMinutes: request.duration,
            price: request.price,
            currency: request.currency,
            status: request.status
          }
        }
      );
      return adaptService(raw);
    },

    async listStaff() {
      const raw = await http.request<ItemsEnvelope<BackendStaffMember>>(
        `/api/tenants/${tenantId()}/catalog/staff`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptStaff);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async createStaff(request) {
      const raw = await http.request<BackendStaffMember>(
        `/api/tenants/${tenantId()}/catalog/staff`,
        {
          method: "POST",
          body: {
            fullName: request.fullName,
            role: request.role,
            specialization: request.specialization,
            phone: request.phone,
            email: request.email
          }
        }
      );
      return adaptStaff(raw);
    },

    async updateStaff(staffId, request) {
      const raw = await http.request<BackendStaffMember>(
        `/api/tenants/${tenantId()}/catalog/staff/${encodeURIComponent(staffId)}`,
        {
          method: "PUT",
          body: {
            fullName: request.fullName,
            role: request.role,
            specialization: request.specialization,
            phone: request.phone,
            email: request.email,
            status: request.status
          }
        }
      );
      return adaptStaff(raw);
    },

    async updateStaffSchedule(staffId, request) {
      const raw = await http.request<BackendStaffMember>(
        `/api/tenants/${tenantId()}/catalog/staff/${encodeURIComponent(staffId)}/schedule`,
        {
          method: "PUT",
          body: {
            schedule: request.schedule.map((item) => ({
              dayOfWeek: item.dayOfWeek,
              startTime: item.startTime,
              endTime: item.endTime,
              isAvailable: item.isAvailable
            })),
            assignedServices: request.assignedServices,
            auditReason: request.auditReason,
            requestedBy: request.requestedBy
          }
        }
      );
      return adaptStaff(raw);
    },

    async listAppointments(query) {
      const raw = await http.request<ItemsEnvelope<BackendAppointment>>(
        `/api/tenants/${tenantId()}/appointments/${buildAppointmentQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptAppointment);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async listAppointmentStatusAudit(appointmentId, limit) {
      const raw = await http.request<ItemsEnvelope<BackendAppointmentStatusAuditEntry>>(
        `/api/tenants/${tenantId()}/appointments/${encodeURIComponent(appointmentId)}/status-audit${buildLimitQuery(limit)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptAppointmentStatusAuditEntry);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async listPatientAppointments(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientAppointmentHistory>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientAppointmentHistory);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async getPatientAppointment(patientId, appointmentId) {
      const raw = await http.request<BackendPatientAppointmentHistory>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/${encodeURIComponent(appointmentId)}`
      );
      return adaptPatientAppointmentHistory(raw);
    },

    async listPatientAppointmentActions(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientAppointmentActionAudit>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/actions${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientAppointmentActionAudit);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async registerPatientAppointmentAction(patientId, appointmentId, request) {
      const raw = await http.request<BackendPatientAppointmentActionAudit>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/${encodeURIComponent(appointmentId)}/actions`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptPatientAppointmentActionAudit(raw);
    },

    async listPatientAppointmentRebookRequests(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientAppointmentRebookRequest>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/rebook-requests${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientAppointmentRebookRequest);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async registerPatientAppointmentRebookRequest(patientId, appointmentId, request) {
      const raw = await http.request<BackendPatientAppointmentRebookRequest>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/appointments/${encodeURIComponent(appointmentId)}/rebook-requests`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptPatientAppointmentRebookRequest(raw);
    },

    async listPatientLabResults(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientLabResult>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/lab-results${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientLabResult);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async getPatientLabResult(patientId, labResultId) {
      const raw = await http.request<BackendPatientLabResult>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/lab-results/${encodeURIComponent(labResultId)}`
      );
      return adaptPatientLabResult(raw);
    },

    async markPatientLabResultRead(patientId, labResultId, auditReason) {
      const raw = await http.request<BackendPatientLabResult>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/lab-results/${encodeURIComponent(labResultId)}/read`,
        {
          method: "PUT",
          body: { auditReason }
        }
      );
      return adaptPatientLabResult(raw);
    },

    async listPatientMessageThreads(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientMessageThread>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/messages${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientMessageThread);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async getPatientMessageThread(patientId, threadId) {
      const raw = await http.request<BackendPatientMessageThread>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/messages/${encodeURIComponent(threadId)}`
      );
      return adaptPatientMessageThread(raw);
    },

    async markPatientMessageThreadRead(patientId, threadId, request) {
      const raw = await http.request<BackendPatientMessageThread>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/messages/${encodeURIComponent(threadId)}/read`,
        {
          method: "PUT",
          body: request
        }
      );
      return adaptPatientMessageThread(raw);
    },

    async sendPatientMessage(patientId, threadId, request) {
      const raw = await http.request<BackendPatientMessageThread>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/messages/${encodeURIComponent(threadId)}/messages`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptPatientMessageThread(raw);
    },

    async listPatientPortalActions(patientId, limit) {
      const query = typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
      const raw = await http.request<ItemsEnvelope<BackendPatientPortalActionAudit>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/portal-actions${query}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientPortalActionAudit);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async registerPatientPortalAction(patientId, request) {
      const raw = await http.request<BackendPatientPortalActionAudit>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/portal-actions`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptPatientPortalActionAudit(raw);
    },

    async listTenantNotifications(query) {
      const raw = await http.request<TenantNotificationInboxResponse | ItemsEnvelope<BackendTenantNotificationInboxItem>>(
        `/api/tenants/${tenantId()}/notifications${buildTenantNotificationQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptTenantNotification);
      return {
        items,
        total: unwrapTotal(raw, items.length),
        unread: Array.isArray(raw)
          ? items.filter((item) => !item.isRead).length
          : toNumber((raw as { unread?: unknown }).unread, 0)
      };
    },

    markTenantNotificationsRead(request) {
      return http.request<MarkTenantNotificationsReadResponse>(
        `/api/tenants/${tenantId()}/notifications/read`,
        {
          method: "PUT",
          body: request
        }
      );
    },

    async listTenantNotificationPreferences(limit) {
      const raw = await http.request<BackendTenantNotificationPreferencesResponse>(
        `/api/tenants/${tenantId()}/notifications/preferences${buildLimitQuery(limit)}`
      );
      return adaptNotificationPreferences(raw);
    },

    updateTenantNotificationPreferences(request) {
      return http.request<UpdateTenantNotificationPreferencesResponse>(
        `/api/tenants/${tenantId()}/notifications/preferences`,
        {
          method: "PUT",
          body: request
        }
      );
    },

    async listTenantNotificationTestProbes(limit) {
      const raw = await http.request<BackendTenantNotificationTestProbeListResponse | BackendTenantNotificationTestProbeResponse[]>(
        `/api/tenants/${tenantId()}/notifications/test-probes${buildLimitQuery(limit)}`
      );
      return adaptNotificationTestProbeList(raw);
    },

    async listTenantNotificationDeliveryOutbox(query) {
      const raw = await http.request<BackendTenantNotificationDeliveryOutboxListResponse | BackendTenantNotificationDeliveryOutboxItem[]>(
        `/api/tenants/${tenantId()}/notifications/delivery-outbox${buildNotificationDeliveryOutboxQuery(query)}`
      );
      return adaptNotificationDeliveryOutboxList(raw);
    },

    async getTenantNotificationDeliveryOutboxSummary() {
      const raw = await http.request<BackendTenantNotificationDeliveryOutboxSummaryResponse>(
        `/api/tenants/${tenantId()}/notifications/delivery-outbox/summary`
      );
      return adaptNotificationDeliveryOutboxSummary(raw);
    },

    async getTenantNotificationDeliveryOutbox(outboxId) {
      const raw = await http.request<BackendTenantNotificationDeliveryOutboxDetailResponse>(
        `/api/tenants/${tenantId()}/notifications/delivery-outbox/${encodeURIComponent(outboxId)}`
      );
      return adaptNotificationDeliveryOutboxDetail(raw);
    },

    async retryTenantNotificationDeliveryOutbox(outboxId, request) {
      const raw = await http.request<BackendTenantNotificationDeliveryOutboxItem>(
        `/api/tenants/${tenantId()}/notifications/delivery-outbox/${encodeURIComponent(outboxId)}/retry`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptNotificationDeliveryOutboxItem(raw);
    },

    async cancelTenantNotificationDeliveryOutbox(outboxId, request) {
      const raw = await http.request<BackendTenantNotificationDeliveryOutboxItem>(
        `/api/tenants/${tenantId()}/notifications/delivery-outbox/${encodeURIComponent(outboxId)}/cancel`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptNotificationDeliveryOutboxItem(raw);
    },

    async registerTenantNotificationTestProbe(request) {
      const raw = await http.request<BackendTenantNotificationTestProbeResponse>(
        `/api/tenants/${tenantId()}/notifications/test-probes`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptNotificationTestProbe(raw);
    },

    async listReportExportRequests(limit) {
      const raw = await http.request<BackendReportExportListResponse | BackendReportExportResponse[]>(
        `/api/tenants/${tenantId()}/reports/export-requests${buildLimitQuery(limit)}`
      );
      return adaptReportExportList(raw);
    },

    async getReportExportRequest(exportRequestId) {
      const raw = await http.request<BackendReportExportResponse>(
        `/api/tenants/${tenantId()}/reports/export-requests/${encodeURIComponent(exportRequestId)}`
      );
      return adaptReportExport(raw);
    },

    async registerReportExportRequest(request) {
      const raw = await http.request<BackendReportExportResponse>(
        `/api/tenants/${tenantId()}/reports/export-requests`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptReportExport(raw);
    },

    async createAppointment(request) {
      const raw = await http.request<BackendAppointment>(
        `/api/tenants/${tenantId()}/appointments/`,
        {
          method: "POST",
          body: {
            patientName: request.patientName,
            patientPhone: request.patientPhone,
            serviceId: request.serviceId,
            serviceName: request.serviceName ?? "",
            staffId: request.staffId,
            staffName: request.staffName ?? "",
            date: request.date,
            startTime: request.startTime,
            endTime: request.endTime,
            source: request.source,
            notes: request.notes
          }
        }
      );
      return adaptAppointment(raw);
    },

    async getAppointment(appointmentId) {
      const raw = await http.request<BackendAppointment>(
        `/api/tenants/${tenantId()}/appointments/${encodeURIComponent(appointmentId)}`
      );
      return adaptAppointment(raw);
    },

    async createPatient(request) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/`,
        {
          method: "POST",
          body: {
            fullName: request.fullName,
            gender: request.gender,
            dateOfBirth: request.dateOfBirth,
            phone: request.phone,
            email: request.email,
            address: request.address
          }
        }
      );
      return adaptPatient(raw);
    },

    async updateAppointmentStatus(appointmentId, status, auditReason) {
      const raw = await http.request<BackendAppointment>(
        `/api/tenants/${tenantId()}/appointments/${appointmentId}/status`,
        {
          method: "PATCH",
          body: {
            status,
            auditReason: auditReason?.trim() || "clinic-admin.appointment.status_update",
            requestedBy: "clinic-admin"
          }
        }
      );
      return adaptAppointment(raw);
    },

    async listPatients(query) {
      const raw = await http.request<ItemsEnvelope<BackendPatient>>(
        `/api/tenants/${tenantId()}/patients/${buildPatientListQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatient);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async getPatient(patientId) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}`
      );
      return adaptPatient(raw);
    },

    async listPatientProfileAccesses(patientId, limit) {
      const raw = await http.request<ItemsEnvelope<BackendPatientProfileAccessAudit>>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/profile-accesses${buildLimitQuery(limit)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptPatientProfileAccessAudit);
      return { items, total: unwrapTotal(raw, items.length) };
    },

    async registerPatientProfileAccess(patientId, request) {
      const raw = await http.request<BackendPatientProfileAccessAudit>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/profile-accesses`,
        {
          method: "POST",
          body: {
            section: request.section,
            detail: request.detail,
            auditReason: request.auditReason
          }
        }
      );
      return adaptPatientProfileAccessAudit(raw);
    },

    async updatePatient(patientId, request) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}`,
        {
          method: "PUT",
          body: {
            fullName: request.fullName,
            gender: request.gender,
            dateOfBirth: request.dateOfBirth,
            phone: request.phone,
            email: request.email,
            address: request.address,
            status: request.status
          }
        }
      );
      return adaptPatient(raw);
    },

    async updatePatientInsurance(patientId, request) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/insurance`,
        {
          method: "PUT",
          body: {
            provider: request.provider,
            policyCode: request.policyCode,
            expiresAt: request.expiresAt,
            plan: request.plan,
            verifyStatus: request.verifyStatus,
            auditReason: request.auditReason
          }
        }
      );
      return adaptPatient(raw);
    },

    async updatePatientEmergencyContact(patientId, request) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/emergency-contact`,
        {
          method: "PUT",
          body: {
            name: request.name,
            relationship: request.relationship,
            phone: request.phone,
            auditReason: request.auditReason
          }
        }
      );
      return adaptPatient(raw);
    },

    async updatePatientMedicalBackground(patientId, request) {
      const raw = await http.request<BackendPatient>(
        `/api/tenants/${tenantId()}/patients/${encodeURIComponent(patientId)}/medical-background`,
        {
          method: "PUT",
          body: {
            medicalHistoryChronic: request.history.chronic,
            medicalHistorySurgeries: request.history.surgeries,
            medicalHistoryFamily: request.history.family,
            allergyDrug: request.allergies.drug,
            allergyFood: request.allergies.food,
            allergyEnvironmental: request.allergies.environmental,
            auditReason: request.auditReason
          }
        }
      );
      return adaptPatient(raw);
    },

    async listClinicalRecords(query) {
      const raw = await http.request<ItemsEnvelope<Record<string, unknown>> & { source?: unknown }>(
        `/api/tenants/${tenantId()}/clinical-records${buildClinicalRecordQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptClinicalRecordSummary);
      return {
        items,
        total: unwrapTotal(raw, items.length),
        source: isRecord(raw) ? toString(raw.source, "postgresql-live") : "postgresql-live"
      };
    },

    async getClinicalRecord(recordId) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records/${encodeURIComponent(recordId)}`
      );
      return adaptClinicalRecordDetail(isRecord(raw) ? raw : {});
    },

    async createClinicalRecord(request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicalRecordDetail(isRecord(raw) ? raw : {});
    },

    async updateClinicalRecord(recordId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records/${encodeURIComponent(recordId)}`,
        {
          method: "PUT",
          body: request
        }
      );
      return adaptClinicalRecordDetail(isRecord(raw) ? raw : {});
    },

    async signClinicalRecord(recordId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records/${encodeURIComponent(recordId)}/sign`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicalRecordDetail(isRecord(raw) ? raw : {});
    },

    async createClinicalPrescription(recordId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records/${encodeURIComponent(recordId)}/prescriptions`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicalPrescription(isRecord(raw) ? raw : {});
    },

    async createClinicalRecordAttachment(recordId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinical-records/${encodeURIComponent(recordId)}/attachments`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicalRecordAttachment(isRecord(raw) ? raw : {});
    },

    async listClinicInvoices(query) {
      const raw = await http.request<ItemsEnvelope<Record<string, unknown>> & { source?: unknown }>(
        `/api/tenants/${tenantId()}/clinic-billing/invoices${buildClinicInvoiceQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptClinicInvoice);
      return {
        items,
        total: unwrapTotal(raw, items.length),
        source: isRecord(raw) ? toString(raw.source, "postgresql-live") : "postgresql-live"
      };
    },

    async getClinicInvoice(invoiceId) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/invoices/${encodeURIComponent(invoiceId)}`
      );
      return adaptClinicInvoice(isRecord(raw) ? raw : {});
    },

    async createClinicInvoice(request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/invoices`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicInvoice(isRecord(raw) ? raw : {});
    },

    async listClinicPayments(query) {
      const raw = await http.request<ItemsEnvelope<Record<string, unknown>> & { source?: unknown }>(
        `/api/tenants/${tenantId()}/clinic-billing/payments${buildClinicPaymentQuery(query)}`
      );
      const items = unwrapItems(raw).filter(isRecord).map(adaptClinicPayment);
      return {
        items,
        total: unwrapTotal(raw, items.length),
        source: isRecord(raw) ? toString(raw.source, "postgresql-live") : "postgresql-live"
      };
    },

    async collectClinicPayment(invoiceId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/invoices/${encodeURIComponent(invoiceId)}/payments`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicPaymentSettlement(isRecord(raw) ? raw : {});
    },

    async requestClinicPaymentRefund(paymentId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/payments/${encodeURIComponent(paymentId)}/refund-requests`,
        {
          method: "POST",
          body: request
        }
      );
      return adaptClinicPayment(isRecord(raw) ? raw : {});
    },

    async completeClinicPaymentRefund(paymentId, request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/payments/${encodeURIComponent(paymentId)}/refund-complete`,
        {
          method: "POST",
          body: request ?? {}
        }
      );
      return adaptClinicPaymentSettlement(isRecord(raw) ? raw : {});
    },

    async getClinicBillingRevenue(range = "30d") {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/clinic-billing/revenue?range=${encodeURIComponent(range)}`
      );
      return adaptClinicRevenueSummary(isRecord(raw) ? raw : {});
    },

    async getDashboardOverview() {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/dashboard/overview`
      );
      return adaptDashboardOverview(isRecord(raw) ? raw : {});
    },

    async getSystemSettings() {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/system-settings`
      );
      return adaptTenantSystemSettings(isRecord(raw) ? raw : {});
    },

    async updateSystemSettings(request) {
      const raw = await http.request<Record<string, unknown>>(
        `/api/tenants/${tenantId()}/system-settings`,
        {
          method: "PUT",
          body: request
        }
      );
      return adaptTenantSystemSettings(isRecord(raw) ? raw : {});
    }
  };
}
