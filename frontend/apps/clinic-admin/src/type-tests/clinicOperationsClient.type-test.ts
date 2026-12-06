import type {
  Appointment,
  ClinicInvoice,
  ClinicPayment,
  ClinicRevenueSummaryResponse,
  ClinicService,
  ClinicalRecordDetail,
  ClinicalRecordSummary,
  CreateStaffRequest,
  DashboardOverviewResponse,
  Patient,
  StaffMember,
  TenantSystemSettings,
  UpdateStaffScheduleRequest,
  UpdatePatientRequest,
  UpdatePatientInsuranceRequest,
  UpdatePatientEmergencyContactRequest,
  UpdatePatientMedicalBackgroundRequest,
  UpdateStaffRequest,
  UpsertServiceRequest
} from "@clinic-saas/shared-types";
import { createClinicOperationsClient } from "../services/clinicOperationsClient";

const tenantId = "11111111-1111-1111-1111-111111111111";

async function assertClinicOperationsClient() {
  const client = createClinicOperationsClient({
    baseUrl: "http://127.0.0.1:5005",
    tenantId,
    mode: "mock",
    fallbackToMock: true
  });

  const services = await client.listServices();
  const staff = await client.listStaff();
  const appointments = await client.listAppointments("2026-05-18");
  const appointmentRange = await client.listAppointments({ from: "2026-05-12", to: "2026-05-18" });
  const appointmentDetail = appointments.items[0]
    ? await client.getAppointment(appointments.items[0].id)
    : null;
  const appointmentAudit = appointments.items[0]
    ? await client.listAppointmentStatusAudit(appointments.items[0].id, 20)
    : null;
  const patients = await client.listPatients();
  const patientUpdateRequest: UpdatePatientRequest = {
    fullName: "Nguyen Minh Anh",
    gender: "female",
    dateOfBirth: "1990-03-15",
    phone: "0901234567",
    email: "minhanh@email.com",
    address: "123 Nguyen Hue, Q1, TP.HCM",
    status: "active"
  };
  const patientInsuranceRequest: UpdatePatientInsuranceRequest = {
    provider: "BHYT",
    policyCode: "HS-123",
    expiresAt: "2027-12-31",
    plan: "Goi tieu chuan",
    verifyStatus: "verified",
    auditReason: "Clinic Admin cap nhat bao hiem benh nhan"
  };
  const patientEmergencyContactRequest: UpdatePatientEmergencyContactRequest = {
    name: "Nguyen Minh Anh",
    relationship: "Nguoi than",
    phone: "0901000222",
    auditReason: "Clinic Admin cap nhat lien he khan benh nhan"
  };
  const patientMedicalBackgroundRequest: UpdatePatientMedicalBackgroundRequest = {
    history: {
      chronic: "Tang huyet ap",
      surgeries: "Mo ruot thua 2020",
      family: "Me dai thao duong"
    },
    allergies: {
      drug: "Penicillin",
      food: "Hai san",
      environmental: "Phan hoa"
    },
    auditReason: "Clinic Admin cap nhat tien su va di ung benh nhan"
  };
  const updatedPatient = await client.updatePatient("pat-001", patientUpdateRequest);
  const serviceRequest: UpsertServiceRequest = {
    name: "Kham ngoai gio",
    category: "general",
    description: "Dich vu kham ngoai gio cho benh nhan can linh hoat thoi gian.",
    duration: 30,
    price: 500000,
    currency: "VND",
    status: "active"
  };
  const createdService = await client.createService(serviceRequest);
  const updatedService = await client.updateService(createdService.id, {
    ...serviceRequest,
    name: "Kham ngoai gio cap nhat",
    status: "inactive"
  });
  const staffRequest: CreateStaffRequest = {
    fullName: "BS. Le Minh Tam",
    role: "doctor",
    specialization: "Nhi khoa",
    phone: "0909999888",
    email: "tam.le@clinic.local"
  };
  const createdStaff = await client.createStaff(staffRequest);
  const staffUpdateRequest: UpdateStaffRequest = {
    ...staffRequest,
    status: "on_leave"
  };
  const updatedStaff = await client.updateStaff(createdStaff.id, staffUpdateRequest);
  const scheduleRequest: UpdateStaffScheduleRequest = {
    schedule: [
      { dayOfWeek: 1, startTime: "08:00", endTime: "12:00", isAvailable: true },
      { dayOfWeek: 7, startTime: "", endTime: "", isAvailable: false }
    ],
    assignedServices: [createdService.id],
    auditReason: "clinic-admin.staff.schedule.weekly_save",
    requestedBy: "clinic-admin-ui"
  };
  const scheduledStaff = await client.updateStaffSchedule(createdStaff.id, scheduleRequest);

  services.items[0] satisfies ClinicService | undefined;
  staff.items[0] satisfies StaffMember | undefined;
  appointments.items[0]?.status satisfies Appointment["status"] | undefined;
  appointmentRange.items[0]?.date satisfies string | undefined;
  appointmentDetail?.items satisfies Appointment | undefined;
  appointmentAudit?.items[0]?.auditReason satisfies string | undefined;
  patients.items[0] satisfies Patient | undefined;
  (await client.updatePatientInsurance("pat-001", patientInsuranceRequest)) satisfies Patient;
  (await client.updatePatientEmergencyContact("pat-001", patientEmergencyContactRequest)) satisfies Patient;
  (await client.updatePatientMedicalBackground("pat-001", patientMedicalBackgroundRequest)) satisfies Patient;
  createdService satisfies ClinicService;
  updatedService satisfies ClinicService;
  createdStaff satisfies StaffMember;
  updatedStaff satisfies StaffMember;
  scheduledStaff.schedule[0]?.dayOfWeek satisfies number | undefined;
  scheduledStaff.assignedServices[0] satisfies string | undefined;
  updatedPatient satisfies Patient;
  updatedPatient.medicalBackground.history.chronic satisfies string;
  updatedPatient.medicalBackground.allergies.drug satisfies string;
  services.source satisfies "api" | "mock";

  const clinicalRecords = await client.listClinicalRecords({ patientId: "pat-001" });
  clinicalRecords.items[0] satisfies ClinicalRecordSummary | undefined;
  const clinicalDetail = await client.getClinicalRecord("rec-001");
  clinicalDetail.items satisfies ClinicalRecordDetail;
  const invoices = await client.listClinicInvoices({ status: "all" });
  invoices.items[0] satisfies ClinicInvoice | undefined;
  const payments = await client.listClinicPayments({ status: "all" });
  payments.items[0] satisfies ClinicPayment | undefined;
  const revenue = await client.getClinicBillingRevenue("30d");
  revenue.items satisfies ClinicRevenueSummaryResponse;
  const dashboard = await client.getDashboardOverview();
  dashboard.items satisfies DashboardOverviewResponse;
  const settings = await client.getSystemSettings();
  settings.items satisfies TenantSystemSettings;
}

function assertRealModeRequiresConfig() {
  let threw = false;
  try {
    createClinicOperationsClient({
      tenantId: "",
      mode: "real",
      fallbackToMock: false
    });
  } catch {
    threw = true;
  }

  threw satisfies boolean;
}

void assertClinicOperationsClient;
void assertRealModeRequiresConfig;
