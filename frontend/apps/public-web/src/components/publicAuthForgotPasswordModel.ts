export type PublicAuthForgotPasswordField = {
  id: "email";
  label: string;
  type: "email";
  autocomplete: string;
  placeholder: string;
};

export const publicAuthForgotPasswordField: PublicAuthForgotPasswordField = {
  id: "email",
  label: "Email",
  type: "email",
  autocomplete: "email",
  placeholder: "admin@clinic.test"
};

export const publicAuthForgotPasswordSecurityNotes = [
  "Rate limit 3 lan moi phut se ap dung khi Identity Service san sang",
  "Reset link het han sau 15 phut theo handoff",
  "Moi yeu cau reset mat khau can duoc ghi audit log"
];

export const publicAuthForgotPasswordStatusMessage =
  "Dang cho Identity Service. Chua tao reset token, gui email hay ghi audit log.";
