import { patientDashboardRoutePath } from "../router";
import {
  patientDashboardHistoryRows,
  patientDashboardLabResults,
  patientDashboardNavItems,
  patientDashboardProfile,
  patientDashboardQuickActions,
  patientDashboardSections,
  patientDashboardUpcomingAppointment
} from "../components/patientDashboardModel";

patientDashboardRoutePath satisfies "/patient/dashboard";

patientDashboardNavItems satisfies ReadonlyArray<{ id: string; label: string }>;
patientDashboardQuickActions satisfies ReadonlyArray<{ id: string; label: string; helper: string; target?: string }>;
patientDashboardHistoryRows satisfies ReadonlyArray<{ date: string; service: string; doctor: string; result: string; status: string }>;
patientDashboardLabResults satisfies ReadonlyArray<{
  name: string;
  date: string;
  doctor: string;
  status: string;
  target: "/patient/lab-results";
}>;
patientDashboardUpcomingAppointment satisfies { date: string; time: string; service: string; doctor: string; location: string };
patientDashboardProfile satisfies { name: string; maskedPhone: string; insurance: string; allergyWarning: string };
patientDashboardSections satisfies {
  prescription: { medication: string; dosage: string; refillDate: string };
  message: { doctor: string; preview: string; time: string; target: "/patient/messages" };
};
