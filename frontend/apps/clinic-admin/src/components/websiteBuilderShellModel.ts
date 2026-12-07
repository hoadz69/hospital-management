export type BuilderBreakpointId = "mobile" | "tablet" | "desktop";
export type BuilderInspectorTabId = "brand" | "content" | "layout" | "advanced";
export type BuilderSectionId =
  | "hero"
  | "slider"
  | "specialties"
  | "doctors"
  | "services"
  | "testimonials"
  | "faq"
  | "footer";
export type BuilderSectionMoveDirection = "up" | "down";

export type BuilderSection = {
  id: BuilderSectionId;
  icon: string;
  label: string;
  isVisible: boolean;
};

export type BuilderShellPanelId = "sections" | "properties";

export type BuilderShellLayoutState = {
  isSectionRailCollapsed: boolean;
  isPropertyPanelCollapsed: boolean;
};

export type BuilderBreakpoint = {
  id: BuilderBreakpointId;
  icon: string;
  label: string;
};

export type BuilderInspectorTab = {
  id: BuilderInspectorTabId;
  label: string;
};

export type BuilderInspectorField = {
  label: string;
  value: string;
  fieldType: "text" | "textarea" | "url" | "upload" | "toggle" | "color";
  tokenName?: string;
};

export type BuilderPreviewService = {
  icon: string;
  label: string;
};

export type BuilderConflictBannerState = {
  code: "409";
  editorName: string;
  sectionName: string;
  actionLabel: string;
  message: string;
};

export const builderTopbarState = {
  clinicName: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
  statusLabel: "Bản nháp · đã lưu 12 giây trước",
  footerSavedLabel: "Tự động lưu lúc 14:32",
  conflictLabel: "Nhân sự khác đang chỉnh sửa Biểu ngữ đầu trang"
} as const;

export const builderConflictBanner: BuilderConflictBannerState = {
  code: "409",
  editorName: "Linh",
  sectionName: "Biểu ngữ đầu trang",
  actionLabel: "cập nhật khối nội dung",
  message: "Phát hiện xung đột cập nhật đồng thời. Nhấn Tải lại để lấy bản mới nhất hoặc Ghi đè để giữ thay đổi hiện tại."
};

export const builderBreakpoints: readonly BuilderBreakpoint[] = [
  { id: "mobile", icon: "mobile", label: "Điện thoại" },
  { id: "tablet", icon: "tablet", label: "Máy tính bảng" },
  { id: "desktop", icon: "desktop", label: "Máy tính" }
] as const;

export const builderZoomLevels = ["50%", "75%", "100%", "Fit"] as const;

export const builderSections: readonly BuilderSection[] = [
  { id: "hero", icon: "hero", label: "Trang đầu & Giới thiệu", isVisible: true },
  { id: "slider", icon: "slider", label: "Biểu ngữ đầu trang", isVisible: true },
  { id: "specialties", icon: "specialties", label: "Chuyên khoa", isVisible: true },
  { id: "doctors", icon: "doctors", label: "Đội ngũ bác sĩ", isVisible: true },
  { id: "services", icon: "services", label: "Dịch vụ nổi bật", isVisible: true },
  { id: "testimonials", icon: "testimonials", label: "Cảm nhận bệnh nhân", isVisible: true },
  { id: "faq", icon: "faq", label: "Câu hỏi thường gặp", isVisible: true },
  { id: "footer", icon: "footer", label: "Liên hệ & Chỉ đường", isVisible: true }
] as const;

export const builderInspectorTabs: readonly BuilderInspectorTab[] = [
  { id: "content", label: "Nội dung" },
  { id: "brand", label: "Thương hiệu" },
  { id: "layout", label: "Bố cục" },
  { id: "advanced", label: "Nâng cao" }
] as const;

const heroFields: readonly BuilderInspectorField[] = [
  {
    label: "Tiêu đề chính",
    value: "Phòng khám Đa khoa chuẩn y khoa tại TP.HCM",
    fieldType: "textarea"
  },
  {
    label: "Mô tả ngắn",
    value: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm · Đã phục vụ hơn 2.400 bệnh nhân",
    fieldType: "textarea"
  },
  { label: "Nhãn nút kêu gọi", value: "Đặt lịch ngay", fieldType: "text" },
  { label: "Đường dẫn nút", value: "/booking", fieldType: "url" },
  { label: "Ảnh đại diện", value: "Tải ảnh WebP/PNG · Tối đa 2MB", fieldType: "upload" },
  { label: "Mô tả ảnh (hỗ trợ tiếp cận)", value: "Bác sĩ tư vấn bệnh nhân tại phòng khám", fieldType: "text" },
  { label: "Giảm hiệu ứng chuyển động", value: "Tắt", fieldType: "toggle" }
] as const;

