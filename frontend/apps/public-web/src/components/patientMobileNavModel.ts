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
  { id: "home", label: "Trang chủ", target: patientDashboardRoutePath },
  { id: "appointments", label: "Lịch hẹn", target: patientAppointmentsRoutePath },
  { id: "labs", label: "Xét nghiệm", target: patientLabResultsRoutePath },
  { id: "messages", label: "Tin nhắn", target: patientMessagesRoutePath },
  { id: "account", label: "Tài khoản", target: patientDashboardProfileTarget }
] as const satisfies ReadonlyArray<{
  id: PatientMobileTabId;
  label: string;
  target: string | undefined;
}>;

export const patientMobileUnavailableStatus =
  "Đang đồng bộ dữ liệu Sổ khám bệnh trên thiết bị của bạn.";

export const patientMobileRefreshStatus =
  "Đã cập nhật trạng thái Sổ khám bệnh mới nhất.";

export function createPatientMobileRefreshDraft(now = new Date()): PatientMobileRefreshDraft {
  const checkedAtUtc = now.toISOString();
  const checkedTime = checkedAtUtc.slice(11, 16);

  return {
    checkedAtUtc,
    message: `Đã làm mới Sổ khám bệnh lúc ${checkedTime}.`
  };
}
