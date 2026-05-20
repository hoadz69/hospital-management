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
    text: "Hero: cập nhật headline và CTA URL",
    tone: "success"
  },
  {
    id: "slider-images",
    marker: "~",
    text: "Slider: đổi 3 ảnh mới",
    tone: "info"
  },
  {
    id: "promotions-hidden",
    marker: "-",
    text: "Section 'Promotions' đã ẩn",
    tone: "neutral"
  }
];

export const builderConflictState: BuilderConflictState = {
  editorName: "Linh",
  sectionName: "Slider",
  editedAgo: "2 phút trước",
  message: "Bạn đang xem bản cũ. Refresh để load bản mới hoặc Override để giữ thay đổi của bạn."
};
