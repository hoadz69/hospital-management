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
    label: "Họ và tên",
    type: "text",
    required: true,
    autocomplete: "name",
    placeholder: "Nguyễn Mai Lan"
  },
  {
    id: "email",
    label: "Email",
    type: "email",
    required: true,
    autocomplete: "email",
    placeholder: "benhnhan@email.com"
  },
  {
    id: "phone",
    label: "Số điện thoại",
    type: "tel",
    required: true,
    autocomplete: "tel",
    placeholder: "0901 234 567"
  },
  {
    id: "password",
    label: "Mật khẩu",
    type: "password",
    required: true,
    autocomplete: "new-password",
    placeholder: "Tối thiểu 8 ký tự"
  },
  {
    id: "confirmPassword",
    label: "Xác nhận mật khẩu",
    type: "password",
    required: true,
    autocomplete: "new-password",
    placeholder: "Nhập lại mật khẩu"
  },
  {
    id: "clinicName",
    label: "Tên phòng khám",
    type: "text",
    required: false,
    autocomplete: "organization",
    placeholder: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng"
  }
];

export const publicAuthRegisterPlanChip = "Miễn phí cho mọi bệnh nhân";

export const publicAuthRegisterTrustNotes = [
  "Xem kết quả xét nghiệm và đơn thuốc điện tử mọi lúc, mọi nơi",
  "Chủ động đổi giờ, hủy lịch hẹn hoặc đặt tái khám chỉ với 1 chạm",
  "Nhắn tin hỏi bác sĩ sau khám và lưu trữ hồ sơ sức khỏe cá nhân an toàn"
];
