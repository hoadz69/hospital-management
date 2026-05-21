export const publicAuthVerifyOtpRecipient = "0901***567";

export const publicAuthVerifyOtpDigits = ["", "", "", "", "", ""] as const;

export const publicAuthVerifyOtpActions = [
  {
    id: "resend",
    label: "Gui lai (45s)",
    helper: "Cho SMS/Zalo ZNS contract truoc khi gui ma moi"
  },
  {
    id: "email",
    label: "Xac thuc qua Email",
    helper: "Fallback email se dung Identity Service khi co contract"
  }
] as const;

export const publicAuthVerifyOtpStatusMessages = {
  confirm: "Dang cho Identity Service. Chua xac thuc OTP, tao token hay dieu huong.",
  resend: "Dang cho SMS/Zalo ZNS contract. Chua gui lai OTP hay ghi bo dem.",
  email: "Dang cho fallback email contract. Chua gui email xac thuc hay tao token."
} as const;
