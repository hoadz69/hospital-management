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
