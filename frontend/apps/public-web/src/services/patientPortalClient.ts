import { createHttpClient } from "@clinic-saas/api-client";
import type {
  MarkPatientMessageThreadReadRequest,
  Patient,
  PatientAppointmentActionAudit,
  PatientAppointmentHistoryListResponse,
  PatientAppointmentRebookRequest,
  PatientLabResult,
  PatientLabResultListResponse,
  PatientMessageThread,
  PatientMessageThreadListResponse,
  PatientPortalActionAudit,
  PatientPortalActionListResponse,
  RegisterPatientAppointmentActionRequest,
  RegisterPatientAppointmentRebookRequest,
  RegisterPatientPortalActionRequest,
  SendPatientMessageRequest
} from "@clinic-saas/shared-types";
import { readPatientSession, type PatientSession } from "./patientSession";

export type PatientPortalDashboardResponse = {
  tenantId: string;
  patientId: string;
  patient: Patient;
  appointments: PatientAppointmentHistoryListResponse;
  labResults: PatientLabResultListResponse;
  messages: PatientMessageThreadListResponse;
};

export type CancelPatientAppointmentRequest = {
  detail?: string;
  auditReason?: string;
};

export type PatientPortalClient = {
  getDashboard(): Promise<PatientPortalDashboardResponse>;
  listAppointments(limit?: number): Promise<PatientAppointmentHistoryListResponse>;
  listAppointmentActions(limit?: number): Promise<PatientAppointmentActionAudit[]>;
  registerAppointmentAction(
    appointmentId: string,
    request: RegisterPatientAppointmentActionRequest
  ): Promise<PatientAppointmentActionAudit>;
  rebookAppointment(
    appointmentId: string,
    request: RegisterPatientAppointmentRebookRequest
  ): Promise<PatientAppointmentRebookRequest>;
  rescheduleAppointment(
    appointmentId: string,
    request: RegisterPatientAppointmentRebookRequest
  ): Promise<PatientAppointmentRebookRequest>;
  cancelAppointment(
    appointmentId: string,
    request?: CancelPatientAppointmentRequest
  ): Promise<PatientPortalActionAudit>;
  listLabResults(limit?: number): Promise<PatientLabResultListResponse>;
  getLabResult(labResultId: string): Promise<PatientLabResult>;
  markLabResultRead(labResultId: string, auditReason: string): Promise<PatientLabResult>;
  listMessages(limit?: number): Promise<PatientMessageThreadListResponse>;
  getMessageThread(threadId: string): Promise<PatientMessageThread>;
  markMessageThreadRead(
    threadId: string,
    request: MarkPatientMessageThreadReadRequest
  ): Promise<PatientMessageThread>;
  sendMessage(threadId: string, request: SendPatientMessageRequest): Promise<PatientMessageThread>;
  listPortalActions(limit?: number): Promise<PatientPortalActionListResponse>;
  registerPortalAction(request: RegisterPatientPortalActionRequest): Promise<PatientPortalActionAudit>;
};

