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

const brandFields: readonly BuilderInspectorField[] = [
  {
    label: "Primary color",
    value: "var(--color-brand-primary)",
    fieldType: "color",
    tokenName: "--color-brand-primary"
  },
  {
    label: "Secondary color",
    value: "var(--color-brand-accent)",
    fieldType: "color",
    tokenName: "--color-brand-accent"
  },
  { label: "Logo asset", value: "Light logo · 240x96", fieldType: "upload" },
  { label: "Heading font", value: "Inter / Semi Bold", fieldType: "text" },
  { label: "Body font", value: "Inter / Regular", fieldType: "text" }
] as const;

const layoutFields: readonly BuilderInspectorField[] = [
  { label: "Max content width", value: "1180px", fieldType: "text" },
  { label: "Section padding", value: "56px top · 48px sides", fieldType: "text" },
  { label: "Column layout", value: "3 cards on desktop", fieldType: "text" },
  { label: "Stack on mobile", value: "On", fieldType: "toggle" }
] as const;

const advancedFields: readonly BuilderInspectorField[] = [
  { label: "Anchor URL", value: "#hero", fieldType: "url" },
  { label: "Analytics event", value: "hero_cta_click", fieldType: "text" },
  { label: "Custom CSS", value: "Locked by plan · request Growth upgrade", fieldType: "textarea" },
  { label: "Search indexing", value: "Visible", fieldType: "toggle" }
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
      { label: "Anchor URL", value: `#${sectionId}`, fieldType: "url" },
      ...advancedFields.slice(1)
    ] as const;
  }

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
