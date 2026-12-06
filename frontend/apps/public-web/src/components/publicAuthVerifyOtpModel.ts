export const publicAuthVerifyOtpRecipient = "0901***567";

export const publicAuthVerifyOtpDigits = ["", "", "", "", "", ""] as const;

export const publicAuthVerifyOtpActions = [
  {
    id: "resend",
    label: "Gửi lại mã (45 giây)",
    helper: "Gửi lại mã xác thực 6 chữ số nếu bạn chưa nhận được"
  },
  {
    id: "email",
    label: "Xác thực qua Email",
    helper: "Nhận mã xác thực trực tiếp qua địa chỉ email đã đăng ký"
  }
] as const;

export const publicAuthVerifyOtpStatusMessages = {
  confirm: "Vui lòng nhập đầy đủ 6 chữ số OTP để hoàn tất xác thực tài khoản.",
  resend: "Hệ thống đang gửi lại mã xác thực OTP mới tới email của bạn.",
  email: "Mã xác thực đã được chuyển qua email đăng ký."
} as const;
