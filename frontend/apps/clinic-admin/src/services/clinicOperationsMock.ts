import { mockTenant } from "@clinic-saas/shared-types";
import type {
  AppointmentListQuery,
  Appointment,
  AppointmentStatus,
  ClinicService,
  CreateStaffRequest,
  Patient,
  UpdatePatientEmergencyContactRequest,
  UpdatePatientInsuranceRequest,
  UpdatePatientMedicalBackgroundRequest,
  StaffMember,
  UpdatePatientRequest,
  UpdateStaffScheduleRequest,
  UpdateStaffRequest,
  UpsertServiceRequest
} from "@clinic-saas/shared-types";

let mockServices: ClinicService[] = [
  {
    id: "svc-001",
    tenantId: mockTenant.id,
    name: "Kham tong quat",
    category: "general",
    description: "Kham suc khoe tong quat dinh ky, do huyet ap, xet nghiem co ban.",
    duration: 30,
    price: 350000,
    currency: "VND",
    status: "active",
    createdAt: "2026-01-15T08:00:00Z",
    updatedAt: "2026-03-10T10:00:00Z"
  },
  {
    id: "svc-002",
    tenantId: mockTenant.id,
    name: "Nha khoa - Lay cao rang",
    category: "dental",
    description: "Lay cao rang sieu am, danh bong men rang.",
    duration: 45,
    price: 250000,
    currency: "VND",
    status: "active",
    createdAt: "2026-01-20T08:00:00Z",
    updatedAt: "2026-04-01T09:00:00Z"
  }
];

const mockStaff: StaffMember[] = [
  {
    id: "staff-001",
    tenantId: mockTenant.id,
    fullName: "BS. Nguyen Thanh Lan",
    role: "doctor",
    specialization: "Noi tong quat",
    phone: "0901234567",
    email: "lan.nguyen@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 2, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 3, startTime: "08:00", endTime: "12:00", isAvailable: true }
    ],
    assignedServices: ["svc-001"],
    createdAt: "2026-01-10T08:00:00Z",
    updatedAt: "2026-04-01T08:00:00Z"
  },
  {
    id: "staff-002",
    tenantId: mockTenant.id,
    fullName: "BS. Tran Quoc Huy",
    role: "doctor",
    specialization: "Tim mach",
    phone: "0912345678",
    email: "huy.tran@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [
      { dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 3, startTime: "08:00", endTime: "17:00", isAvailable: true },
      { dayOfWeek: 5, startTime: "08:00", endTime: "17:00", isAvailable: true }
    ],
    assignedServices: ["svc-001"],
    createdAt: "2026-01-15T08:00:00Z",
    updatedAt: "2026-03-20T08:00:00Z"
  }
];

let mockAppointments: Appointment[] = [
  {
    id: "apt-001",
    tenantId: mockTenant.id,
    patientName: "Nguyen Minh Anh",
    patientPhone: "0901234567",
    serviceId: "svc-001",
    serviceName: "Kham tong quat",
    staffId: "staff-001",
    staffName: "BS. Nguyen Thanh Lan",
    date: "2026-05-18",
    startTime: "08:30",
    endTime: "09:00",
    status: "in_progress",
    source: "online",
    notes: "Tai kham dinh ky",
    createdAt: "2026-05-17T10:00:00Z",
    updatedAt: "2026-05-18T08:30:00Z"
  },
  {
    id: "apt-002",
    tenantId: mockTenant.id,
    patientName: "Tran Quoc Bao",
    patientPhone: "0912345678",
    serviceId: "svc-001",
    serviceName: "Tai kham tim mach",
    staffId: "staff-002",
    staffName: "BS. Tran Quoc Huy",
    date: "2026-05-18",
    startTime: "09:10",
    endTime: "09:40",
    status: "waiting",
    source: "phone",
    notes: "",
    createdAt: "2026-05-16T14:00:00Z",
    updatedAt: "2026-05-16T14:00:00Z"
  }
];

