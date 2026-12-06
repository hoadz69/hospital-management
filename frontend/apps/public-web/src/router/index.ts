import { createRouter, createWebHistory } from "vue-router";
import AboutPage from "../pages/AboutPage.vue";
import AuthForgotPasswordPage from "../pages/AuthForgotPasswordPage.vue";
import AuthLoginPage from "../pages/AuthLoginPage.vue";
import AuthRegisterPage from "../pages/AuthRegisterPage.vue";
import AuthVerifyOtpPage from "../pages/AuthVerifyOtpPage.vue";
import BlogDetailPage from "../pages/BlogDetailPage.vue";
import BlogListPage from "../pages/BlogListPage.vue";
import BookingPage from "../pages/BookingPage.vue";
import ContactPage from "../pages/ContactPage.vue";
import DoctorProfilePage from "../pages/DoctorProfilePage.vue";
import DoctorsPage from "../pages/DoctorsPage.vue";
import ErrorStatusPage from "../pages/ErrorStatusPage.vue";
import FaqPage from "../pages/FaqPage.vue";
import HomePage from "../pages/HomePage.vue";
import PasswordSetupPage from "../pages/PasswordSetupPage.vue";
import PatientAppointmentsPage from "../pages/PatientAppointmentsPage.vue";
import PatientDashboardPage from "../pages/PatientDashboardPage.vue";
import PatientLabResultsPage from "../pages/PatientLabResultsPage.vue";
import PatientMessagesPage from "../pages/PatientMessagesPage.vue";
import PricingPage from "../pages/PricingPage.vue";
import SearchPage from "../pages/SearchPage.vue";
import ServiceDetailPage from "../pages/ServiceDetailPage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import { readClinicAdminSession } from "../services/clinicAdminSession";
import { readPatientSession } from "../services/patientSession";
import { getCachedPublicTenantStatus } from "../services/tenantStatusCache";
import {
  aboutRoutePath,
  authForgotPasswordRoutePath,
  authLoginRoutePath,
  authRegisterRoutePath,
  authVerifyOtpRoutePath,
  blogDetailRoutePath,
  blogListRoutePath,
  bookingRoutePath,
  contactRoutePath,
  doctorProfileRoutePath,
  doctorsRoutePath,
  errorStatusRoutePath,
  faqRoutePath,
  homeRoutePath,
  passwordSetupRoutePath,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath,
  pricingRoutePath,
  searchRoutePath,
  serviceDetailRoutePath,
  servicesRoutePath
} from "./paths";
export * from "./paths";

export const clinicAdminProtectedRouteMeta = { requiresClinicAdminSession: true } as const;
export const patientProtectedRouteMeta = { requiresPatientSession: true } as const;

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

export type PatientLoginRedirect = {
  path: typeof authLoginRoutePath;
  query: {
    tab: "patient";
    redirect: string;
    tenantId?: string;
  };
};

export type PatientLogoutRedirect = {
  path: typeof authLoginRoutePath;
  query: {
    tab: "patient";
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

export function buildPatientLoginRedirect(fullPath: string, tenantId?: string): PatientLoginRedirect {
  return {
    path: authLoginRoutePath,
    query: tenantId
      ? { tab: "patient", redirect: fullPath, tenantId }
      : { tab: "patient", redirect: fullPath }
  };
}

export function buildPatientLogoutRedirect(tenantId?: string): PatientLogoutRedirect {
  return {
    path: authLoginRoutePath,
    query: tenantId ? { tab: "patient", tenantId } : { tab: "patient" }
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
      path: aboutRoutePath,
      component: AboutPage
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
      path: pricingRoutePath,
      component: PricingPage
    },
    {
      path: blogListRoutePath,
      component: BlogListPage
    },
    {
      path: blogDetailRoutePath,
      component: BlogDetailPage
    },
    {
      path: faqRoutePath,
      component: FaqPage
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
      path: errorStatusRoutePath,
      component: ErrorStatusPage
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
      meta: patientProtectedRouteMeta
    },
    {
      path: patientAppointmentsRoutePath,
      component: PatientAppointmentsPage,
      meta: patientProtectedRouteMeta
    },
    {
      path: patientLabResultsRoutePath,
      component: PatientLabResultsPage,
      meta: patientProtectedRouteMeta
    },
    {
      path: patientMessagesRoutePath,
      component: PatientMessagesPage,
      meta: patientProtectedRouteMeta
    },
    {
      path: "/:pathMatch(.*)*",
      component: ErrorStatusPage
    }
  ]
});

router.beforeEach(async (to) => {
  const isStatusOrAuthRoute = to.path.startsWith("/status") || to.path.startsWith("/auth");
  if (!isStatusOrAuthRoute) {
    try {
      const tenantStatusEntry = await getCachedPublicTenantStatus();
      if (tenantStatusEntry.source === "api" && tenantStatusEntry.status.isSuspended) {
        return {
          path: "/status/tenant-suspended"
        };
      }
    } catch {
      // Fail open to preserve local/offline rendering when status endpoint is unreachable
    }
  }

  if (to.meta.requiresPatientSession) {
    if (readPatientSession()) {
      return true;
    }

    return buildPatientLoginRedirect(to.fullPath, readQueryValue(to.query.tenantId));
  }

  if (to.meta.requiresClinicAdminSession) {
    if (readClinicAdminSession()) {
      return true;
    }

    return buildClinicAdminLoginRedirect(to.fullPath, readQueryValue(to.query.tenantId));
  }

  return true;
});

function readQueryValue(value: unknown): string | undefined {
  return typeof value === "string" && value.trim() !== "" ? value.trim() : undefined;
}
