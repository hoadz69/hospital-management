export type AppointmentStatus =
  | "confirmed"
  | "waiting"
  | "in_progress"
  | "completed"
  | "cancelled"
  | "no_show";

export type BookingSource = "online" | "phone" | "walk_in" | "referral";

export type TimeSlot = {
  startTime: string;
  endTime: string;
  isAvailable: boolean;
};

export type Appointment = {
  id: string;
  tenantId: string;
  patientName: string;
  patientPhone: string;
  serviceId: string;
  serviceName: string;
  staffId: string;
  staffName: string;
  date: string;
  startTime: string;
  endTime: string;
  status: AppointmentStatus;
  source: BookingSource;
  notes: string;
  createdAt: string;
  updatedAt: string;
};

export type AppointmentListResponse = {
  items: Appointment[];
  total: number;
};

export type AppointmentStatusAuditEntry = {
  id: string;
  tenantId: string;
  appointmentId: string;
  previousStatus: AppointmentStatus;
  newStatus: AppointmentStatus;
  requestedBy: string;
  auditReason: string;
  createdAtUtc: string;
};

export type AppointmentStatusAuditListResponse = {
  items: AppointmentStatusAuditEntry[];
  total: number;
};

export type AppointmentListQuery = string | {
  date?: string;
  from?: string;
  to?: string;
  staffId?: string;
  serviceId?: string;
  status?: AppointmentStatus | "all";
};

export type PatientAppointmentStatusGroup = "upcoming" | "done" | "cancelled";

export type PatientAppointmentAction = "detail" | "rebook" | "rate";

export type PatientAppointmentHistory = {
  id: string;
  tenantId: string;
  patientId: string;
  appointmentDate: string;
  startTime: string;
  endTime: string;
  doctorName: string;
  doctorInitials: string;
  serviceName: string;
  status: string;
  statusGroup: PatientAppointmentStatusGroup;
  actions: PatientAppointmentAction[];
  notes: string;
};

export type PatientAppointmentHistoryListResponse = {
  items: PatientAppointmentHistory[];
  total: number;
};

export type RegisterPatientAppointmentActionRequest = {
  actionType: "rating" | "rebook";
  ratingScore?: number | null;
  detail?: string | null;
  auditReason: string;
};

export type PatientAppointmentActionAudit = {
  id: string;
  tenantId: string;
  patientId: string;
  appointmentId: string;
  actionType: "rating" | "rebook";
  ratingScore: number | null;
  detail: string;
  auditReason: string;
  createdAtUtc: string;
};

export type PatientAppointmentActionListResponse = {
  items: PatientAppointmentActionAudit[];
  total: number;
};

export type RegisterPatientAppointmentRebookRequest = {
  requestedDate?: string | null;
  preferredStartTime?: string | null;
  preferredEndTime?: string | null;
  preferredDoctorName?: string | null;
  preferredServiceName?: string | null;
  note?: string | null;
  auditReason: string;
};

export type PatientAppointmentRebookRequest = {
  id: string;
  tenantId: string;
  patientId: string;
  sourceAppointmentId: string;
  requestedDate: string | null;
  preferredStartTime: string | null;
  preferredEndTime: string | null;
  preferredDoctorName: string;
  preferredServiceName: string;
  note: string;
  status: "requested" | "hold_requested" | "confirmed" | "cancelled" | "expired";
  slotHoldExpiresAtUtc: string | null;
  auditReason: string;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type PatientAppointmentRebookRequestListResponse = {
  items: PatientAppointmentRebookRequest[];
  total: number;
};

export type CreateAppointmentRequest = {
  patientName: string;
  patientPhone: string;
  serviceId: string;
  serviceName?: string;
  staffId: string;
  staffName?: string;
  date: string;
  startTime: string;
  endTime: string;
  source: BookingSource;
  notes: string;
};