const mockPatients: Patient[] = [
  {
    id: "pat-001",
    tenantId: mockTenant.id,
    fullName: "Nguyen Minh Anh",
    gender: "female",
    dateOfBirth: "1990-03-15",
    phone: "0901234567",
    email: "minhanh@email.com",
    address: "123 Nguyen Hue, Q1, TP.HCM",
    status: "active",
    insurance: {
      provider: "BHYT",
      policyCode: "HS-123",
      expiresAt: "2027-12-31",
      plan: "Goi tieu chuan",
      verifyStatus: "verified"
    },
    emergencyContact: {
      name: "Nguyen Minh Anh",
      relationship: "Nguoi than",
      phone: "0901000222"
    },
    medicalBackground: {
      history: {
        chronic: "Tang huyet ap nhe, theo doi dinh ky",
        surgeries: "",
        family: "Me dai thao duong type 2"
      },
      allergies: {
        drug: "Penicillin - can xac minh truoc khi ke toa",
        food: "Hai san - benh nhan tu khai",
        environmental: "Bui min, phan hoa theo mua"
      }
    },
    medicalNotes: [
      { id: "note-1", date: "2026-05-18", staffName: "BS. Nguyen Thanh Lan", content: "Kham tong quat dinh ky, chi so binh thuong." }
    ],
    lastVisit: "2026-05-18",
    totalVisits: 8,
    createdAt: "2025-06-10T08:00:00Z",
    updatedAt: "2026-05-18T09:00:00Z"
  },
  {
    id: "pat-002",
    tenantId: mockTenant.id,
    fullName: "Tran Quoc Bao",
    gender: "male",
    dateOfBirth: "1985-07-22",
    phone: "0912345678",
    email: "quocbao@email.com",
    address: "45 Le Loi, Q3, TP.HCM",
    status: "active",
    insurance: {
      provider: "Bao hiem tu nhan",
      policyCode: "VIP-456",
      expiresAt: "2026-10-15",
      plan: "Tim mach mo rong",
      verifyStatus: "pending"
    },
    emergencyContact: {
      name: "Tran Gia Bao",
      relationship: "Lien he du phong",
      phone: "0901000333"
    },
    medicalBackground: {
      history: {
        chronic: "Tang huyet ap, roi loan lipid mau",
        surgeries: "",
        family: "Cha co tien su benh tim mach"
      },
      allergies: {
        drug: "",
        food: "",
        environmental: ""
      }
    },
    medicalNotes: [
      { id: "note-2", date: "2026-05-10", staffName: "BS. Tran Quoc Huy", content: "Tai kham tim mach, huyet ap on dinh." }
    ],
    lastVisit: "2026-05-10",
    totalVisits: 12,
    createdAt: "2024-11-01T08:00:00Z",
    updatedAt: "2026-05-10T10:00:00Z"
  },
  {
    id: "pat-003",
    tenantId: mockTenant.id,
    fullName: "Le Hoang Yen",
    gender: "female",
    dateOfBirth: "1995-12-01",
    phone: "0923456789",
    email: "hoangyen@email.com",
    address: "78 Tran Hung Dao, Q5, TP.HCM",
    status: "active",
    insurance: {
      provider: "",
      policyCode: "",
      expiresAt: null,
      plan: "",
      verifyStatus: "not_verified"
    },
    emergencyContact: {
      name: "",
      relationship: "",
      phone: ""
    },
    medicalBackground: {
      history: {
        chronic: "",
        surgeries: "",
        family: ""
      },
      allergies: {
        drug: "",
        food: "",
        environmental: ""
      }
    },
    medicalNotes: [],
    lastVisit: "2026-04-20",
    totalVisits: 3,
    createdAt: "2026-02-15T08:00:00Z",
    updatedAt: "2026-04-20T11:00:00Z"
  },
  {
    id: "pat-004",
    tenantId: mockTenant.id,
    fullName: "Pham Van Duc",
    gender: "male",
    dateOfBirth: "1978-09-30",
    phone: "0934567890",
    email: "vanduc@email.com",
    address: "12 Hai Ba Trung, Q1, TP.HCM",
    status: "inactive",
    insurance: {
      provider: "BHYT",
      policyCode: "HS-789",
      expiresAt: "2025-12-31",
      plan: "Goi tieu chuan",
      verifyStatus: "expired"
    },
    emergencyContact: {
      name: "Pham Thi Mai",
      relationship: "Vo",
      phone: "0901000444"
    },
    medicalBackground: {
      history: {
        chronic: "",
        surgeries: "",
        family: ""
      },
      allergies: {
        drug: "",
        food: "",
        environmental: ""
      }
    },
    medicalNotes: [
      { id: "note-3", date: "2025-12-15", staffName: "BS. Nguyen Thanh Lan", content: "Benh nhan khong tai kham theo hen." }
    ],
    lastVisit: "2025-12-15",
    totalVisits: 5,
    createdAt: "2025-03-01T08:00:00Z",
    updatedAt: "2025-12-15T08:00:00Z"
  },
  {
    id: "pat-005",
    tenantId: mockTenant.id,
    fullName: "Vo Thi Hoa",
    gender: "female",
    dateOfBirth: "2000-01-20",
    phone: "0945678901",
    email: "thihoa@email.com",
    address: "56 Vo Van Tan, Q3, TP.HCM",
    status: "active",
    insurance: {
      provider: "",
      policyCode: "",
      expiresAt: null,
      plan: "",
      verifyStatus: "not_verified"
    },
    emergencyContact: {
      name: "",
      relationship: "",
      phone: ""
    },
    medicalBackground: {
      history: {
        chronic: "",
        surgeries: "",
        family: ""
      },
      allergies: {
        drug: "",
        food: "",
        environmental: ""
      }
    },
    medicalNotes: [],
    lastVisit: null,
    totalVisits: 0,
    createdAt: "2026-05-17T08:00:00Z",
    updatedAt: "2026-05-17T08:00:00Z"
  }
];

