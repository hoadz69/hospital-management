import {
  createClinicOperationsApiClient,
  HttpError,
  type ClinicOperationsClient as ApiClinicOperationsClient
} from "@clinic-saas/api-client";
import type {
  Appointment,
  AppointmentListQuery,
  AppointmentStatus,
  AppointmentStatusAuditEntry,
  CancelTenantNotificationDeliveryOutboxRequest,
  ClinicInvoice,
  ClinicInvoiceListQuery,
  ClinicPayment,
  ClinicPaymentListQuery,
  ClinicPaymentSettlementResponse,
  ClinicRevenueRange,
  ClinicRevenueSummaryResponse,
  ClinicService,
  ClinicalPrescription,
  ClinicalRecordAttachment,
  ClinicalRecordDetail,
  ClinicalRecordListQuery,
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
  DashboardOverviewResponse,
  MarkTenantNotificationsReadRequest,
  MarkTenantNotificationsReadResponse,
  ReportExportRequest,
  ReportExportResponse,
  RequestClinicPaymentRefundRequest,
  RetryTenantNotificationDeliveryOutboxRequest,
  RegisterTenantNotificationTestProbeRequest,
  Patient,
  PatientProfileAccessAudit,
  PatientListQuery,
  RegisterPatientProfileAccessRequest,
  SignClinicalRecordRequest,
  TenantNotificationDeliveryOutboxDetailResponse,
  TenantNotificationDeliveryOutboxItem,
  TenantNotificationDeliveryOutboxListQuery,
  TenantNotificationDeliveryOutboxSummaryResponse,
  TenantNotificationPreferencesResponse,
  TenantNotificationInboxItem,
  TenantNotificationListQuery,
  TenantNotificationTestProbeResponse,
  TenantSystemSettings,
  UpdateClinicalRecordRequest,
  UpdateTenantNotificationPreferencesRequest,
  UpdateTenantNotificationPreferencesResponse,
  UpdatePatientEmergencyContactRequest,
  UpdatePatientInsuranceRequest,
  UpdatePatientMedicalBackgroundRequest,
  StaffMember,
  UpdatePatientRequest,
  UpdateStaffScheduleRequest,
  UpdateStaffRequest,
  UpsertServiceRequest,
  UpsertTenantSystemSettingsRequest
} from "@clinic-saas/shared-types";
import { clinicApiContext, type ClinicApiMode } from "./clinicApiContext";
import { readClinicRealtimeAccessToken } from "./clinicRealtimeService";
import {
  collectMockClinicPayment,
  completeMockClinicPaymentRefund,
  createMockClinicInvoice,
  createMockClinicalPrescription,
  createMockClinicalRecord,
  createMockClinicalRecordAttachment,
  createMockService,
  createMockStaff,
  getMockClinicBillingRevenue,
  getMockClinicInvoice,
  getMockClinicalRecord,
  getMockDashboardOverview,
  getMockSystemSettings,
  listMockAppointments,
  listMockClinicInvoices,
  listMockClinicPayments,
  listMockClinicalRecords,
  listMockPatients,
  listMockServices,
  listMockStaff,
  requestMockClinicPaymentRefund,
  signMockClinicalRecord,
  updateMockAppointmentStatus,
  updateMockClinicalRecord,
  updateMockPatient,
  updateMockPatientEmergencyContact,
  updateMockPatientInsurance,
  updateMockPatientMedicalBackground,
  updateMockStaff,
  updateMockStaffSchedule,
  updateMockService,
  updateMockSystemSettings
} from "./clinicOperationsMock";

export type ClinicOperationsSource = "api" | "mock";

export type ClinicOperationsResult<T> = {
  items: T;
  source: ClinicOperationsSource;
  total?: number;
  unread?: number;
};

export type ClinicOperationsClientOptions = {
  baseUrl?: string;
  tenantId: string;
  clinicRole?: string;
  mode: ClinicApiMode;
  fallbackToMock?: boolean;
};

