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
  fieldType: "text" | "textarea" | "url" | "upload" | "toggle";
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
  clinicName: "Phòng Khám Răng Hàm Mặt Hà Đông",
  statusLabel: "Bản nháp · đã lưu 12s",
  footerSavedLabel: "Đã lưu lúc 14:32 (autosave 800ms debounce)",
  conflictLabel: "Linh đang sửa Slider"
} as const;

export const builderConflictBanner: BuilderConflictBannerState = {
  code: "409",
  editorName: "Linh",
  sectionName: "Slider",
  actionLabel: "update section",
  message: "Conflict 409 từ /sections/slider/update. Refresh để lấy bản mới hoặc Override để giữ thay đổi local."
};

export const builderBreakpoints: readonly BuilderBreakpoint[] = [
  { id: "mobile", icon: "📱", label: "Mobile" },
  { id: "tablet", icon: "💻", label: "Tablet" },
  { id: "desktop", icon: "🖥", label: "Desktop" }
] as const;

export const builderZoomLevels = ["50%", "75%", "100%", "Fit"] as const;

export const builderSections: readonly BuilderSection[] = [
  { id: "hero", icon: "🎯", label: "Hero", isVisible: true },
  { id: "slider", icon: "🖼", label: "Slider", isVisible: true },
  { id: "specialties", icon: "🩺", label: "Specialties", isVisible: true },
  { id: "doctors", icon: "👨‍⚕️", label: "Doctors", isVisible: true },
  { id: "services", icon: "📋", label: "Services", isVisible: true },
  { id: "testimonials", icon: "💬", label: "Testimonials", isVisible: true },
  { id: "faq", icon: "❓", label: "FAQ", isVisible: true },
  { id: "footer", icon: "📍", label: "Footer", isVisible: true }
] as const;

export const builderInspectorTabs: readonly BuilderInspectorTab[] = [
  { id: "brand", label: "Brand" },
  { id: "content", label: "Content" },
  { id: "layout", label: "Layout" },
  { id: "advanced", label: "Advanced" }
] as const;

const heroFields: readonly BuilderInspectorField[] = [
  {
    label: "Headline",
    value: "Phòng khám răng hàm mặt hiện đại tại Hà Đông",
    fieldType: "textarea"
  },
  {
    label: "Sub headline",
    value: "8 bác sĩ chuyên khoa · Đã phục vụ 2.400+ khách hàng",
    fieldType: "textarea"
  },
  { label: "CTA label", value: "Đặt lịch ngay", fieldType: "text" },
  { label: "CTA URL", value: "/booking", fieldType: "url" },
  { label: "Hero image", value: "Drop AVIF/WebP · Max 2MB", fieldType: "upload" },
  { label: "Alt text (a11y bắt buộc)", value: "Bác sĩ và bệnh nhân tại phòng khám", fieldType: "text" },
  { label: "Reduced motion preview", value: "Off", fieldType: "toggle" }
] as const;

export function getBuilderInspectorFields(sectionId: BuilderSectionId): readonly BuilderInspectorField[] {
  if (sectionId === "hero") {
    return heroFields;
  }

  return [
    { label: "Section title", value: builderSections.find((section) => section.id === sectionId)?.label ?? "Section", fieldType: "text" },
    { label: "Visibility", value: "Visible on public website", fieldType: "toggle" },
    { label: "Anchor URL", value: `#${sectionId}`, fieldType: "url" }
  ] as const;
}

export function getBuilderPreviewServices(): readonly BuilderPreviewService[] {
  return [
    { icon: "🦷", label: "Tẩy trắng răng" },
    { icon: "😬", label: "Niềng răng" },
    { icon: "🔩", label: "Implant" },
    { icon: "🔧", label: "Trám răng" },
    { icon: "🩺", label: "Chữa tủy" },
    { icon: "✨", label: "Nhổ răng khôn" }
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
