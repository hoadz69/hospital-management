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
    label: "Email",
    type: "email",
    autocomplete: "email",
    placeholder: "admin@clinic.test"
  },
  {
    id: "password",
    label: "Mat khau",
    type: "password",
    autocomplete: "current-password",
    placeholder: "Nhap mat khau"
  }
];

export const publicAuthLoginTrustMetrics: PublicAuthTrustMetric[] = [
  { label: "Phong kham", value: "248" },
  { label: "Benh nhan", value: "1200+" },
  { label: "SLA", value: "99.9%" }
];

export const publicAuthRoleRedirectNote = "Owner -> Owner Admin · Admin -> Clinic Admin · Patient -> Patient Portal";
