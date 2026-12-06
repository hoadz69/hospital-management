export type CompletePasswordSetupRequest = {
  tokenId: string;
  token: string;
  newPassword: string;
};

export type CompletePasswordSetupResponse = {
  tenantId: string;
  userId: string;
  status: string;
  source: string;
};

export type ClinicAdminLoginRequest = {
  tenantId: string;
  email: string;
  password: string;
};

export type ClinicAdminLoginResponse = {
  tenantId: string;
  userId: string;
  email: string;
  role: string;
  status: string;
  source: string;
  authMode: string;
  accessToken: string | null;
  tokenType: string | null;
  expiresAtUtc: string | null;
  claimsMode: string;
};

export type PatientOtpPurpose = "register_verify" | "password_reset" | "login_otp";

export type PatientRegisterRequest = {
  fullName: string;
  email: string;
  phone?: string | null;
  password: string;
};

export type PatientRegisterResponse = {
  accountId: string;
  patientId: string | null;
  tenantId: string;
  fullName: string;
  email: string;
  status: string;
  verificationRequired: boolean;
  expiresAtUtc: string;
  devSandboxOtp: string | null;
  deliveryMode: string;
};

export type PatientLoginRequest = {
  email: string;
  password: string;
};

export type PatientLoginResponse = {
  accessToken: string | null;
  refreshToken?: string | null;
  tokenType: string | null;
  expiresAtUtc: string | null;
  tenantId: string;
  accountId: string;
  patientId: string;
  fullName: string;
  email: string;
  role: string;
  authMode: string;
  claimsMode: string;
};

export type PatientForgotPasswordRequest = {
  email: string;
};

export type PatientForgotPasswordResponse = {
  tenantId: string;
  email: string;
  accepted: boolean;
  expiresAtUtc: string | null;
  devSandboxOtp: string | null;
  deliveryMode: string;
  message: string;
};

export type PatientVerifyOtpRequest = {
  email: string;
  purpose: PatientOtpPurpose | string;
  otpCode: string;
  newPassword?: string | null;
};

export type PatientVerifyOtpResponse = {
  tenantId: string;
  accountId: string | null;
  patientId: string | null;
  email: string;
  purpose: string;
  verified: boolean;
  passwordUpdated: boolean;
  accessToken: string | null;
  tokenType: string | null;
  expiresAtUtc: string | null;
  fullName: string | null;
  role: string | null;
  authMode: string;
  claimsMode: string;
};

export type PublicTenantStatusResponse = {
  tenantId: string;
  slug: string;
  name: string;
  displayName: string;
  status: string;
  isSuspended: boolean;
};
