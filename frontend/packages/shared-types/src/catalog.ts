export type ServiceStatus = "active" | "inactive" | "draft";

export type ServiceCategory =
  | "general"
  | "specialist"
  | "dental"
  | "dermatology"
  | "nutrition"
  | "rehabilitation"
  | "laboratory"
  | "imaging"
  | "other";

export type ClinicService = {
  id: string;
  tenantId: string;
  name: string;
  category: ServiceCategory;
  description: string;
  duration: number;
  price: number;
  currency: string;
  status: ServiceStatus;
  createdAt: string;
  updatedAt: string;
};

export type StaffRole =
  | "doctor"
  | "nurse"
  | "technician"
  | "receptionist"
  | "pharmacist"
  | "therapist"
  | "other";

export type StaffStatus = "active" | "on_leave" | "inactive";

export type WorkSchedule = {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  isAvailable: boolean;
};

export type StaffMember = {
  id: string;
  tenantId: string;
  fullName: string;
  role: StaffRole;
  specialization: string;
  phone: string;
  email: string;
  avatarUrl: string | null;
  status: StaffStatus;
  schedule: WorkSchedule[];
  assignedServices: string[];
  createdAt: string;
  updatedAt: string;
};

export type ServiceListResponse = {
  items: ClinicService[];
  total: number;
};

export type StaffListResponse = {
  items: StaffMember[];
  total: number;
};

export type UpsertServiceRequest = Omit<ClinicService, "id" | "tenantId" | "createdAt" | "updatedAt">;

export type CreateStaffRequest = Pick<StaffMember, "fullName" | "role" | "specialization" | "phone" | "email">;

export type UpdateStaffRequest = Pick<StaffMember, "fullName" | "role" | "specialization" | "phone" | "email" | "status">;

export type UpdateStaffScheduleRequest = Pick<StaffMember, "schedule" | "assignedServices"> & {
  auditReason?: string;
  requestedBy?: string;
};

export type UpsertStaffRequest = Omit<StaffMember, "id" | "tenantId" | "createdAt" | "updatedAt">;
