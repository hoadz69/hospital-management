import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  bookingStepDefinitions,
  buildBookingSummaryRows,
  formatBookingPrice,
  maskBookingPhone,
  toBookingDoctorCards,
  toBookingSpecialtyCards,
  type BookingDoctorCard,
  type BookingSpecialtyCard,
  type BookingSummaryRow
} from "../components/publicBookingV3Model";

const service = {
  id: "svc-dental",
  tenantId: "tenant-test",
  name: "Kham tong quat nha khoa",
  category: "dental",
  description: "Kham va tu van tong quat",
  duration: 45,
  price: 350000,
  currency: "VND",
  status: "active",
  createdAt: "2026-05-20T00:00:00.000Z",
  updatedAt: "2026-05-20T00:00:00.000Z"
} satisfies ClinicService;

const doctor = {
  id: "staff-linh",
  tenantId: "tenant-test",
  fullName: "BS. Nguyen Hoang Linh",
  role: "doctor",
  specialization: "Nha khoa",
  phone: "0901234567",
  email: "linh@example.test",
  avatarUrl: null,
  schedule: [{ dayOfWeek: 2, startTime: "08:00", endTime: "17:00", isAvailable: true }],
  assignedServices: ["svc-dental"],
  status: "active",
  createdAt: "2026-05-20T00:00:00.000Z",
  updatedAt: "2026-05-20T00:00:00.000Z"
} satisfies StaffMember;

const stepCount: 5 = bookingStepDefinitions.length;
const specialtyCards: BookingSpecialtyCard[] = toBookingSpecialtyCards([service]);
const doctorCards: BookingDoctorCard[] = toBookingDoctorCards([doctor]);
const summaryRows: BookingSummaryRow[] = buildBookingSummaryRows({
  service,
  doctor,
  selectedDate: "2026-05-20",
  selectedTime: "14:30",
  patientName: "Nguyen Mai Lan",
  patientPhone: "0901234567",
  usesInsurance: false
});
const maskedPhone: string = maskBookingPhone("0901234567");
const price: string = formatBookingPrice(service.price, service.currency);

void stepCount;
void specialtyCards;
void doctorCards;
void summaryRows;
void maskedPhone;
void price;
