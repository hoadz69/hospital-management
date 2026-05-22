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

export type AppointmentListQuery = string | {
  date?: string;
  from?: string;
  to?: string;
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
