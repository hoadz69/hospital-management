export type PublicAuthRegisterField = {
  id: "fullName" | "email" | "phone" | "password" | "confirmPassword" | "clinicName";
  label: string;
  type: "text" | "email" | "tel" | "password";
  required: boolean;
  autocomplete: string;
  placeholder: string;
};

export const publicAuthRegisterFields: PublicAuthRegisterField[] = [
  {
    id: "fullName",
    label: "Ho ten",
    type: "text",
    required: true,
    autocomplete: "name",
    placeholder: "Nguyen Mai Lan"
  },
  {
    id: "email",
    label: "Email",
    type: "email",
    required: true,
    autocomplete: "email",
    placeholder: "admin@clinic.test"
  },
  {
    id: "phone",
    label: "So dien thoai",
    type: "tel",
    required: true,
    autocomplete: "tel",
    placeholder: "0901 234 567"
  },
  {
    id: "password",
    label: "Mat khau",
    type: "password",
    required: true,
    autocomplete: "new-password",
    placeholder: "Toi thieu 8 ky tu"
  },
  {
    id: "confirmPassword",
    label: "Xac nhan mat khau",
    type: "password",
    required: true,
    autocomplete: "new-password",
    placeholder: "Nhap lai mat khau"
  },
  {
    id: "clinicName",
    label: "Ten phong kham",
    type: "text",
    required: false,
    autocomplete: "organization",
    placeholder: "Phong kham An Tam"
  }
];

export const publicAuthRegisterPlanChip = "Trial 14 ngay";

export const publicAuthRegisterTrustNotes = [
  "Tu tao tenant Draft va subdomain mac dinh khi Identity Service san sang",
  "Email verify bat buoc truoc khi kich hoat tai khoan Clinic Admin",
  "Owner phe duyet truoc khi phong kham chuyen sang Active"
];
