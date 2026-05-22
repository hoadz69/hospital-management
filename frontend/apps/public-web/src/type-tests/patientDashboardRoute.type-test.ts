import { patientDashboardRoutePath } from "../router";
import {
  patientDashboardHistoryRows,
  patientDashboardHistoryTarget,
  patientDashboardLabResults,
  patientDashboardNavItems,
  patientDashboardPrescriptionTarget,
  patientDashboardProfile,
  patientDashboardQuickActions,
  patientDashboardSections,
  patientDashboardUpcomingAppointment
} from "../components/patientDashboardModel";

patientDashboardRoutePath satisfies "/patient/dashboard";

patientDashboardNavItems satisfies ReadonlyArray<{ id: string; label: string }>;
patientDashboardQuickActions satisfies ReadonlyArray<{ id: string; label: string; helper: string; target?: string }>;
patientDashboardNavItems[2].target satisfies "/patient/dashboard#prescription-title";
patientDashboardNavItems[3].target satisfies "/patient/dashboard#profile-title";
patientDashboardQuickActions[2].target satisfies "/patient/dashboard#prescription-title";
patientDashboardPrescriptionTarget satisfies "/patient/dashboard#prescription-title";
patientDashboardHistoryTarget satisfies "/patient/dashboard#history-title";
patientDashboardHistoryRows satisfies ReadonlyArray<{ date: string; service: string; doctor: string; result: string; status: string }>;
patientDashboardLabResults satisfies ReadonlyArray<{
  name: string;
  date: string;
  doctor: string;
  status: string;
  target: "/patient/lab-results";
}>;
patientDashboardUpcomingAppointment satisfies { date: string; time: string; service: string; doctor: string; location: string };
patientDashboardProfile satisfies {
  name: string;
  maskedPhone: string;
  insurance: string;
  allergyWarning: string;
  target: "/patient/dashboard#profile-title";
};
patientDashboardSections satisfies {
  prescription: { medication: string; dosage: string; refillDate: string };
  message: { doctor: string; preview: string; time: string; target: "/patient/messages" };
};
