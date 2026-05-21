export type PatientMobileTabId = "home" | "appointments" | "labs" | "prescriptions" | "account";

export const patientMobileTabs = [
  { id: "home", label: "Trang chu", target: "/patient/dashboard" },
  { id: "appointments", label: "Lich hen", target: "/patient/appointments" },
  { id: "labs", label: "XN", target: "/patient/lab-results" },
  { id: "prescriptions", label: "Thuoc", target: undefined },
  { id: "account", label: "Tai khoan", target: undefined }
] as const satisfies ReadonlyArray<{
  id: PatientMobileTabId;
  label: string;
  target: string | undefined;
}>;

export const patientMobileUnavailableStatus =
  "Dang cho patient portal contract. Chua doc/ghi don thuoc, tai khoan, cache offline hay PWA.";

export const patientMobileRefreshStatus =
  "Lam moi: Dang cho PWA/offline sync contract. Chua goi API, service worker, cache offline hay ghi du lieu.";