function clone<T>(value: T): T {
  return JSON.parse(JSON.stringify(value)) as T;
}

export function listMockServices(): ClinicService[] {
  return clone(mockServices);
}

export function createMockService(request: UpsertServiceRequest): ClinicService {
  const now = new Date().toISOString();
  const service: ClinicService = {
    id: `svc-${Date.now()}`,
    tenantId: mockTenant.id,
    ...request,
    createdAt: now,
    updatedAt: now
  };
  mockServices = [service, ...mockServices];
  return clone(service);
}

export function updateMockService(serviceId: string, request: UpsertServiceRequest): ClinicService {
  const service = mockServices.find((item) => item.id === serviceId);
  if (!service) {
    throw new Error("Service not found.");
  }

  const updated: ClinicService = {
    ...service,
    ...request,
    updatedAt: new Date().toISOString()
  };
  mockServices = mockServices.map((item) => item.id === serviceId ? updated : item);
  return clone(updated);
}

export function listMockStaff(): StaffMember[] {
  return clone(mockStaff);
}

export function createMockStaff(request: CreateStaffRequest): StaffMember {
  const now = new Date().toISOString();
  const staffMember: StaffMember = {
    id: `staff-${Date.now()}`,
    tenantId: mockTenant.id,
    fullName: request.fullName,
    role: request.role,
    specialization: request.specialization,
    phone: request.phone,
    email: request.email,
    avatarUrl: null,
    status: "active",
    schedule: [],
    assignedServices: [],
    createdAt: now,
    updatedAt: now
  };
  mockStaff.unshift(staffMember);
  return clone(staffMember);
}

export function updateMockStaff(staffId: string, request: UpdateStaffRequest): StaffMember {
  const staffMember = mockStaff.find((item) => item.id === staffId);
  if (!staffMember) {
    throw new Error("Staff member not found.");
  }

  const updated: StaffMember = {
    ...staffMember,
    fullName: request.fullName,
    role: request.role,
    specialization: request.specialization,
    phone: request.phone,
    email: request.email,
    status: request.status,
    updatedAt: new Date().toISOString()
  };
  const staffIndex = mockStaff.findIndex((item) => item.id === staffId);
  mockStaff.splice(staffIndex, 1, updated);
  return clone(updated);
}

