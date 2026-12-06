import type {
  PatientForgotPasswordResponse,
  PatientLoginResponse,
  PatientRegisterResponse,
  PatientVerifyOtpResponse,
  PublicIdentityClient,
  PublicTenantStatusResponse
} from "@clinic-saas/api-client";
import AboutPage from "../pages/AboutPage.vue";
import BlogDetailPage from "../pages/BlogDetailPage.vue";
import BlogListPage from "../pages/BlogListPage.vue";
import ErrorStatusPage from "../pages/ErrorStatusPage.vue";
import FaqPage from "../pages/FaqPage.vue";
import PricingPage from "../pages/PricingPage.vue";
import {
  aboutRoutePath,
  blogDetailRoutePath,
  blogListRoutePath,
  buildPatientLoginRedirect,
  buildPatientLogoutRedirect,
  errorStatusRoutePath,
  faqRoutePath,
  patientProtectedRouteMeta,
  pricingRoutePath,
  router,
  type PatientLoginRedirect,
  type PatientLogoutRedirect
} from "../router";
import { createPatientPortalClient, type PatientPortalClient } from "../services/patientPortalClient";
import {
  clearPatientSession,
  logoutPatientSession,
  patientSessionStorageKey,
  readPatientSession,
  storePatientSession,
  type PatientSession
} from "../services/patientSession";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

aboutRoutePath satisfies "/about";
pricingRoutePath satisfies "/pricing";
faqRoutePath satisfies "/faq";
blogListRoutePath satisfies "/blog";
blogDetailRoutePath satisfies "/blog/:slug";
errorStatusRoutePath satisfies "/status/:code";

patientProtectedRouteMeta satisfies { readonly requiresPatientSession: true };
patientSessionStorageKey satisfies "clinic-saas.public-web.patient-session";

const loginRedirect = buildPatientLoginRedirect("/patient/dashboard", "11111111-1111-4111-8111-111111111111");
loginRedirect satisfies PatientLoginRedirect;
loginRedirect.query.tab satisfies "patient";

const logoutRedirect = buildPatientLogoutRedirect("11111111-1111-4111-8111-111111111111");
logoutRedirect satisfies PatientLogoutRedirect;
logoutRedirect.query.tab satisfies "patient";

const registeredRoutes = router.getRoutes().map((r) => r.path);
void registeredRoutes;
void AboutPage;
void PricingPage;
void FaqPage;
void BlogListPage;
void BlogDetailPage;
void ErrorStatusPage;

publicIdentityClient satisfies PublicIdentityClient;

async function assertPatientContracts() {
  const tenantId = "11111111-1111-4111-8111-111111111111";

  const status = await publicIdentityClient.getPublicTenantStatus(tenantId);
  status satisfies PublicTenantStatusResponse;

  const siteStatus = await publicWebsiteClient.getTenantStatus();
  siteStatus.data satisfies PublicTenantStatusResponse;

  const regRes = await publicIdentityClient.patientRegister(tenantId, {
    fullName: "Nguyễn Văn A",
    email: "patient@clinic.test",
    phone: "0901234567",
    password: "StrongPassword!2026"
  });
  regRes satisfies PatientRegisterResponse;

  const forgotRes = await publicIdentityClient.patientForgotPassword(tenantId, {
    email: "patient@clinic.test"
  });
  forgotRes satisfies PatientForgotPasswordResponse;

  const otpRes = await publicIdentityClient.patientVerifyOtp(tenantId, {
    email: "patient@clinic.test",
    purpose: "register_verify",
    otpCode: "123456"
  });
  otpRes satisfies PatientVerifyOtpResponse;

  const loginRes = await publicIdentityClient.patientLogin(tenantId, {
    email: "patient@clinic.test",
    password: "StrongPassword!2026"
  });
  loginRes satisfies PatientLoginResponse;

  const session = storePatientSession(loginRes);
  session satisfies PatientSession | null;
  readPatientSession() satisfies PatientSession | null;
  clearPatientSession() satisfies void;
  logoutPatientSession() satisfies void;

  if (session) {
    const portalClient: PatientPortalClient = createPatientPortalClient(session);
    await portalClient.getDashboard();
  }
}

void assertPatientContracts;
