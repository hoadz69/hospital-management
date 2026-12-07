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
  domain: "thucphamthuytrang.site",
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
    text: "Biểu ngữ đầu trang: cập nhật 3 hình ảnh minh họa mới",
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
  sectionName: "Biểu ngữ đầu trang",
  editedAgo: "2 phút trước",
  message: "Bạn đang xem bản cũ hơn. Hãy tải lại phiên bản mới nhất hoặc chọn Ghi đè để giữ thay đổi của bạn."
};