export type ClinicOperationsClient = {
  listServices(): Promise<ClinicOperationsResult<ClinicService[]>>;
  createService(request: UpsertServiceRequest): Promise<ClinicService>;
  updateService(serviceId: string, request: UpsertServiceRequest): Promise<ClinicService>;
  listStaff(): Promise<ClinicOperationsResult<StaffMember[]>>;
  createStaff(request: CreateStaffRequest): Promise<StaffMember>;
  updateStaff(staffId: string, request: UpdateStaffRequest): Promise<StaffMember>;
  updateStaffSchedule(staffId: string, request: UpdateStaffScheduleRequest): Promise<StaffMember>;
  listAppointments(query: AppointmentListQuery): Promise<ClinicOperationsResult<Appointment[]>>;
  listAppointmentStatusAudit(appointmentId: string, limit?: number): Promise<ClinicOperationsResult<AppointmentStatusAuditEntry[]>>;
  getAppointment(appointmentId: string): Promise<ClinicOperationsResult<Appointment>>;
  createAppointment(request: CreateAppointmentRequest): Promise<Appointment>;
  createPatient(request: CreatePatientRequest): Promise<Patient>;
  updateAppointmentStatus(appointmentId: string, status: AppointmentStatus, auditReason?: string): Promise<Appointment>;
  listPatients(query?: PatientListQuery): Promise<ClinicOperationsResult<Patient[]>>;
  getPatient(patientId: string): Promise<ClinicOperationsResult<Patient>>;
  listPatientProfileAccesses(patientId: string, limit?: number): Promise<ClinicOperationsResult<PatientProfileAccessAudit[]>>;
  registerPatientProfileAccess(
    patientId: string,
    request: RegisterPatientProfileAccessRequest
  ): Promise<ClinicOperationsResult<PatientProfileAccessAudit>>;
  updatePatient(patientId: string, request: UpdatePatientRequest): Promise<Patient>;
  updatePatientInsurance(patientId: string, request: UpdatePatientInsuranceRequest): Promise<Patient>;
  updatePatientEmergencyContact(patientId: string, request: UpdatePatientEmergencyContactRequest): Promise<Patient>;
  updatePatientMedicalBackground(patientId: string, request: UpdatePatientMedicalBackgroundRequest): Promise<Patient>;
  listNotifications(query?: TenantNotificationListQuery): Promise<ClinicOperationsResult<TenantNotificationInboxItem[]>>;
  markNotificationsRead(request: MarkTenantNotificationsReadRequest): Promise<MarkTenantNotificationsReadResponse>;
  listNotificationPreferences(limit?: number): Promise<ClinicOperationsResult<TenantNotificationPreferencesResponse>>;
  updateNotificationPreferences(
    request: UpdateTenantNotificationPreferencesRequest
  ): Promise<UpdateTenantNotificationPreferencesResponse>;
  listNotificationTestProbes(limit?: number): Promise<ClinicOperationsResult<TenantNotificationTestProbeResponse[]>>;
  listNotificationDeliveryOutbox(
    query?: TenantNotificationDeliveryOutboxListQuery
  ): Promise<ClinicOperationsResult<TenantNotificationDeliveryOutboxItem[]>>;
  getNotificationDeliveryOutboxSummary(): Promise<ClinicOperationsResult<TenantNotificationDeliveryOutboxSummaryResponse>>;
  getNotificationDeliveryOutbox(outboxId: string): Promise<ClinicOperationsResult<TenantNotificationDeliveryOutboxDetailResponse>>;
  retryNotificationDeliveryOutbox(
    outboxId: string,
    request: RetryTenantNotificationDeliveryOutboxRequest
  ): Promise<ClinicOperationsResult<TenantNotificationDeliveryOutboxItem>>;
  cancelNotificationDeliveryOutbox(
    outboxId: string,
    request: CancelTenantNotificationDeliveryOutboxRequest
  ): Promise<ClinicOperationsResult<TenantNotificationDeliveryOutboxItem>>;
  registerNotificationTestProbe(
    request: RegisterTenantNotificationTestProbeRequest
  ): Promise<ClinicOperationsResult<TenantNotificationTestProbeResponse>>;
  listReportExportRequests(limit?: number): Promise<ClinicOperationsResult<ReportExportResponse[]>>;
  getReportExportRequest(exportRequestId: string): Promise<ClinicOperationsResult<ReportExportResponse>>;
  registerReportExportRequest(request: ReportExportRequest): Promise<ClinicOperationsResult<ReportExportResponse>>;
  listClinicalRecords(query?: ClinicalRecordListQuery): Promise<ClinicOperationsResult<ClinicalRecordSummary[]>>;
  getClinicalRecord(recordId: string): Promise<ClinicOperationsResult<ClinicalRecordDetail>>;
  createClinicalRecord(request: CreateClinicalRecordRequest): Promise<ClinicOperationsResult<ClinicalRecordDetail>>;
  updateClinicalRecord(
    recordId: string,
    request: UpdateClinicalRecordRequest
  ): Promise<ClinicOperationsResult<ClinicalRecordDetail>>;
  signClinicalRecord(
    recordId: string,
    request: SignClinicalRecordRequest
  ): Promise<ClinicOperationsResult<ClinicalRecordDetail>>;
  createClinicalPrescription(
    recordId: string,
    request: CreateClinicalPrescriptionRequest
  ): Promise<ClinicOperationsResult<ClinicalPrescription>>;
  createClinicalRecordAttachment(
    recordId: string,
    request: CreateClinicalRecordAttachmentRequest
  ): Promise<ClinicOperationsResult<ClinicalRecordAttachment>>;
  listClinicInvoices(query?: ClinicInvoiceListQuery): Promise<ClinicOperationsResult<ClinicInvoice[]>>;
  getClinicInvoice(invoiceId: string): Promise<ClinicOperationsResult<ClinicInvoice>>;
  createClinicInvoice(request: CreateClinicInvoiceRequest): Promise<ClinicOperationsResult<ClinicInvoice>>;
  listClinicPayments(query?: ClinicPaymentListQuery): Promise<ClinicOperationsResult<ClinicPayment[]>>;
  collectClinicPayment(
    invoiceId: string,
    request: CollectClinicPaymentRequest
  ): Promise<ClinicOperationsResult<ClinicPaymentSettlementResponse>>;
  requestClinicPaymentRefund(
    paymentId: string,
    request: RequestClinicPaymentRefundRequest
  ): Promise<ClinicOperationsResult<ClinicPayment>>;
  completeClinicPaymentRefund(
    paymentId: string,
    request?: CompleteClinicPaymentRefundRequest
  ): Promise<ClinicOperationsResult<ClinicPaymentSettlementResponse>>;
  getClinicBillingRevenue(range?: ClinicRevenueRange): Promise<ClinicOperationsResult<ClinicRevenueSummaryResponse>>;
  getDashboardOverview(): Promise<ClinicOperationsResult<DashboardOverviewResponse>>;
  getSystemSettings(): Promise<ClinicOperationsResult<TenantSystemSettings>>;
  updateSystemSettings(request: UpsertTenantSystemSettingsRequest): Promise<ClinicOperationsResult<TenantSystemSettings>>;
};

