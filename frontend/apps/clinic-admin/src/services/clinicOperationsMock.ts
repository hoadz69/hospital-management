import { mockTenant } from "@clinic-saas/shared-types";
import type {
  AppointmentListQuery,
  Appointment,
  AppointmentStatus,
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
  CreateClinicInvoiceRequest,
  CreateClinicalPrescriptionRequest,
  CreateClinicalRecordAttachmentRequest,
  CreateClinicalRecordRequest,
  CreateStaffRequest,
  DashboardOverviewResponse,
  Patient,
  RequestClinicPaymentRefundRequest,
  SignClinicalRecordRequest,
  TenantSystemSettings,
  UpdateClinicalRecordRequest,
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

let mockServices: ClinicService[] = [
  {
    id: "svc-001",
    tenantId: mockTenant.id,
    name: "Khám tổng quát chuyên sâu",
    category: "general",
    description: "Khám sức khỏe tổng quát định kỳ, đo huyết áp và xét nghiệm cơ bản.",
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
    name: "Nha khoa - Lấy cao răng siêu âm",
    category: "dental",
    description: "Lấy cao răng bằng công nghệ siêu âm êm ái và đánh bóng men răng.",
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
    fullName: "BS. Nguyễn Thành Lan",
    role: "doctor",
    specialization: "Nội tổng quát",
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
    fullName: "BS. Trần Quốc Huy",
    role: "doctor",
    specialization: "Tim mạch",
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
    patientName: "Nguyễn Minh Anh",
    patientPhone: "0901234567",
    serviceId: "svc-001",
    serviceName: "Khám tổng quát chuyên sâu",
    staffId: "staff-001",
    staffName: "BS. Nguyễn Thành Lan",
    date: "2026-05-18",
    startTime: "08:30",
    endTime: "09:00",
    status: "in_progress",
    source: "online",
    notes: "Tái khám định kỳ",
    createdAt: "2026-05-17T10:00:00Z",
    updatedAt: "2026-05-18T08:30:00Z"
  },
  {
    id: "apt-002",
    tenantId: mockTenant.id,
    patientName: "Trần Quốc Bảo",
    patientPhone: "0912345678",
    serviceId: "svc-001",
    serviceName: "Tái khám tim mạch",
    staffId: "staff-002",
    staffName: "BS. Trần Quốc Huy",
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
    fullName: "Nguyễn Minh Anh",
    gender: "female",
    dateOfBirth: "1990-03-15",
    phone: "0901234567",
    email: "minhanh@email.com",
    address: "123 Nguyễn Huệ, Quận 1, TP.HCM",
    status: "active",
    insurance: {
      provider: "BHYT",
      policyCode: "HS-123",
      expiresAt: "2027-12-31",
      plan: "Gói tiêu chuẩn",
      verifyStatus: "verified"
    },
    emergencyContact: {
      name: "Nguyễn Minh Hoàng",
      relationship: "Người thân",
      phone: "0901000222"
    },
    medicalBackground: {
      history: {
        chronic: "Tăng huyết áp nhẹ, theo dõi định kỳ",
        surgeries: "",
        family: "Mẹ đái tháo đường tuýp 2"
      },
      allergies: {
        drug: "Penicillin - cần xác minh trước khi kê toa",
        food: "Hải sản - bệnh nhân tự khai",
        environmental: "Bụi mịn, phấn hoa theo mùa"
      }
    },
    medicalNotes: [
      { id: "note-1", date: "2026-05-18", staffName: "BS. Nguyễn Thành Lan", content: "Khám tổng quát định kỳ, chỉ số bình thường." }
    ],
    lastVisit: "2026-05-18",
    totalVisits: 8,
    createdAt: "2025-06-10T08:00:00Z",
    updatedAt: "2026-05-18T09:00:00Z"
  },
  {
    id: "pat-002",
    tenantId: mockTenant.id,
    fullName: "Trần Quốc Bảo",
    gender: "male",
    dateOfBirth: "1985-07-22",
    phone: "0912345678",
    email: "quocbao@email.com",
    address: "45 Lê Lợi, Quận 3, TP.HCM",
    status: "active",
    insurance: {
      provider: "Bảo hiểm tư nhân",
      policyCode: "VIP-456",
      expiresAt: "2026-10-15",
      plan: "Tim mạch mở rộng",
      verifyStatus: "pending"
    },
    emergencyContact: {
      name: "Trần Gia Bảo",
      relationship: "Liên hệ dự phòng",
      phone: "0901000333"
    },
    medicalBackground: {
      history: {
        chronic: "Tăng huyết áp, rối loạn lipid máu",
        surgeries: "",
        family: "Cha có tiền sử bệnh tim mạch"
      },
      allergies: {
        drug: "",
        food: "",
        environmental: ""
      }
    },
    medicalNotes: [
      { id: "note-2", date: "2026-05-10", staffName: "BS. Trần Quốc Huy", content: "Tái khám tim mạch, huyết áp ổn định." }
    ],
    lastVisit: "2026-05-10",
    totalVisits: 12,
    createdAt: "2024-11-01T08:00:00Z",
    updatedAt: "2026-05-10T10:00:00Z"
  },
  {
    id: "pat-003",
    tenantId: mockTenant.id,
    fullName: "Lê Hoàng Yến",
    gender: "female",
    dateOfBirth: "1995-12-01",
    phone: "0923456789",
    email: "hoangyen@email.com",
    address: "78 Trần Hưng Đạo, Quận 5, TP.HCM",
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
    fullName: "Phạm Văn Đức",
    gender: "male",
    dateOfBirth: "1978-09-30",
    phone: "0934567890",
    email: "vanduc@email.com",
    address: "12 Hai Bà Trưng, Quận 1, TP.HCM",
    status: "inactive",
    insurance: {
      provider: "BHYT",
      policyCode: "HS-789",
      expiresAt: "2025-12-31",
      plan: "Gói tiêu chuẩn",
      verifyStatus: "expired"
    },
    emergencyContact: {
      name: "Phạm Thị Mai",
      relationship: "Vợ",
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
      { id: "note-3", date: "2025-12-15", staffName: "BS. Nguyễn Thành Lan", content: "Bệnh nhân chưa tái khám theo hẹn." }
    ],
    lastVisit: "2025-12-15",
    totalVisits: 5,
    createdAt: "2025-03-01T08:00:00Z",
    updatedAt: "2025-12-15T08:00:00Z"
  },
  {
    id: "pat-005",
    tenantId: mockTenant.id,
    fullName: "Võ Thị Hoa",
    gender: "female",
    dateOfBirth: "2000-01-20",
    phone: "0945678901",
    email: "thihoa@email.com",
    address: "56 Võ Văn Tần, Quận 3, TP.HCM",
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

const mockClinicalRecords: ClinicalRecordDetail[] = [
  {
    id: "rec-001",
    tenantId: mockTenant.id,
    patientId: "pat-001",
    patientName: "Nguyễn Minh Anh",
    visitCode: "VIS-2026-0510",
    visitSummary: "Khám tim mạch tổng quát · 10/05/2026 14:30 · BS. Nguyễn Thành Lan",
    doctorName: "BS. Nguyễn Thành Lan",
    visitDate: "2026-05-10T14:30:00Z",
    status: "signed",
    assessmentText:
      "Tăng huyết áp giai đoạn 1 (BP 140-150/90-95). Không có dấu hiệu tổn thương cơ quan đích. ECG bình thường, EF 60% siêu âm. Risk stratification: thấp-trung bình.",
    planText:
      "Khởi đầu Amlodipine 5mg 1v/ngày sáng. Khuyến nghị giảm muối < 5g/ngày, tập thể dục 30p x 5 lần/tuần. Tái khám 4 tuần để đánh giá đáp ứng.",
    subjectiveText:
      "Bệnh nhân ghi nhận đau đầu nhẹ vào buổi sáng, thỉnh thoảng hồi hộp khi làm việc căng thẳng. Không đau ngực, không khó thở khi gắng sức nhẹ.",
    objectiveText:
      "Mạch 78 lần/phút, huyết áp 145/92 mmHg sau nghỉ 5 phút. Tim đều, phổi thông khí rõ. ECG không ghi nhận ST-T bất thường, siêu âm tim EF 60%.",
    signedBy: "BS. Nguyễn Thành Lan",
    signedAtUtc: "2026-05-10T15:10:00Z",
    createdAtUtc: "2026-05-10T14:30:00Z",
    updatedAtUtc: "2026-05-10T15:10:00Z",
    prescriptions: [
      {
        id: "rx-001",
        tenantId: mockTenant.id,
        clinicalRecordId: "rec-001",
        patientId: "pat-001",
        prescribedBy: "BS. Nguyễn Thành Lan",
        diagnosis: "Tăng huyết áp giai đoạn 1 (I10)",
        items: [
          {
            medicationName: "Amlodipine 5mg",
            dosage: "1 viên",
            frequency: "1 lần/ngày (sáng)",
            durationDays: 28,
            instructions: "Uống sau ăn sáng, theo dõi huyết áp tại nhà mỗi ngày."
          }
        ],
        notes: "Tái khám sau 4 tuần hoặc khi huyết áp > 160/100 mmHg.",
        status: "active",
        createdAtUtc: "2026-05-10T15:05:00Z",
        updatedAtUtc: "2026-05-10T15:05:00Z"
      }
    ],
    attachments: [
      {
        id: "att-001",
        tenantId: mockTenant.id,
        clinicalRecordId: "rec-001",
        fileName: "ECG_2026-05-10.pdf",
        contentType: "application/pdf",
        fileSizeBytes: 245760,
        storageKey: "tenants/demo/records/rec-001/ECG_2026-05-10.pdf",
        category: "cardiology",
        uploadedBy: "BS. Nguyễn Thành Lan",
        createdAtUtc: "2026-05-10T14:55:00Z"
      },
      {
        id: "att-002",
        tenantId: mockTenant.id,
        clinicalRecordId: "rec-001",
        fileName: "Echo_2026-05-10.jpg",
        contentType: "image/jpeg",
        fileSizeBytes: 512000,
        storageKey: "tenants/demo/records/rec-001/Echo_2026-05-10.jpg",
        category: "imaging",
        uploadedBy: "KTV. Trần Minh",
        createdAtUtc: "2026-05-10T15:00:00Z"
      }
    ],
    source: "mock"
  },
  {
    id: "rec-002",
    tenantId: mockTenant.id,
    patientId: "pat-002",
    patientName: "Trần Quốc Bảo",
    visitCode: "VIS-2026-0518",
    visitSummary: "Tái khám rối loạn lipid máu · 18/05/2026 09:30 · BS. Trần Quốc Huy",
    doctorName: "BS. Trần Quốc Huy",
    visitDate: "2026-05-18T09:30:00Z",
    status: "draft",
    assessmentText: "Rối loạn lipid máu hỗn hợp đang điều trị duy trì. Dung nạp Statin tốt.",
    planText: "Tiếp tục Atorvastatin 10mg tối, xét nghiệm lại bộ lipid máu sau 8 tuần.",
    subjectiveText: "Không đau cơ, không mệt mỏi bất thường.",
    objectiveText: "HA 128/80 mmHg, mạch 74 l/p, BMI 24.1.",
    signedBy: null,
    signedAtUtc: null,
    createdAtUtc: "2026-05-18T09:30:00Z",
    updatedAtUtc: "2026-05-18T09:30:00Z",
    prescriptions: [],
    attachments: [],
    source: "mock"
  }
];

export function listMockClinicalRecords(query?: ClinicalRecordListQuery): ClinicalRecordSummary[] {
  const filtered = query?.patientId
    ? mockClinicalRecords.filter((record) => record.patientId === query.patientId)
    : mockClinicalRecords;
  const limited = typeof query?.limit === "number" && query.limit > 0 ? filtered.slice(0, query.limit) : filtered;
  return clone(
    limited.map(({ prescriptions: _p, attachments: _a, source: _s, ...summary }) => summary)
  );
}

export function getMockClinicalRecord(recordId: string): ClinicalRecordDetail {
  const found = mockClinicalRecords.find((item) => item.id === recordId);
  if (!found) {
    throw new Error("Không tìm thấy hồ sơ khám trong dữ liệu mẫu offline.");
  }
  return clone(found);
}

export function createMockClinicalRecord(request: CreateClinicalRecordRequest): ClinicalRecordDetail {
  const patient = mockPatients.find((item) => item.id === request.patientId);
  const now = new Date().toISOString();
  const created: ClinicalRecordDetail = {
    id: `rec-${Date.now()}`,
    tenantId: mockTenant.id,
    patientId: request.patientId,
    patientName: patient?.fullName ?? "Bệnh nhân",
    visitCode: request.visitCode?.trim() || `VIS-${Date.now().toString().slice(-6)}`,
    visitSummary: request.visitSummary,
    doctorName: request.doctorName,
    visitDate: request.visitDate ?? now,
    status: request.status ?? "draft",
    assessmentText: request.assessmentText ?? "",
    planText: request.planText ?? "",
    subjectiveText: request.subjectiveText ?? "",
    objectiveText: request.objectiveText ?? "",
    signedBy: null,
    signedAtUtc: null,
    createdAtUtc: now,
    updatedAtUtc: now,
    prescriptions: [],
    attachments: [],
    source: "mock"
  };
  mockClinicalRecords.unshift(created);
  return clone(created);
}

export function updateMockClinicalRecord(recordId: string, request: UpdateClinicalRecordRequest): ClinicalRecordDetail {
  const index = mockClinicalRecords.findIndex((item) => item.id === recordId);
  if (index < 0) {
    throw new Error("Không tìm thấy hồ sơ khám trong dữ liệu mẫu offline.");
  }
  const existing = mockClinicalRecords[index];
  if (existing.status === "signed" && !request.isAmendment) {
    throw new Error("Hồ sơ đã ký không thể chỉnh sửa trực tiếp; cần mở chế độ Amendment kèm lý do.");
  }
  const updated: ClinicalRecordDetail = {
    ...existing,
    visitSummary: request.visitSummary,
    doctorName: request.doctorName,
    visitDate: request.visitDate ?? existing.visitDate,
    assessmentText: request.assessmentText,
    planText: request.planText,
    subjectiveText: request.subjectiveText,
    objectiveText: request.objectiveText,
    status: existing.status === "signed" || existing.status === "amended" ? "amended" : existing.status,
    updatedAtUtc: new Date().toISOString()
  };
  mockClinicalRecords.splice(index, 1, updated);
  return clone(updated);
}

export function signMockClinicalRecord(recordId: string, request: SignClinicalRecordRequest): ClinicalRecordDetail {
  const index = mockClinicalRecords.findIndex((item) => item.id === recordId);
  if (index < 0) {
    throw new Error("Không tìm thấy hồ sơ khám trong dữ liệu mẫu offline.");
  }
  const existing = mockClinicalRecords[index];
  const now = new Date().toISOString();
  const updated: ClinicalRecordDetail = {
    ...existing,
    status: "signed",
    signedBy: request.signedBy?.trim() || existing.doctorName || "Clinic Admin",
    signedAtUtc: now,
    updatedAtUtc: now
  };
  mockClinicalRecords.splice(index, 1, updated);
  return clone(updated);
}

export function createMockClinicalPrescription(
  recordId: string,
  request: CreateClinicalPrescriptionRequest
): ClinicalPrescription {
  const record = mockClinicalRecords.find((item) => item.id === recordId);
  if (!record) {
    throw new Error("Không tìm thấy hồ sơ khám trong dữ liệu mẫu offline.");
  }
  const now = new Date().toISOString();
  const created: ClinicalPrescription = {
    id: `rx-${Date.now()}`,
    tenantId: mockTenant.id,
    clinicalRecordId: recordId,
    patientId: record.patientId,
    prescribedBy: request.prescribedBy,
    diagnosis: request.diagnosis,
    items: clone(request.items),
    notes: request.notes ?? "",
    status: request.status ?? "active",
    createdAtUtc: now,
    updatedAtUtc: now
  };
  record.prescriptions.unshift(created);
  return clone(created);
}

export function createMockClinicalRecordAttachment(
  recordId: string,
  request: CreateClinicalRecordAttachmentRequest
): ClinicalRecordAttachment {
  const record = mockClinicalRecords.find((item) => item.id === recordId);
  if (!record) {
    throw new Error("Không tìm thấy hồ sơ khám trong dữ liệu mẫu offline.");
  }
  const created: ClinicalRecordAttachment = {
    id: `att-${Date.now()}`,
    tenantId: mockTenant.id,
    clinicalRecordId: recordId,
    fileName: request.fileName,
    contentType: request.contentType,
    fileSizeBytes: request.fileSizeBytes,
    storageKey: request.storageKey,
    category: request.category ?? "diagnostic",
    uploadedBy: request.uploadedBy,
    createdAtUtc: new Date().toISOString()
  };
  record.attachments.unshift(created);
  return clone(created);
}

const mockClinicInvoices: ClinicInvoice[] = [
  {
    id: "inv-001",
    tenantId: mockTenant.id,
    invoiceNumber: "INV-2026-0584",
    patientId: "pat-001",
    patientName: "Nguyen Minh Anh",
    appointmentId: "apt-001",
    issuedDate: "2026-05-10",
    dueDate: "2026-05-17",
    subtotalVnd: 150000,
    discountVnd: 0,
    totalVnd: 150000,
    paidVnd: 150000,
    status: "paid",
    lineItems: [{ description: "Khám tim mạch tổng quát", quantity: 1, unitPriceVnd: 150000, lineTotalVnd: 150000 }],
    notes: "Đã thanh toán qua VNPay",
    createdAtUtc: "2026-05-10T09:00:00Z",
    updatedAtUtc: "2026-05-10T09:12:00Z",
    source: "mock"
  },
  {
    id: "inv-002",
    tenantId: mockTenant.id,
    invoiceNumber: "INV-2026-0583",
    patientId: "pat-002",
    patientName: "Tran Quoc Bao",
    appointmentId: "apt-002",
    issuedDate: "2026-05-10",
    dueDate: "2026-05-17",
    subtotalVnd: 750000,
    discountVnd: 0,
    totalVnd: 750000,
    paidVnd: 0,
    status: "pending",
    lineItems: [
      { description: "Khám chuyên khoa tim mạch", quantity: 1, unitPriceVnd: 450000, lineTotalVnd: 450000 },
      { description: "Điện tâm đồ (ECG)", quantity: 1, unitPriceVnd: 300000, lineTotalVnd: 300000 }
    ],
    notes: "Chờ thu tại quầy",
    createdAtUtc: "2026-05-10T10:15:00Z",
    updatedAtUtc: "2026-05-10T10:15:00Z",
    source: "mock"
  },
  {
    id: "inv-003",
    tenantId: mockTenant.id,
    invoiceNumber: "INV-2026-0582",
    patientId: "pat-003",
    patientName: "Le Hoang Yen",
    appointmentId: null,
    issuedDate: "2026-05-09",
    dueDate: "2026-05-16",
    subtotalVnd: 500000,
    discountVnd: 50000,
    totalVnd: 450000,
    paidVnd: 450000,
    status: "paid",
    lineItems: [{ description: "Tư vấn dinh dưỡng", quantity: 1, unitPriceVnd: 500000, lineTotalVnd: 500000 }],
    notes: "Áp dụng ưu đãi thành viên",
    createdAtUtc: "2026-05-09T11:00:00Z",
    updatedAtUtc: "2026-05-09T11:20:00Z",
    source: "mock"
  }
];

const mockClinicPayments: ClinicPayment[] = [
  {
    id: "pay-001",
    tenantId: mockTenant.id,
    paymentNumber: "PAY-2026-019",
    invoiceId: "inv-001",
    invoiceNumber: "INV-2026-0584",
    patientName: "Nguyen Minh Anh",
    method: "VNPay",
    amountVnd: 150000,
    status: "matched",
    collectedAtUtc: "2026-05-10T09:12:00Z",
    referenceCode: "VNP-998812",
    note: "Khớp hóa đơn khám tim mạch.",
    refundReason: null,
    createdAtUtc: "2026-05-10T09:12:00Z",
    updatedAtUtc: "2026-05-10T09:12:00Z",
    source: "mock"
  },
  {
    id: "pay-002",
    tenantId: mockTenant.id,
    paymentNumber: "PAY-2026-017",
    invoiceId: "inv-003",
    invoiceNumber: "INV-2026-0582",
    patientName: "Le Hoang Yen",
    method: "Insurance",
    amountVnd: 450000,
    status: "matched",
    collectedAtUtc: "2026-05-09T11:20:00Z",
    referenceCode: "INS-44120",
    note: "Đối soát bảo hiểm.",
    refundReason: null,
    createdAtUtc: "2026-05-09T11:20:00Z",
    updatedAtUtc: "2026-05-09T11:20:00Z",
    source: "mock"
  }
];

export function listMockClinicInvoices(query?: ClinicInvoiceListQuery): ClinicInvoice[] {
  let rows = mockClinicInvoices;
  if (query?.status && query.status !== "all") {
    rows = rows.filter((item) => item.status === query.status);
  }
  if (query?.search && query.search.trim() !== "") {
    const keyword = query.search.trim().toLowerCase();
    rows = rows.filter(
      (item) =>
        item.invoiceNumber.toLowerCase().includes(keyword) ||
        item.patientName.toLowerCase().includes(keyword)
    );
  }
  return clone(rows);
}

export function getMockClinicInvoice(invoiceId: string): ClinicInvoice {
  const found = mockClinicInvoices.find((item) => item.id === invoiceId);
  if (!found) {
    throw new Error("Không tìm thấy hóa đơn trong dữ liệu mẫu offline.");
  }
  return clone(found);
}

export function createMockClinicInvoice(request: CreateClinicInvoiceRequest): ClinicInvoice {
  const now = new Date().toISOString();
  const lineItems = request.lineItems.map((item) => ({
    ...item,
    lineTotalVnd: item.lineTotalVnd || item.quantity * item.unitPriceVnd
  }));
  const subtotalVnd = lineItems.reduce((sum, item) => sum + item.lineTotalVnd, 0);
  const discountVnd = Math.max(0, request.discountVnd || 0);
  const totalVnd = Math.max(0, subtotalVnd - discountVnd);
  const created: ClinicInvoice = {
    id: `inv-${Date.now()}`,
    tenantId: mockTenant.id,
    invoiceNumber: request.invoiceNumber?.trim() || `INV-2026-${Date.now().toString().slice(-4)}`,
    patientId: request.patientId ?? null,
    patientName: request.patientName,
    appointmentId: request.appointmentId ?? null,
    issuedDate: request.issuedDate ?? now.slice(0, 10),
    dueDate: request.dueDate ?? null,
    subtotalVnd,
    discountVnd,
    totalVnd,
    paidVnd: 0,
    status: "pending",
    lineItems,
    notes: request.notes ?? "",
    createdAtUtc: now,
    updatedAtUtc: now,
    source: "mock"
  };
  mockClinicInvoices.unshift(created);
  return clone(created);
}

export function listMockClinicPayments(query?: ClinicPaymentListQuery): ClinicPayment[] {
  let rows = mockClinicPayments;
  if (query?.status && query.status !== "all") {
    rows = rows.filter((item) => item.status === query.status);
  }
  return clone(rows);
}

export function collectMockClinicPayment(
  invoiceId: string,
  request: CollectClinicPaymentRequest
): ClinicPaymentSettlementResponse {
  const invoice = mockClinicInvoices.find((item) => item.id === invoiceId);
  if (!invoice) {
    throw new Error("Không tìm thấy hóa đơn trong dữ liệu mẫu offline.");
  }
  const now = new Date().toISOString();
  const payment: ClinicPayment = {
    id: `pay-${Date.now()}`,
    tenantId: mockTenant.id,
    paymentNumber: request.paymentNumber?.trim() || `PAY-2026-${Date.now().toString().slice(-4)}`,
    invoiceId: invoice.id,
    invoiceNumber: invoice.invoiceNumber,
    patientName: invoice.patientName,
    method: request.method,
    amountVnd: request.amountVnd,
    status: "matched",
    collectedAtUtc: now,
    referenceCode: request.referenceCode ?? null,
    note: request.note ?? "",
    refundReason: null,
    createdAtUtc: now,
    updatedAtUtc: now,
    source: "mock"
  };
  mockClinicPayments.unshift(payment);
  invoice.paidVnd += request.amountVnd;
  invoice.status = invoice.paidVnd >= invoice.totalVnd ? "paid" : "partially_paid";
  invoice.updatedAtUtc = now;
  return clone({
    payment,
    invoiceId: invoice.id,
    paidVnd: invoice.paidVnd,
    totalVnd: invoice.totalVnd,
    invoiceStatus: invoice.status,
    source: "mock"
  });
}

export function requestMockClinicPaymentRefund(
  paymentId: string,
  request: RequestClinicPaymentRefundRequest
): ClinicPayment {
  const payment = mockClinicPayments.find((item) => item.id === paymentId);
  if (!payment) {
    throw new Error("Không tìm thấy giao dịch thanh toán.");
  }
  payment.status = "refund_requested";
  payment.refundReason = request.reason;
  payment.updatedAtUtc = new Date().toISOString();
  return clone(payment);
}

export function completeMockClinicPaymentRefund(
  paymentId: string,
  request?: CompleteClinicPaymentRefundRequest
): ClinicPaymentSettlementResponse {
  const payment = mockClinicPayments.find((item) => item.id === paymentId);
  if (!payment) {
    throw new Error("Không tìm thấy giao dịch thanh toán.");
  }
  const invoice = mockClinicInvoices.find((item) => item.id === payment.invoiceId);
  const now = new Date().toISOString();
  payment.status = "refunded";
  if (request?.note) {
    payment.note = request.note;
  }
  payment.updatedAtUtc = now;
  if (invoice) {
    const activePaid = mockClinicPayments
      .filter((item) => item.invoiceId === invoice.id && (item.status === "matched" || item.status === "pending"))
      .reduce((sum, item) => sum + item.amountVnd, 0);
    invoice.paidVnd = activePaid;
    invoice.status = activePaid === 0 ? "refunded" : activePaid < invoice.totalVnd ? "partially_paid" : "paid";
    invoice.updatedAtUtc = now;
  }
  return clone({
    payment,
    invoiceId: payment.invoiceId,
    paidVnd: invoice?.paidVnd ?? 0,
    totalVnd: invoice?.totalVnd ?? 0,
    invoiceStatus: invoice?.status ?? "refunded",
    source: "mock"
  });
}

export function getMockClinicBillingRevenue(range: ClinicRevenueRange = "30d"): ClinicRevenueSummaryResponse {
  const totalRevenueVnd = mockClinicInvoices.reduce((sum, item) => sum + item.totalVnd, 0);
  const collectedVnd = mockClinicPayments
    .filter((item) => item.status === "matched" || item.status === "pending")
    .reduce((sum, item) => sum + item.amountVnd, 0);
  const refundedVnd = mockClinicPayments
    .filter((item) => item.status === "refunded")
    .reduce((sum, item) => sum + item.amountVnd, 0);
  const outstandingVnd = Math.max(0, totalRevenueVnd - collectedVnd);
  const barCounts = range === "7d" ? 7 : range === "12m" ? 12 : range === "90d" ? 12 : 14;
  const bars = Array.from({ length: barCounts }, (_, index) => ({
    bucketKey: `${range}-${index + 1}`,
    label: `#${index + 1}`,
    revenueVnd: Math.round((collectedVnd / Math.max(1, barCounts)) * (0.65 + ((index % 5) * 0.15))),
    invoiceCount: 1,
    paymentCount: 1
  }));

  return {
    tenantId: mockTenant.id,
    range,
    totalRevenueVnd,
    collectedVnd,
    outstandingVnd,
    refundedVnd,
    invoiceCount: mockClinicInvoices.length,
    paidInvoiceCount: mockClinicInvoices.filter((item) => item.status === "paid").length,
    bars,
    source: "mock"
  };
}

export function getMockDashboardOverview(): DashboardOverviewResponse {
  const now = new Date().toISOString();
  return {
    tenantId: mockTenant.id,
    date: now.slice(0, 10),
    kpis: {
      todayAppointments: 47,
      pendingAppointments: 12,
      revenueTodayVnd: 32400000,
      noShowRatePercent: 3.2,
      newPatientsThisWeek: 8,
      activeDoctors: 14,
      totalDoctors: 18
    },
    timelineSlots: [
      {
        appointmentId: "apt-001",
        time: "08:00",
        endTime: "08:30",
        patientName: "Nguyen Minh Anh",
        doctorName: "BS. Nguyen Thanh Lan",
        serviceName: "Khám tim mạch",
        status: "confirmed",
        tone: "confirmed",
        summary: "BS. Nguyen Thanh Lan · Khám tim mạch · confirmed"
      },
      {
        appointmentId: "apt-002",
        time: "09:00",
        endTime: "09:30",
        patientName: "Tran Quoc Bao",
        doctorName: "BS. Tran Quoc Huy",
        serviceName: "Tái khám",
        status: "in_progress",
        tone: "checkedIn",
        summary: "BS. Tran Quoc Huy · Tái khám · checked-in"
      }
    ],
    recentPatients: mockPatients.slice(0, 6).map((patient) => ({
      patientId: patient.id,
      fullName: patient.fullName,
      phone: patient.phone,
      registeredDate: patient.createdAt.slice(0, 10),
      createdAtUtc: patient.createdAt
    })),
    source: "mock",
    generatedAtUtc: now
  };
}

let mockSystemSettingsState: TenantSystemSettings = {
  tenantId: mockTenant.id,
  clinicInfo: {
    clinicName: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    taxCode: "0314123456",
    licenseNumber: "SYT-HCM-2026-001",
    address: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    hotline: "1900 8668",
    contactEmail: "lienhe@thucphamthuytrang.site"
  },
  workingHours: [
    { id: "weekday", label: "Thứ 2 - Thứ 6", hours: "07:00 - 20:00", enabled: true },
    { id: "saturday", label: "Thứ 7", hours: "07:00 - 17:00", enabled: true },
    { id: "sunday", label: "Chủ nhật", hours: "08:00 - 12:00", enabled: true },
    { id: "emergency", label: "Cấp cứu", hours: "24/7", enabled: true }
  ],
  holidayCalendar: [
    { id: "tet", label: "Tết Nguyên đán", dateRange: "08/02 - 14/02", staffing: "Luân phiên theo khoa", enabled: true },
    { id: "liberation-day", label: "30/04 - 01/05", dateRange: "30/04 - 01/05", staffing: "Trực cấp cứu", enabled: true },
    { id: "national-day", label: "Quốc khánh", dateRange: "02/09", staffing: "Nghỉ khám thường", enabled: false }
  ],
  integrations: [
    { id: "zalo-oa", label: "Zalo Official Account", channel: "Zalo OA", helper: "Bật/tắt kênh thông báo Zalo OA (không lưu secret).", enabled: false },
    { id: "sms-gateway", label: "SMS gateway", channel: "SMS", helper: "Bật/tắt kênh SMS nhắc lịch (credential cấu hình ở server vault).", enabled: false },
    { id: "email-delivery", label: "Transactional email", channel: "Email", helper: "Bật/tắt email xác nhận lịch hẹn.", enabled: true }
  ],
  paymentProviders: [
    { id: "vnpay", label: "VNPay", provider: "VNPay", helper: "Bật/tắt cổng VNPay (không lưu merchant secret).", enabled: false },
    { id: "momo", label: "MoMo Business", provider: "MoMo", helper: "Bật/tắt ví MoMo.", enabled: false },
    { id: "bank-transfer", label: "Chuyển khoản / VietQR", provider: "Bank", helper: "Thu ngân xác nhận chuyển khoản thủ công hoặc VietQR.", enabled: true }
  ],
  analyticsTracker: {
    gaMeasurementId: "G-CLINICOS01",
    fbPixelId: "",
    consentBannerEnabled: true,
    anonymizeIp: true,
    publishValidationRequired: false
  },
  securityPolicies: [
    { id: "require-2fa", label: "Bắt buộc xác thực 2 bước (2FA) cho Quản trị viên phòng khám", description: "Yêu cầu xác thực 2 bước cho tài khoản quản trị.", enabled: false },
    { id: "remember-device", label: "Ghi nhớ thiết bị tin cậy", description: "Cho phép giữ phiên đăng nhập trên thiết bị đã xác minh.", enabled: true },
    { id: "recovery-code-review", label: "Rà soát mã khôi phục định kỳ", description: "Nhắc quản trị viên kiểm tra mã khôi phục mỗi quý.", enabled: true }
  ],
  auditReason: "Khởi tạo cấu hình mặc định",
  updatedBy: "clinic-admin",
  updatedAtUtc: "2026-05-18T08:00:00Z",
  source: "mock"
};

export function getMockSystemSettings(): TenantSystemSettings {
  return clone(mockSystemSettingsState);
}

export function updateMockSystemSettings(request: UpsertTenantSystemSettingsRequest): TenantSystemSettings {
  mockSystemSettingsState = {
    tenantId: mockTenant.id,
    clinicInfo: clone(request.clinicInfo),
    workingHours: clone(request.workingHours),
    holidayCalendar: clone(request.holidayCalendar),
    integrations: clone(request.integrations),
    paymentProviders: clone(request.paymentProviders),
    analyticsTracker: clone(request.analyticsTracker),
    securityPolicies: clone(request.securityPolicies),
    auditReason: request.auditReason,
    updatedBy: request.updatedBy ?? "clinic-admin",
    updatedAtUtc: new Date().toISOString(),
    source: "mock"
  };
  return clone(mockSystemSettingsState);
}
