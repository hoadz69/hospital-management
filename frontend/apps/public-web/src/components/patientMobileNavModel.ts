import {
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";
import { patientDashboardProfileTarget } from "./patientDashboardModel";

export type PatientMobileTabId = "home" | "appointments" | "labs" | "messages" | "account";

export const patientMobileTabs = [
  { id: "home", label: "Trang chu", target: patientDashboardRoutePath },
  { id: "appointments", label: "Lich hen", target: patientAppointmentsRoutePath },
  { id: "labs", label: "XN", target: patientLabResultsRoutePath },
  { id: "messages", label: "Tin nhan", target: patientMessagesRoutePath },
  { id: "account", label: "Tai khoan", target: patientDashboardProfileTarget }
] as const satisfies ReadonlyArray<{
  id: PatientMobileTabId;
  label: string;
  target: string | undefined;
}>;

export const patientMobileUnavailableStatus =
  "Dang cho patient portal contract. Chua doc/ghi don thuoc, tai khoan, cache offline hay PWA.";

export const patientMobileRefreshStatus =
  "Lam moi: Dang cho PWA/offline sync contract. Chua goi API, service worker, cache offline hay ghi du lieu.";