function hasBaseUrl(value: string | undefined) {
  return typeof value === "string";
}

function createRealClient(options: ClinicOperationsClientOptions): ApiClinicOperationsClient | null {
  const missingConfig = !hasBaseUrl(options.baseUrl) || !options.tenantId.trim();
  if (missingConfig && options.mode === "real") {
    throw new Error("Clinic operations real mode requires VITE_API_BASE_URL and VITE_CLINIC_TENANT_ID.");
  }

  if (missingConfig) {
    return null;
  }

  return createClinicOperationsApiClient({
    baseUrl: options.baseUrl!,
    tenantId: options.tenantId,
    headers: () => {
      const token = readClinicRealtimeAccessToken(import.meta.env.VITE_CLINIC_ACCESS_TOKEN);
      return {
        "X-Clinic-Role": options.clinicRole,
        ...(token ? { Authorization: `Bearer ${token}` } : {})
      };
    }
  });
}

async function withItemFallback<T>(
  action: (client: ApiClinicOperationsClient) => Promise<T>,
  fallback: () => T,
  client: ApiClinicOperationsClient | null,
  fallbackEnabled: boolean,
  rethrowHttpError = false
): Promise<ClinicOperationsResult<T>> {
  if (!client) {
    return { items: fallback(), source: "mock" };
  }

  try {
    return { items: await action(client), source: "api" };
  } catch (error) {
    if (!fallbackEnabled || (rethrowHttpError && error instanceof HttpError)) {
      throw error;
    }

    return { items: fallback(), source: "mock" };
  }
}

