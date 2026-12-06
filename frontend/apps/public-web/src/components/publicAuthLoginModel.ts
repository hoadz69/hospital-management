export type PublicAuthLoginField = {
  id: "email" | "password";
  label: string;
  type: "email" | "password";
  autocomplete: string;
  placeholder: string;
};

export type PublicAuthTrustMetric = {
  label: string;
  value: string;
};

export const publicAuthLoginFormFields: PublicAuthLoginField[] = [
  {
    id: "email",
    label: "Email đăng nhập",
    type: "email",
    autocomplete: "email",
    placeholder: "benhnhan@email.com"
  },
  {
    id: "password",
    label: "Mật khẩu",
    type: "password",
    autocomplete: "current-password",
    placeholder: "Nhập mật khẩu của bạn"
  }
];

export const publicAuthLoginTrustMetrics: PublicAuthTrustMetric[] = [
  { label: "Lượt khám an toàn", value: "18.000+" },
  { label: "Đánh giá hài lòng", value: "4.9/5" },
  { label: "Bảo mật hồ sơ", value: "24/7" }
];

export const publicAuthRoleRedirectNote =
  "Sổ khám bệnh điện tử dành cho bệnh nhân muốn xem kết quả xét nghiệm, đơn thuốc, đổi/hủy lịch hẹn hoặc nhắn tin bác sĩ. Nếu bạn chỉ cần đặt lịch khám mới, hãy bấm 'Đặt lịch khám ngay — Không cần đăng nhập'!";
