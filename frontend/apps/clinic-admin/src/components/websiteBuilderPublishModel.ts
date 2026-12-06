export type BuilderPublishChangeTone = "success" | "info" | "neutral";

export type BuilderPublishChange = {
  id: string;
  marker: "+" | "~" | "-";
  text: string;
  tone: BuilderPublishChangeTone;
};

export type BuilderPublishDialogState = {
  version: 12;
  previousVersion: 11;
  domain: string;
  rollbackDays: 30;
};

export type BuilderConflictState = {
  editorName: string;
  sectionName: string;
  editedAgo: string;
  message: string;
};

export const builderPublishDialog: BuilderPublishDialogState = {
  version: 12,
  previousVersion: 11,
  domain: "dental.clinic.vn",
  rollbackDays: 30
};

export const builderPublishChanges: BuilderPublishChange[] = [
  {
    id: "hero-headline",
    marker: "+",
    text: "Khối giới thiệu đầu trang: cập nhật tiêu đề và đường dẫn nút đặt lịch",
    tone: "success"
  },
  {
    id: "slider-images",
    marker: "~",
    text: "Slider trang chủ: cập nhật 3 ảnh banner mới",
    tone: "info"
  },
  {
    id: "promotions-hidden",
    marker: "-",
    text: "Khối Ưu đãi khuyến mãi đã được tạm ẩn",
    tone: "neutral"
  }
];

export const builderConflictState: BuilderConflictState = {
  editorName: "Linh",
  sectionName: "Slider trang chủ",
  editedAgo: "2 phút trước",
  message: "Bạn đang xem bản cũ hơn. Hãy tải lại phiên bản mới nhất hoặc chọn Ghi đè để giữ thay đổi của bạn."
};