async function withListFallback<T>(
  action: (client: ApiClinicOperationsClient) => Promise<T[]>,
  fallback: () => T[],
  client: ApiClinicOperationsClient | null,
  fallbackEnabled: boolean
): Promise<ClinicOperationsResult<T[]>> {
  if (!client) {
    return { items: fallback(), source: "mock" };
  }

  try {
    return { items: await action(client), source: "api" };
  } catch (error) {
    if (!fallbackEnabled) {
      throw error;
    }

    return { items: fallback(), source: "mock" };
  }
}

function createMockNotificationReadResponse(): MarkTenantNotificationsReadResponse {
  return {
    markedRead: 0,
    readAtUtc: new Date().toISOString()
  };
}

function createMockNotificationPreferencesResponse(): TenantNotificationPreferencesResponse {
  return {
    items: [],
    quietHours: {
      enabled: true,
      start: "22:00",
      end: "07:00"
    },
    digestMode: "realtime",
    source: "mock"
  };
}

function createMockNotificationPreferencesUpdateResponse(
  request: UpdateTenantNotificationPreferencesRequest
): UpdateTenantNotificationPreferencesResponse {
  return {
    updated: request.items.length,
    updatedAtUtc: new Date().toISOString()
  };
}

function createMockNotificationTestProbeResponse(
  request: RegisterTenantNotificationTestProbeRequest,
  tenantId: string
): TenantNotificationTestProbeResponse {
  return {
    id: "local-notification-test-probe",
    tenantId,
    eventId: request.eventId,
    eventLabel: request.eventId,
    channels: [...request.channels],
    digestMode: request.digestMode,
    quietHoursEnabled: request.quietHoursEnabled,
    status: "local-fallback",
    createdAtUtc: new Date().toISOString(),
    source: "mock"
  };
}

function createMockNotificationDeliveryOutboxRetryResponse(
  outboxId: string,
  tenantId: string
): TenantNotificationDeliveryOutboxItem {
  return {
    id: outboxId,
    tenantId,
    sourceType: "test-probe",
    sourceId: "",
    eventId: "system-alert",
    eventLabel: "Local delivery retry",
    channel: "in-app",
    digestMode: "realtime",
    quietHoursEnabled: false,
    status: "local-fallback",
    createdAtUtc: new Date().toISOString(),
    source: "mock"
  };
}

function createMockNotificationDeliveryOutboxDetailResponse(
  outboxId: string,
  tenantId: string
): TenantNotificationDeliveryOutboxDetailResponse {
  return {
    ...createMockNotificationDeliveryOutboxRetryResponse(outboxId, tenantId),
    eventLabel: "Local delivery payload",
    providerPayloadJson: JSON.stringify(
      {
        eventId: "system-alert",
        channel: "in-app",
        source: "mock",
        message: "Provider payload fallback is local because Notification API is unavailable."
      },
      null,
      2
    )
  };
}