export function updateMockStaffSchedule(staffId: string, request: UpdateStaffScheduleRequest): StaffMember {
  const staffMember = mockStaff.find((item) => item.id === staffId);
  if (!staffMember) {
    throw new Error("Staff member not found.");
  }

  const updated: StaffMember = {
    ...staffMember,
    schedule: request.schedule.map((item) => ({ ...item })),
    assignedServices: [...request.assignedServices],
    updatedAt: new Date().toISOString()
  };
  const staffIndex = mockStaff.findIndex((item) => item.id === staffId);
  mockStaff.splice(staffIndex, 1, updated);
  return clone(updated);
}

export function listMockAppointments(query: AppointmentListQuery): Appointment[] {
  if (typeof query === "string" || query.date) {
    const date = typeof query === "string" ? query : query.date;
    return clone(mockAppointments.filter((appointment) => appointment.date === date));
  }

  if (query.from && query.to) {
    return clone(mockAppointments.filter((appointment) => appointment.date >= query.from! && appointment.date <= query.to!));
  }

  return clone(mockAppointments);
}

export function listMockPatients(): Patient[] {
  return clone(mockPatients);
}

export function updateMockPatient(patientId: string, request: UpdatePatientRequest): Patient {
  const patient = mockPatients.find((item) => item.id === patientId);
  if (!patient) {
    throw new Error("Patient not found.");
  }

  const updated: Patient = {
    ...patient,
    fullName: request.fullName,
    gender: request.gender,
    dateOfBirth: request.dateOfBirth,
    phone: request.phone,
    email: request.email,
    address: request.address,
    status: request.status,
    updatedAt: new Date().toISOString()
  };
  const patientIndex = mockPatients.findIndex((item) => item.id === patientId);
  mockPatients.splice(patientIndex, 1, updated);
  return clone(updated);
}

export function updateMockPatientInsurance(patientId: string, request: UpdatePatientInsuranceRequest): Patient {
  const patient = mockPatients.find((item) => item.id === patientId);
  if (!patient) {
    throw new Error("Patient not found.");
  }

  const updated: Patient = {
    ...patient,
    insurance: {
      provider: request.provider,
      policyCode: request.policyCode,
      expiresAt: request.expiresAt,
      plan: request.plan,
      verifyStatus: request.verifyStatus
    },
    updatedAt: new Date().toISOString()
  };
  const patientIndex = mockPatients.findIndex((item) => item.id === patientId);
  mockPatients.splice(patientIndex, 1, updated);
  return clone(updated);
}

export function updateMockPatientEmergencyContact(patientId: string, request: UpdatePatientEmergencyContactRequest): Patient {
  const patient = mockPatients.find((item) => item.id === patientId);
  if (!patient) {
    throw new Error("Patient not found.");
  }

  const updated: Patient = {
    ...patient,
    emergencyContact: {
      name: request.name,
      relationship: request.relationship,
      phone: request.phone
    },
    updatedAt: new Date().toISOString()
  };
  const patientIndex = mockPatients.findIndex((item) => item.id === patientId);
  mockPatients.splice(patientIndex, 1, updated);
  return clone(updated);
}

export function updateMockPatientMedicalBackground(patientId: string, request: UpdatePatientMedicalBackgroundRequest): Patient {
  const patient = mockPatients.find((item) => item.id === patientId);
  if (!patient) {
    throw new Error("Patient not found.");
  }

  const updated: Patient = {
    ...patient,
    medicalBackground: {
      history: { ...request.history },
      allergies: { ...request.allergies }
    },
    updatedAt: new Date().toISOString()
  };
  const patientIndex = mockPatients.findIndex((item) => item.id === patientId);
  mockPatients.splice(patientIndex, 1, updated);
  return clone(updated);
}

export function updateMockAppointmentStatus(appointmentId: string, status: AppointmentStatus): Appointment {
  const appointment = mockAppointments.find((item) => item.id === appointmentId);
  if (!appointment) {
    throw new Error("Appointment not found.");
  }

  appointment.status = status;
  appointment.updatedAt = new Date().toISOString();
  mockAppointments = [...mockAppointments];
  return clone(appointment);
}