const brandFields: readonly BuilderInspectorField[] = [
  {
    label: "Màu chủ đạo",
    value: "var(--color-brand-primary)",
    fieldType: "color",
    tokenName: "--color-brand-primary"
  },
  {
    label: "Màu phụ trợ",
    value: "var(--color-brand-accent)",
    fieldType: "color",
    tokenName: "--color-brand-accent"
  },
  { label: "Logo thương hiệu", value: "Logo nền sáng · 240x96", fieldType: "upload" },
  { label: "Phông chữ tiêu đề", value: "Be Vietnam Pro / Đậm", fieldType: "text" },
  { label: "Phông chữ nội dung", value: "Be Vietnam Pro / Thường", fieldType: "text" }
] as const;

const layoutFields: readonly BuilderInspectorField[] = [
  { label: "Chiều rộng tối đa", value: "1180px", fieldType: "text" },
  { label: "Khoảng cách lề khối", value: "56px trên · 48px hai bên", fieldType: "text" },
  { label: "Bố cục cột", value: "3 thẻ trên máy tính", fieldType: "text" },
  { label: "Xếp dọc trên điện thoại", value: "Bật", fieldType: "toggle" }
] as const;

const advancedFields: readonly BuilderInspectorField[] = [
  { label: "Đường dẫn neo (Anchor)", value: "#hero", fieldType: "url" },
  { label: "Sự kiện theo dõi", value: "hero_cta_click", fieldType: "text" },
  { label: "CSS tùy chỉnh", value: "Khả dụng từ gói Tăng trưởng trở lên", fieldType: "textarea" },
  { label: "Lập chỉ mục tìm kiếm", value: "Cho phép", fieldType: "toggle" }
] as const;

export function getBuilderInspectorFields(
  sectionId: BuilderSectionId,
  tabId: BuilderInspectorTabId = "content"
): readonly BuilderInspectorField[] {
  if (tabId === "brand") {
    return brandFields;
  }

  if (tabId === "layout") {
    return layoutFields;
  }

  if (tabId === "advanced") {
    return [
      { label: "Đường dẫn neo (Anchor)", value: `#${sectionId}`, fieldType: "url" },
      ...advancedFields.slice(1)
    ] as const;
  }

  if (sectionId === "hero") {
    return heroFields;
  }

  return [
    { label: "Tiêu đề khối", value: builderSections.find((section) => section.id === sectionId)?.label ?? "Khối nội dung", fieldType: "text" },
    { label: "Hiển thị công khai", value: "Hiển thị trên Website phòng khám", fieldType: "toggle" },
    { label: "Đường dẫn neo (Anchor)", value: `#${sectionId}`, fieldType: "url" }
  ] as const;
}

export function getBuilderPreviewServices(): readonly BuilderPreviewService[] {
  return [
    { icon: "sparkle", label: "Khám tổng quát" },
    { icon: "stethoscope", label: "Nội khoa chuyên sâu" },
    { icon: "heart-pulse", label: "Tim mạch & Huyết áp" },
    { icon: "shield", label: "Khám Nhi khoa" },
    { icon: "activity", label: "Siêu âm & Xét nghiệm" },
    { icon: "star", label: "Tư vấn dinh dưỡng" }
  ] as const;
}

export function getMovedBuilderSectionIds(
  sectionIds: readonly BuilderSectionId[],
  sectionId: BuilderSectionId,
  direction: BuilderSectionMoveDirection
): BuilderSectionId[] {
  const currentIndex = sectionIds.indexOf(sectionId);
  if (currentIndex < 0) {
    return [...sectionIds];
  }

  const targetIndex = direction === "up" ? currentIndex - 1 : currentIndex + 1;
  if (targetIndex < 0 || targetIndex >= sectionIds.length) {
    return [...sectionIds];
  }

  const nextSectionIds = [...sectionIds];
  [nextSectionIds[currentIndex], nextSectionIds[targetIndex]] = [
    nextSectionIds[targetIndex],
    nextSectionIds[currentIndex]
  ];

  return nextSectionIds;
}

export function createBuilderSectionVisibilityDraft(sections: readonly BuilderSection[]): BuilderSection[] {
  return sections.map((section) => ({ ...section }));
}

export function getVisibleBuilderSectionIds(sections: readonly BuilderSection[]): BuilderSectionId[] {
  return sections.filter((section) => section.isVisible).map((section) => section.id);
}

export function toggleBuilderSectionVisibility(
  sections: readonly BuilderSection[],
  sectionId: BuilderSectionId
): BuilderSection[] {
  return sections.map((section) =>
    section.id === sectionId ? { ...section, isVisible: !section.isVisible } : { ...section }
  );
}

export function createBuilderShellLayoutState(): BuilderShellLayoutState {
  return {
    isSectionRailCollapsed: false,
    isPropertyPanelCollapsed: false
  };
}

export function toggleBuilderShellPanel(
  state: BuilderShellLayoutState,
  panelId: BuilderShellPanelId
): BuilderShellLayoutState {
  return panelId === "sections"
    ? { ...state, isSectionRailCollapsed: !state.isSectionRailCollapsed }
    : { ...state, isPropertyPanelCollapsed: !state.isPropertyPanelCollapsed };
}
