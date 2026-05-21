import { createRouter, createWebHistory } from "vue-router";
import HomePage from "../pages/HomePage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import ServiceDetailPage from "../pages/ServiceDetailPage.vue";
import BookingPage from "../pages/BookingPage.vue";
import DoctorsPage from "../pages/DoctorsPage.vue";
import DoctorProfilePage from "../pages/DoctorProfilePage.vue";
import ContactPage from "../pages/ContactPage.vue";
import SearchPage from "../pages/SearchPage.vue";
import AuthLoginPage from "../pages/AuthLoginPage.vue";
import AuthRegisterPage from "../pages/AuthRegisterPage.vue";
import AuthForgotPasswordPage from "../pages/AuthForgotPasswordPage.vue";
import AuthVerifyOtpPage from "../pages/AuthVerifyOtpPage.vue";
import PasswordSetupPage from "../pages/PasswordSetupPage.vue";
import PatientDashboardPage from "../pages/PatientDashboardPage.vue";
import PatientAppointmentsPage from "../pages/PatientAppointmentsPage.vue";
import PatientLabResultsPage from "../pages/PatientLabResultsPage.vue";
import PatientMessagesPage from "../pages/PatientMessagesPage.vue";
import { readClinicAdminSession } from "../services/clinicAdminSession";

export const homeRoutePath = "/";
export const servicesRoutePath = "/services";
export const serviceDetailRoutePath = "/services/:slug";
export const doctorsRoutePath = "/doctors";
export const doctorProfileRoutePath = "/doctors/:doctorId";
export const bookingRoutePath = "/booking";
export const contactRoutePath = "/contact";
export const searchRoutePath = "/search";
export const authLoginRoutePath = "/auth/login";
export const authRegisterRoutePath = "/auth/register";
export const authForgotPasswordRoutePath = "/auth/forgot-password";
export const authVerifyOtpRoutePath = "/auth/verify-otp";
export const passwordSetupRoutePath = "/password-setup";
export const patientDashboardRoutePath = "/patient/dashboard";
export const patientAppointmentsRoutePath = "/patient/appointments";
export const patientLabResultsRoutePath = "/patient/lab-results";
export const patientMessagesRoutePath = "/patient/messages";

export const clinicAdminProtectedRouteMeta = { requiresClinicAdminSession: true } as const;

export type ClinicAdminLoginRedirect = {
  path: typeof authLoginRoutePath;
  query: {
    redirect: string;
    tenantId?: string;
  };
};

export type ClinicAdminLogoutRedirect = {
  path: typeof authLoginRoutePath;
  query: {
    tenantId?: string;
  };
};

export function buildClinicAdminLoginRedirect(fullPath: string, tenantId?: string): ClinicAdminLoginRedirect {
  return {
    path: authLoginRoutePath,
    query: tenantId ? { redirect: fullPath, tenantId } : { redirect: fullPath }
  };
}

export function buildClinicAdminLogoutRedirect(tenantId?: string): ClinicAdminLogoutRedirect {
  return {
    path: authLoginRoutePath,
    query: tenantId ? { tenantId } : {}
  };
}

export const router = createRouter({
  history: createWebHistory(),
  scrollBehavior(to, _from, savedPosition) {
    if (to.hash) {
      return { el: to.hash, behavior: "smooth" };
    }

    return savedPosition ?? { top: 0 };
  },
  routes: [
    {
      path: homeRoutePath,
      component: HomePage
    },
    {
      path: servicesRoutePath,
      component: ServicesPage
    },
    {
      path: serviceDetailRoutePath,
      component: ServiceDetailPage
    },
    {
      path: doctorsRoutePath,
      component: DoctorsPage
    },
    {
      path: doctorProfileRoutePath,
      component: DoctorProfilePage
    },
    {
      path: bookingRoutePath,
      component: BookingPage
    },
    {
      path: contactRoutePath,
      component: ContactPage
    },
    {
      path: searchRoutePath,
      component: SearchPage
    },
    {
      path: authLoginRoutePath,
      component: AuthLoginPage
    },
    {
      path: authRegisterRoutePath,
      component: AuthRegisterPage
    },
    {
      path: authForgotPasswordRoutePath,
      component: AuthForgotPasswordPage
    },
    {
      path: authVerifyOtpRoutePath,
      component: AuthVerifyOtpPage
    },
    {
      path: passwordSetupRoutePath,
      component: PasswordSetupPage
    },
    {
      path: patientDashboardRoutePath,
      component: PatientDashboardPage,
      meta: clinicAdminProtectedRouteMeta
    },
    {
      path: patientAppointmentsRoutePath,
      component: PatientAppointmentsPage,
      meta: clinicAdminProtectedRouteMeta
    },
    {
      path: patientLabResultsRoutePath,
      component: PatientLabResultsPage,
      meta: clinicAdminProtectedRouteMeta
    },
    {
      path: patientMessagesRoutePath,
      component: PatientMessagesPage,
      meta: clinicAdminProtectedRouteMeta
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/"
    }
  ]
});

router.beforeEach((to) => {
  if (!to.meta.requiresClinicAdminSession) {
    return true;
  }

  if (readClinicAdminSession()) {
    return true;
  }

  return buildClinicAdminLoginRedirect(to.fullPath, readQueryValue(to.query.tenantId));
});

function readQueryValue(value: unknown): string | undefined {
  return typeof value === "string" && value.trim() !== "" ? value.trim() : undefined;
}
