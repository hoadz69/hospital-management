export type PublicAuthForgotPasswordField = {
  id: "email";
  label: string;
  type: "email";
  autocomplete: string;
  placeholder: string;
};

export const publicAuthForgotPasswordField: PublicAuthForgotPasswordField = {
  id: "email",
  label: "Email đã đăng ký",
  type: "email",
  autocomplete: "email",
  placeholder: "benhnhan@email.com"
};

export const publicAuthForgotPasswordSecurityNotes = [
  "Mã xác thực OTP 6 chữ số có hiệu lực trong 15 phút để bảo vệ tài khoản của bạn.",
  "Không chia sẻ mã OTP với bất kỳ ai, kể cả nhân viên tự xưng là tổng đài.",
  "Nếu bạn chỉ cần đặt lịch khám mới, hãy đặt lịch ngay mà không cần đăng nhập."
];

export const publicAuthForgotPasswordStatusMessage =
  "Nếu địa chỉ email tồn tại trong hệ thống, mã OTP khôi phục sẽ được gửi tới hộp thư của bạn.";