export function createPatientPortalClient(session: PatientSession): PatientPortalClient {
  const baseUrl = (import.meta.env.VITE_API_BASE_URL ?? "").trim().replace(/\/$/, "");
  const tenantId = encodeURIComponent(session.tenantId);

  const http = createHttpClient({
    baseUrl,
    headers: () => {
      const current = readPatientSession() ?? session;
      return {
        "X-Tenant-Id": current.tenantId,
        Authorization: `${current.tokenType} ${current.accessToken}`
      };
    }
  });

  function buildLimitQuery(limit?: number) {
    return typeof limit === "number" && Number.isFinite(limit) ? `?limit=${Math.trunc(limit)}` : "";
  }

  return {
    getDashboard() {
      return http.request<PatientPortalDashboardResponse>(`/api/tenants/${tenantId}/patient-portal/dashboard`);
    },

    listAppointments(limit) {
      return http.request<PatientAppointmentHistoryListResponse>(
        `/api/tenants/${tenantId}/patient-portal/appointments${buildLimitQuery(limit)}`
      );
    },

    async listAppointmentActions(limit) {
      const res = await http.request<{ items?: PatientAppointmentActionAudit[] }>(
        `/api/tenants/${tenantId}/patient-portal/appointments/actions${buildLimitQuery(limit)}`
      );
      return Array.isArray(res.items) ? res.items : [];
    },

    registerAppointmentAction(appointmentId, request) {
      return http.request<PatientAppointmentActionAudit>(
        `/api/tenants/${tenantId}/patient-portal/appointments/${encodeURIComponent(appointmentId)}/actions`,
        {
          method: "POST",
          body: request
        }
      );
    },

    rebookAppointment(appointmentId, request) {
      return http.request<PatientAppointmentRebookRequest>(
        `/api/tenants/${tenantId}/patient-portal/appointments/${encodeURIComponent(appointmentId)}/rebook`,
        {
          method: "POST",
          body: request
        }
      );
    },

    rescheduleAppointment(appointmentId, request) {
      return http.request<PatientAppointmentRebookRequest>(
        `/api/tenants/${tenantId}/patient-portal/appointments/${encodeURIComponent(appointmentId)}/reschedule`,
        {
          method: "POST",
          body: request
        }
      );
    },

    cancelAppointment(appointmentId, request = {}) {
      return http.request<PatientPortalActionAudit>(
        `/api/tenants/${tenantId}/patient-portal/appointments/${encodeURIComponent(appointmentId)}/cancel`,
        {
          method: "POST",
          body: request
        }
      );
    },

    listLabResults(limit) {
      return http.request<PatientLabResultListResponse>(
        `/api/tenants/${tenantId}/patient-portal/lab-results${buildLimitQuery(limit)}`
      );
    },

    getLabResult(labResultId) {
      return http.request<PatientLabResult>(
        `/api/tenants/${tenantId}/patient-portal/lab-results/${encodeURIComponent(labResultId)}`
      );
    },

    markLabResultRead(labResultId, auditReason) {
      return http.request<PatientLabResult>(
        `/api/tenants/${tenantId}/patient-portal/lab-results/${encodeURIComponent(labResultId)}/read`,
        {
          method: "PUT",
          body: { auditReason }
        }
      );
    },

    listMessages(limit) {
      return http.request<PatientMessageThreadListResponse>(
        `/api/tenants/${tenantId}/patient-portal/messages${buildLimitQuery(limit)}`
      );
    },

    getMessageThread(threadId) {
      return http.request<PatientMessageThread>(
        `/api/tenants/${tenantId}/patient-portal/messages/threads/${encodeURIComponent(threadId)}`
      );
    },

    markMessageThreadRead(threadId, request) {
      return http.request<PatientMessageThread>(
        `/api/tenants/${tenantId}/patient-portal/messages/threads/${encodeURIComponent(threadId)}/read`,
        {
          method: "PUT",
          body: request
        }
      );
    },

    sendMessage(threadId, request) {
      return http.request<PatientMessageThread>(
        `/api/tenants/${tenantId}/patient-portal/messages/threads/${encodeURIComponent(threadId)}/messages`,
        {
          method: "POST",
          body: request
        }
      );
    },

    listPortalActions(limit) {
      return http.request<PatientPortalActionListResponse>(
        `/api/tenants/${tenantId}/patient-portal/portal-actions${buildLimitQuery(limit)}`
      );
    },

    registerPortalAction(request) {
      return http.request<PatientPortalActionAudit>(
        `/api/tenants/${tenantId}/patient-portal/portal-actions`,
        {
          method: "POST",
          body: request
        }
      );
    }
  };
}

export function getActivePatientPortalClient(): { session: PatientSession; client: PatientPortalClient } | null {
  const session = readPatientSession();
  if (!session) {
    return null;
  }

  return {
    session,
    client: createPatientPortalClient(session)
  };
}
