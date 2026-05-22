import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  buildDoctorServiceOptions,
  createDoctorFormDraft,
  createDoctorStaffRequest,
  createDoctorStaffScheduleRequest,
  doctorFormModes,
  type DoctorFormDraft
} from "../components/doctorFormModel";
import DoctorFormPage from "../pages/DoctorFormPage.vue";
import { clinicAdminChildRoutes, doctorCreateRoutePath, doctorEditRoutePath } from "../router";

doctorCreateRoutePath satisfies "/staff/new";
doctorEditRoutePath satisfies "/staff/:staffId/edit";
doctorFormModes.create satisfies "create";
doctorFormModes.edit satisfies "edit";
DoctorFormPage satisfies object;

type DoctorCreateRoute = Extract<(typeof clinicAdminChildRoutes)[number], { path: "staff/new" }>;
type DoctorEditRoute = Extract<(typeof clinicAdminChildRoutes)[number], { path: "staff/:staffId/edit" }>;

declare const createRoute: DoctorCreateRoute;
declare const editRoute: DoctorEditRoute;

createRoute.component satisfies typeof DoctorFormPage;
editRoute.component satisfies typeof DoctorFormPage;
createRoute.meta.title satisfies string;
editRoute.meta.subtitle satisfies string;

declare const doctor: StaffMember;
declare const services: ClinicService[];
const draft = createDoctorFormDraft(doctor);
const serviceOptions = buildDoctorServiceOptions(services, draft.assignedServiceIds);

draft satisfies DoctorFormDraft;
draft.role satisfies "doctor";
draft.fullName satisfies string;
draft.assignedServiceIds[0] satisfies string | undefined;
createDoctorStaffRequest(draft).role satisfies "doctor";
createDoctorStaffScheduleRequest(draft).schedule[0]?.isAvailable satisfies boolean | undefined;
createDoctorStaffScheduleRequest(draft).assignedServices[0] satisfies string | undefined;
serviceOptions[0]?.isAssigned satisfies boolean | undefined;
serviceOptions[0]?.name satisfies string | undefined;