function createMockNotificationDeliveryOutboxSummaryResponse(tenantId: string): TenantNotificationDeliveryOutboxSummaryResponse {
  return {
    tenantId,
    total: 0,
    queuedProviderFree: 0,
    claimed: 0,
    failed: 0,
    sent: 0,
    cancelled: 0,
    oldestQueuedAtUtc: null,
    lastFailedAtUtc: null,
    source: "mock"
  };
}

function createMockPatientProfileAccessResponse(
  patientId: string,
  request: RegisterPatientProfileAccessRequest,
  tenantId: string
): PatientProfileAccessAudit {
  return {
    id: `local-profile-access-${patientId}`,
    tenantId,
    patientId,
    section: request.section,
    detail: request.detail ?? "",
    auditReason: request.auditReason,
    createdAtUtc: new Date().toISOString()
  };
}

function createMockReportExportResponse(
  request: ReportExportRequest,
  tenantId: string
): ReportExportResponse {
  return {
    id: "local-report-export",
    tenantId,
    reportKey: request.reportKey,
    rangeKey: request.rangeKey,
    format: request.format,
    fileName: request.fileName,
    metricCount: request.metricCount,
    status: "local-fallback",
    requestedBy: request.requestedBy ?? null,
    auditReason: request.auditReason,
    createdAtUtc: new Date().toISOString(),
    source: "mock"
  };
}

function createMockReportExportDetailResponse(exportRequestId: string, tenantId: string): ReportExportResponse {
  return {
    id: exportRequestId,
    tenantId,
    reportKey: "overview",
    rangeKey: "month",
    format: "csv",
    fileName: "clinic-reports-local.csv",
    metricCount: 0,
    status: "local-fallback",
    requestedBy: "clinic-admin",
    auditReason: "clinic-admin.reports.export.local-detail",
    createdAtUtc: new Date().toISOString(),
    source: "mock"
  };
}

