import type { StaffMember, UpdateStaffScheduleRequest } from "@clinic-saas/shared-types";
import {
  buildStaffServiceAssignmentRequest,
  getDoctorAssignmentOptions
} from "../components/servicesPricingEditorModel";

const doctor: StaffMember = {
  id: "staff-001",
  tenantId: "tenant-001",
  fullName: "BS. Le Minh Tam",
  role: "doctor",
  specialization: "Nhi khoa",
  phone: "0909999888",
  email: "tam.le@clinic.local",
  avatarUrl: null,
  status: "active",
  schedule: [{ dayOfWeek: 1, startTime: "08:00", endTime: "12:00", isAvailable: true }],
  assignedServices: ["svc-001"],
  createdAt: "2026-05-22T00:00:00Z",
  updatedAt: "2026-05-22T00:00:00Z"
};

const assignmentOptions = getDoctorAssignmentOptions([doctor], "svc-001");
const assignmentRequest = buildStaffServiceAssignmentRequest(doctor, "svc-002", true);
const removalRequest = buildStaffServiceAssignmentRequest(doctor, "svc-001", false);

assignmentOptions[0]?.id satisfies string | undefined;
assignmentOptions[0]?.isAssigned satisfies boolean | undefined;
assignmentOptions[0]?.specialization satisfies string | undefined;
assignmentRequest satisfies UpdateStaffScheduleRequest;
assignmentRequest.assignedServices[0] satisfies string | undefined;
removalRequest.assignedServices[0] satisfies string | undefined;
