import type { Patient } from "@clinic-saas/shared-types";
import {
  buildPatientProfileEditDraft,
  patientProfileEditTabs,
  type PatientProfileEditDraft
} from "../components/patientProfileEditModel";
import PatientProfileEditPage from "../pages/PatientProfileEditPage.vue";
import { clinicAdminChildRoutes, patientEditRoutePath } from "../router";

patientEditRoutePath satisfies "/patients/:patientId/edit";
PatientProfileEditPage satisfies object;
patientProfileEditTabs[0] satisfies "Thông tin";

type PatientEditRoute = Extract<(typeof clinicAdminChildRoutes)[number], { path: "patients/:patientId/edit" }>;

declare const route: PatientEditRoute;
declare const patient: Patient;

route.component satisfies typeof PatientProfileEditPage;
route.meta.title satisfies string;
route.meta.subtitle satisfies string;

const draft = buildPatientProfileEditDraft(patient);
draft satisfies PatientProfileEditDraft;
draft.info.fullName satisfies string;
draft.insurance.verifyStatus satisfies string;
draft.emergencyContacts[0]?.phone satisfies string | undefined;
draft.history.chronic satisfies string;
draft.allergies.drug satisfies string;