export function createClinicOperationsClient(options: ClinicOperationsClientOptions): ClinicOperationsClient {
  const mode = options.mode;
  const fallbackEnabled = options.fallbackToMock !== false;
  const realClient = mode === "mock" ? null : createRealClient(options);

  return {
    listServices() {
      return withListFallback(
        async (client) => (await client.listServices()).items,
        listMockServices,
        realClient,
        fallbackEnabled
      );
    },

    async createService(request) {
      if (!realClient) {
        return createMockService(request);
      }

      try {
        return await realClient.createService(request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return createMockService(request);
      }
    },

    async updateService(serviceId, request) {
      if (!realClient) {
        return updateMockService(serviceId, request);
      }

      try {
        return await realClient.updateService(serviceId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockService(serviceId, request);
      }
    },

    listStaff() {
      return withListFallback(
        async (client) => (await client.listStaff()).items,
        listMockStaff,
        realClient,
        fallbackEnabled
      );
    },

    async createStaff(request) {
      if (!realClient) {
        return createMockStaff(request);
      }

      try {
        return await realClient.createStaff(request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return createMockStaff(request);
      }
    },

    async updateStaff(staffId, request) {
      if (!realClient) {
        return updateMockStaff(staffId, request);
      }

      try {
        return await realClient.updateStaff(staffId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockStaff(staffId, request);
      }
    },

    async updateStaffSchedule(staffId, request) {
      if (!realClient) {
        return updateMockStaffSchedule(staffId, request);
      }

      try {
        return await realClient.updateStaffSchedule(staffId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockStaffSchedule(staffId, request);
      }
    },

    listAppointments(query) {
      return withListFallback(
        async (client) => (await client.listAppointments(query)).items,
        () => listMockAppointments(query),
        realClient,
        fallbackEnabled
      );
    },

    listAppointmentStatusAudit(appointmentId, limit) {
      return withListFallback(
        async (client) => (await client.listAppointmentStatusAudit(appointmentId, limit)).items,
        () => [],
        realClient,
        fallbackEnabled
      );
    },

    async getAppointment(appointmentId) {
      const fallback = () => {
        const appointment = listMockAppointments({}).find((item) => item.id === appointmentId);
        if (!appointment) {
          throw new Error("Khong tim thay lich hen trong mock fallback.");
        }

        return appointment;
      };

      if (!realClient) {
        return { items: fallback(), source: "mock" };
      }

      try {
        return { items: await realClient.getAppointment(appointmentId), source: "api" };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: fallback(), source: "mock" };
      }
    },

    async createAppointment(request) {
      if (!realClient) {
        throw new Error("Create appointment requires the real Clinic Operations API.");
      }

      return realClient.createAppointment(request);
    },

    async updateAppointmentStatus(appointmentId, status, auditReason) {
      if (!realClient) {
        return updateMockAppointmentStatus(appointmentId, status);
      }

      try {
        return await realClient.updateAppointmentStatus(appointmentId, status, auditReason);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockAppointmentStatus(appointmentId, status);
      }
    },

    listPatients(query) {
      return withListFallback(
        async (client) => (await client.listPatients(query)).items,
        listMockPatients,
        realClient,
        fallbackEnabled
      );
    },

    async getPatient(patientId) {
      const fallback = () => {
        const patient = listMockPatients().find((item) => item.id === patientId);
        if (!patient) {
          throw new Error("Khong tim thay benh nhan trong mock fallback.");
        }

        return patient;
      };

      if (!realClient) {
        return { items: fallback(), source: "mock" };
      }

      try {
        return { items: await realClient.getPatient(patientId), source: "api" };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: fallback(), source: "mock" };
      }
    },

    listPatientProfileAccesses(patientId, limit) {
      return withListFallback(
        async (client) => (await client.listPatientProfileAccesses(patientId, limit)).items,
        () => [],
        realClient,
        fallbackEnabled
      );
    },

    async registerPatientProfileAccess(patientId, request) {
      if (!realClient) {
        return { items: createMockPatientProfileAccessResponse(patientId, request, options.tenantId), source: "mock" };
      }

      try {
        return { items: await realClient.registerPatientProfileAccess(patientId, request), source: "api" };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: createMockPatientProfileAccessResponse(patientId, request, options.tenantId), source: "mock" };
      }
    },

    async createPatient(request) {
      if (!realClient) {
        throw new Error("Create patient requires the real Clinic Operations API.");
      }

      return realClient.createPatient(request);
    },

    async updatePatient(patientId, request) {
      if (!realClient) {
        return updateMockPatient(patientId, request);
      }

      try {
        return await realClient.updatePatient(patientId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockPatient(patientId, request);
      }
    },

    async updatePatientInsurance(patientId, request) {
      if (!realClient) {
        return updateMockPatientInsurance(patientId, request);
      }

      try {
        return await realClient.updatePatientInsurance(patientId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockPatientInsurance(patientId, request);
      }
    },

    async updatePatientEmergencyContact(patientId, request) {
      if (!realClient) {
        return updateMockPatientEmergencyContact(patientId, request);
      }

      try {
        return await realClient.updatePatientEmergencyContact(patientId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockPatientEmergencyContact(patientId, request);
      }
    },

    async updatePatientMedicalBackground(patientId, request) {
      if (!realClient) {
        return updateMockPatientMedicalBackground(patientId, request);
      }

      try {
        return await realClient.updatePatientMedicalBackground(patientId, request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return updateMockPatientMedicalBackground(patientId, request);
      }
    },

    async listNotifications(query) {
      if (!realClient) {
        return { items: [], source: "mock", total: 0, unread: 0 };
      }

      try {
        const response = await realClient.listTenantNotifications(query);
        return {
          items: response.items,
          source: "api",
          total: response.total,
          unread: response.unread
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: [], source: "mock", total: 0, unread: 0 };
      }
    },

    async markNotificationsRead(request) {
      if (!realClient) {
        return createMockNotificationReadResponse();
      }

      try {
        return await realClient.markTenantNotificationsRead(request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return createMockNotificationReadResponse();
      }
    },

    async listNotificationPreferences(limit) {
      if (!realClient) {
        return { items: createMockNotificationPreferencesResponse(), source: "mock" };
      }

      try {
        return {
          items: await realClient.listTenantNotificationPreferences(limit),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: createMockNotificationPreferencesResponse(), source: "mock" };
      }
    },

    async updateNotificationPreferences(request) {
      if (!realClient) {
        return createMockNotificationPreferencesUpdateResponse(request);
      }

      try {
        return await realClient.updateTenantNotificationPreferences(request);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return createMockNotificationPreferencesUpdateResponse(request);
      }
    },

    listNotificationTestProbes(limit) {
      return withListFallback(
        async (client) => (await client.listTenantNotificationTestProbes(limit)).items,
        () => [],
        realClient,
        fallbackEnabled
      );
    },

    listNotificationDeliveryOutbox(query) {
      return withListFallback(
        async (client) => (await client.listTenantNotificationDeliveryOutbox(query)).items,
        () => [],
        realClient,
        fallbackEnabled
      );
    },

    async getNotificationDeliveryOutboxSummary() {
      if (!realClient) {
        return {
          items: createMockNotificationDeliveryOutboxSummaryResponse(options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.getTenantNotificationDeliveryOutboxSummary(),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockNotificationDeliveryOutboxSummaryResponse(options.tenantId),
          source: "mock"
        };
      }
    },

    async getNotificationDeliveryOutbox(outboxId) {
      if (!realClient) {
        return {
          items: createMockNotificationDeliveryOutboxDetailResponse(outboxId, options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.getTenantNotificationDeliveryOutbox(outboxId),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockNotificationDeliveryOutboxDetailResponse(outboxId, options.tenantId),
          source: "mock"
        };
      }
    },

    async retryNotificationDeliveryOutbox(outboxId, request) {
      if (!realClient) {
        return {
          items: createMockNotificationDeliveryOutboxRetryResponse(outboxId, options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.retryTenantNotificationDeliveryOutbox(outboxId, request),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockNotificationDeliveryOutboxRetryResponse(outboxId, options.tenantId),
          source: "mock"
        };
      }
    },

    async cancelNotificationDeliveryOutbox(outboxId, request) {
      const fallback = () => ({
        ...createMockNotificationDeliveryOutboxRetryResponse(outboxId, options.tenantId),
        eventLabel: "Local delivery cancel",
        status: "local-fallback"
      });

      if (!realClient) {
        return {
          items: fallback(),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.cancelTenantNotificationDeliveryOutbox(outboxId, request),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: fallback(),
          source: "mock"
        };
      }
    },

    async registerNotificationTestProbe(request) {
      if (!realClient) {
        return {
          items: createMockNotificationTestProbeResponse(request, options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.registerTenantNotificationTestProbe(request),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockNotificationTestProbeResponse(request, options.tenantId),
          source: "mock"
        };
      }
    },

    listReportExportRequests(limit) {
      return withListFallback(
        async (client) => (await client.listReportExportRequests(limit)).items,
        () => [],
        realClient,
        fallbackEnabled
      );
    },

    async getReportExportRequest(exportRequestId) {
      if (!realClient) {
        return {
          items: createMockReportExportDetailResponse(exportRequestId, options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.getReportExportRequest(exportRequestId),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockReportExportDetailResponse(exportRequestId, options.tenantId),
          source: "mock"
        };
      }
    },

    async registerReportExportRequest(request) {
      if (!realClient) {
        return {
          items: createMockReportExportResponse(request, options.tenantId),
          source: "mock"
        };
      }

      try {
        return {
          items: await realClient.registerReportExportRequest(request),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: createMockReportExportResponse(request, options.tenantId),
          source: "mock"
        };
      }
    },

    listClinicalRecords(query) {
      return withListFallback(
        async (client) => (await client.listClinicalRecords(query)).items,
        () => listMockClinicalRecords(query),
        realClient,
        fallbackEnabled
      );
    },

    getClinicalRecord(recordId) {
      return withItemFallback(
        (client) => client.getClinicalRecord(recordId),
        () => getMockClinicalRecord(recordId),
        realClient,
        fallbackEnabled,
        true
      );
    },

    createClinicalRecord(request) {
      return withItemFallback(
        (client) => client.createClinicalRecord(request),
        () => createMockClinicalRecord(request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    updateClinicalRecord(recordId, request) {
      return withItemFallback(
        (client) => client.updateClinicalRecord(recordId, request),
        () => updateMockClinicalRecord(recordId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    signClinicalRecord(recordId, request) {
      return withItemFallback(
        (client) => client.signClinicalRecord(recordId, request),
        () => signMockClinicalRecord(recordId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    createClinicalPrescription(recordId, request) {
      return withItemFallback(
        (client) => client.createClinicalPrescription(recordId, request),
        () => createMockClinicalPrescription(recordId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    createClinicalRecordAttachment(recordId, request) {
      return withItemFallback(
        (client) => client.createClinicalRecordAttachment(recordId, request),
        () => createMockClinicalRecordAttachment(recordId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    listClinicInvoices(query) {
      return withListFallback(
        async (client) => (await client.listClinicInvoices(query)).items,
        () => listMockClinicInvoices(query),
        realClient,
        fallbackEnabled
      );
    },

    getClinicInvoice(invoiceId) {
      return withItemFallback(
        (client) => client.getClinicInvoice(invoiceId),
        () => getMockClinicInvoice(invoiceId),
        realClient,
        fallbackEnabled,
        true
      );
    },

    createClinicInvoice(request) {
      return withItemFallback(
        (client) => client.createClinicInvoice(request),
        () => createMockClinicInvoice(request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    listClinicPayments(query) {
      return withListFallback(
        async (client) => (await client.listClinicPayments(query)).items,
        () => listMockClinicPayments(query),
        realClient,
        fallbackEnabled
      );
    },

    collectClinicPayment(invoiceId, request) {
      return withItemFallback(
        (client) => client.collectClinicPayment(invoiceId, request),
        () => collectMockClinicPayment(invoiceId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    requestClinicPaymentRefund(paymentId, request) {
      return withItemFallback(
        (client) => client.requestClinicPaymentRefund(paymentId, request),
        () => requestMockClinicPaymentRefund(paymentId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    completeClinicPaymentRefund(paymentId, request) {
      return withItemFallback(
        (client) => client.completeClinicPaymentRefund(paymentId, request),
        () => completeMockClinicPaymentRefund(paymentId, request),
        realClient,
        fallbackEnabled,
        true
      );
    },

    getClinicBillingRevenue(range = "30d") {
      return withItemFallback(
        (client) => client.getClinicBillingRevenue(range),
        () => getMockClinicBillingRevenue(range),
        realClient,
        fallbackEnabled
      );
    },

    getDashboardOverview() {
      return withItemFallback(
        (client) => client.getDashboardOverview(),
        getMockDashboardOverview,
        realClient,
        fallbackEnabled
      );
    },

    getSystemSettings() {
      return withItemFallback(
        (client) => client.getSystemSettings(),
        getMockSystemSettings,
        realClient,
        fallbackEnabled
      );
    },

    updateSystemSettings(request) {
      return withItemFallback(
        (client) => client.updateSystemSettings(request),
        () => updateMockSystemSettings(request),
        realClient,
        fallbackEnabled,
        true
      );
    }
  };
}

export const clinicOperationsClient = createClinicOperationsClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: clinicApiContext.tenantId,
  clinicRole: clinicApiContext.clinicRole,
  mode: (import.meta.env.VITE_CLINIC_OPERATIONS_API_MODE ?? "auto") as ClinicApiMode,
  fallbackToMock: import.meta.env.VITE_CLINIC_OPERATIONS_API_FALLBACK !== "false"
});
