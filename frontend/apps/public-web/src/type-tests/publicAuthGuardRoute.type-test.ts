import {
  authLoginRoutePath,
  buildClinicAdminLoginRedirect,
  clinicAdminProtectedRouteMeta,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath,
  passwordSetupRoutePath,
  type ClinicAdminLoginRedirect
} from "../router";
import { clearClinicAdminSession, logoutClinicAdminSession } from "../services/clinicAdminSession";

clinicAdminProtectedRouteMeta satisfies { readonly requiresClinicAdminSession: true };

patientDashboardRoutePath satisfies "/patient/dashboard";
patientAppointmentsRoutePath satisfies "/patient/appointments";
patientLabResultsRoutePath satisfies "/patient/lab-results";
patientMessagesRoutePath satisfies "/patient/messages";
passwordSetupRoutePath satisfies "/password-setup";

const redirectWithoutTenant = buildClinicAdminLoginRedirect("/patient/dashboard?tab=overview");
redirectWithoutTenant satisfies ClinicAdminLoginRedirect;
redirectWithoutTenant.path satisfies typeof authLoginRoutePath;
redirectWithoutTenant.query.redirect satisfies string;

const redirectWithTenant = buildClinicAdminLoginRedirect(
  "/patient/messages",
  "11111111-1111-4111-8111-111111111111"
);
redirectWithTenant satisfies ClinicAdminLoginRedirect;
redirectWithTenant.query.tenantId satisfies string | undefined;

clearClinicAdminSession satisfies () => void;
logoutClinicAdminSession satisfies () => void;
