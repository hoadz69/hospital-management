import { patientDashboardRoutePath, patientLabResultsRoutePath, patientMessagesRoutePath } from "../router/paths";

export const patientDashboardPrescriptionTarget = `${patientDashboardRoutePath}#prescription-title` as const;
export const patientDashboardProfileTarget = `${patientDashboardRoutePath}#profile-title` as const;

export const patientDashboardHistoryTarget = `${patientDashboardRoutePath}#history-title` as const;

export const patientDashboardNavItems = [
  { id: "appointments", label: "Lịch hẹn", target: "/patient/appointments" },
  { id: "labs", label: "Kết quả xét nghiệm", target: patientLabResultsRoutePath },
  { id: "prescriptions", label: "Đơn thuốc", target: patientDashboardPrescriptionTarget },
  { id: "profile", label: "Hồ sơ cá nhân", target: patientDashboardProfileTarget },
  { id: "messages", label: "Tin nhắn bác sĩ", target: patientMessagesRoutePath }
] as const;

export const patientDashboardQuickActions = [
  {
    id: "booking",
    label: "Đặt lịch khám mới",
    helper: "Chọn dịch vụ, bác sĩ và khung giờ trống",
    target: "/booking"
  },
  {
    id: "labs",
    label: "Kết quả xét nghiệm",
    helper: "Xem chỉ số chi tiết và nhận xét bác sĩ",
    target: "/patient/lab-results"
  },
  {
    id: "prescriptions",
    label: "Đơn thuốc hiện tại",
    helper: "Xem liều dùng và lịch tái khám",
    target: patientDashboardPrescriptionTarget
  },
  {
    id: "messages",
    label: "Nhắn tin bác sĩ",
    helper: "Hỏi đáp trực tiếp sau khi khám",
    target: "/patient/messages"
  }
] as const;

export const patientDashboardUpcomingAppointment = {
  date: "Thứ 6, 24/05/2026",
  time: "09:30",
  service: "Tái khám Nội tổng quát",
  doctor: "BS.CKII Nguyễn Minh Khoa",
  location: "Phòng khám 2A · Tầng 2"
} as const;

export const patientDashboardHistoryRows = [
  {
    date: "10/05/2026",
    service: "Khám tổng quát chuyên sâu",
    doctor: "BS.CKII Nguyễn Minh Khoa",
    result: "Đã cấp đơn thuốc",
    status: "Đã khám"
  },
  {
    date: "18/04/2026",
    service: "Siêu âm ổ bụng tổng quát",
    doctor: "BS.CKI Võ Thanh Tùng",
    result: "Bình thường",
    status: "Đã khám"
  },
  {
    date: "02/04/2026",
    service: "Xét nghiệm sinh hóa & Mỡ máu",
    doctor: "ThS.BS Trần Bảo Ngọc",
    result: "Cần theo dõi định kỳ",
    status: "Đã khám"
  }
] as const;

export const patientDashboardLabResults = [
  {
    name: "Công thức máu toàn phần",
    date: "10/05/2026",
    doctor: "BS.CKII Nguyễn Minh Khoa",
    status: "Bình thường",
    target: "/patient/lab-results"
  },
  {
    name: "Đường huyết lúc đói & HbA1c",
    date: "02/04/2026",
    doctor: "ThS.BS Trần Bảo Ngọc",
    status: "Cần lưu ý",
    target: "/patient/lab-results"
  }
] as const;

export const patientDashboardSections = {
  prescription: {
    medication: "Metformin 500mg",
    dosage: "Uống 1 viên sau ăn sáng và tối theo hướng dẫn bác sĩ",
    refillDate: "Lịch tái khám dự kiến trước 24/05/2026"
  },
  message: {
    doctor: "BS.CKII Nguyễn Minh Khoa",
    preview: "Nếu có biểu hiện chóng mặt hoặc mệt bất thường, anh/chị nhắn lại hoặc đặt lịch tái khám sớm nhé.",
    time: "08:20 hôm nay",
    target: "/patient/messages"
  }
} as const;

export const patientDashboardProfile = {
  name: "Nguyễn Minh Anh",
  maskedPhone: "0901 *** 567",
  insurance: "BHYT GD-2026",
  allergyWarning: "Dị ứng Penicillin",
  target: patientDashboardProfileTarget
} as const;

export const patientDashboardUnavailableStatus =
  "Đang hiển thị dữ liệu Sổ khám bệnh gần nhất đã lưu trên thiết bị.";
