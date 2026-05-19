import type { Appointment, ClinicService, Patient, StaffMember, UpsertServiceRequest } from "@clinic-saas/shared-types";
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
  const patients = await client.listPatients();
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

  services.items[0] satisfies ClinicService | undefined;
  staff.items[0] satisfies StaffMember | undefined;
  appointments.items[0]?.status satisfies Appointment["status"] | undefined;
  patients.items[0] satisfies Patient | undefined;
  createdService satisfies ClinicService;
  updatedService satisfies ClinicService;
  services.source satisfies "api" | "mock";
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
