import {
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";
import { patientDashboardProfileTarget } from "./patientDashboardModel";

export type PatientMobileTabId = "home" | "appointments" | "labs" | "messages" | "account";

export type PatientMobileRefreshDraft = {
  checkedAtUtc: string;
  message: string;
};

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

export function createPatientMobileRefreshDraft(now = new Date()): PatientMobileRefreshDraft {
  const checkedAtUtc = now.toISOString();
  const checkedTime = checkedAtUtc.slice(11, 16);

  return {
    checkedAtUtc,
    message:
      `Lam moi local luc ${checkedTime} UTC: da cap nhat trang thai hien thi, ` +
      "chua goi API, service worker, cache offline hay ghi du lieu."
  };
}
