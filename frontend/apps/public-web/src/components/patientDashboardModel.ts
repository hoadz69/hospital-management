import { patientDashboardRoutePath, patientLabResultsRoutePath, patientMessagesRoutePath } from "../router/paths";

export const patientDashboardPrescriptionTarget = `${patientDashboardRoutePath}#prescription-title` as const;
export const patientDashboardProfileTarget = `${patientDashboardRoutePath}#profile-title` as const;

export const patientDashboardHistoryTarget = `${patientDashboardRoutePath}#history-title` as const;

export const patientDashboardNavItems = [
  { id: "appointments", label: "Lich hen", target: "/patient/appointments" },
  { id: "labs", label: "Ket qua XN", target: patientLabResultsRoutePath },
  { id: "prescriptions", label: "Don thuoc", target: patientDashboardPrescriptionTarget },
  { id: "profile", label: "Ho so", target: patientDashboardProfileTarget },
  { id: "messages", label: "Tin nhan", target: patientMessagesRoutePath }
] as const;

export const patientDashboardQuickActions = [
  {
    id: "booking",
    label: "Dat lich",
    helper: "Chon dich vu va khung gio",
    target: "/booking"
  },
  {
    id: "labs",
    label: "Ket qua XN",
    helper: "Xem danh sach va chi tiet",
    target: "/patient/lab-results"
  },
  {
    id: "prescriptions",
    label: "Don thuoc",
    helper: "Xem don hien tai",
    target: patientDashboardPrescriptionTarget
  },
  {
    id: "messages",
    label: "Nhan BS",
    helper: "Cho secure messaging contract",
    target: "/patient/messages"
  }
] as const;

export const patientDashboardUpcomingAppointment = {
  date: "Thu 6, 24/05",
  time: "09:30",
  service: "Tai kham noi tong quat",
  doctor: "BS. Nguyen Thanh Lan",
  location: "Phong kham 2A"
} as const;

export const patientDashboardHistoryRows = [
  {
    date: "10/05/2026",
    service: "Kham tong quat",
    doctor: "BS. Nguyen Thanh Lan",
    result: "Da cap don",
    status: "Da kham"
  },
  {
    date: "18/04/2026",
    service: "Sieu am bung",
    doctor: "BS. Tran Minh",
    result: "Binh thuong",
    status: "Da kham"
  },
  {
    date: "02/04/2026",
    service: "Xet nghiem mau",
    doctor: "BS. Le Ha",
    result: "Can theo doi",
    status: "Da kham"
  }
] as const;

export const patientDashboardLabResults = [
  {
    name: "Cong thuc mau",
    date: "10/05/2026",
    doctor: "BS. Le Ha",
    status: "Binh thuong",
    target: "/patient/lab-results"
  },
  {
    name: "Duong huyet luc doi",
    date: "02/04/2026",
    doctor: "BS. Le Ha",
    status: "Cho ket qua",
    target: "/patient/lab-results"
  }
] as const;

export const patientDashboardSections = {
  prescription: {
    medication: "Metformin 500mg",
    dosage: "1 vien sau an sang va toi",
    refillDate: "Tai kham truoc 24/05/2026"
  },
  message: {
    doctor: "BS. Nguyen Thanh Lan",
    preview: "Neu dau bung tang hoac sot, vui long dat lich tai kham som.",
    time: "08:20 hom nay",
    target: "/patient/messages"
  }
} as const;

export const patientDashboardProfile = {
  name: "Mai Lan",
  maskedPhone: "0901 *** 567",
  insurance: "BHYT GD-2026",
  allergyWarning: "Di ung Penicillin",
  target: patientDashboardProfileTarget
} as const;

export const patientDashboardUnavailableStatus =
  "Dang cho backend patient portal contract. Chua doc/ghi du lieu benh nhan, file, don thuoc hay tin nhan.";
