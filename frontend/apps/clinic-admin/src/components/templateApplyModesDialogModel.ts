export type TemplateApplyMode = "full" | "style" | "content";

export type TemplateApplyModeDefinition = {
  id: TemplateApplyMode;
  title: string;
  description: string;
  badge: string;
  tone: "danger" | "success" | "info";
  recommended: boolean;
  actionLabel: string;
};

export const defaultTemplateApplyMode = "style" as const satisfies TemplateApplyMode;

export const templateApplyModes = [
  {
    id: "full",
    title: "Áp dụng toàn bộ mẫu",
    description: "Thay đổi đồng bộ màu sắc, bố cục và nội dung mẫu. Ghi đè toàn bộ tùy chỉnh hiện tại.",
    badge: "Ghi đè tùy chỉnh hiện có",
    tone: "danger",
    recommended: false,
    actionLabel: "Áp dụng toàn bộ mẫu"
  },
  {
    id: defaultTemplateApplyMode,
    title: "Chỉ đổi giao diện & màu sắc",
    description: "Cập nhật bảng màu, phông chữ và khoảng cách. Giữ nguyên dịch vụ, bác sĩ và nội dung hiện tại.",
    badge: "An toàn — Khuyên dùng",
    tone: "success",
    recommended: true,
    actionLabel: "Áp dụng giao diện"
  },
  {
    id: "content",
    title: "Chỉ nạp nội dung mẫu",
    description: "Nạp nội dung minh họa (dịch vụ, bác sĩ, biểu ngữ đầu trang mẫu). Giữ nguyên màu sắc thương hiệu hiện tại.",
    badge: "Dữ liệu mẫu — Có thể chỉnh sửa sau",
    tone: "info",
    recommended: false,
    actionLabel: "Nạp nội dung mẫu"
  }
] as const satisfies readonly TemplateApplyModeDefinition[];

function normalizeTemplateApplyMode(mode: string): TemplateApplyMode | null {
  if (mode === "style-only") {
    return "style";
  }

  if (mode === "content-only") {
    return "content";
  }

  if (mode === "full" || mode === "style" || mode === "content") {
    return mode;
  }

  return null;
}

export function getSupportedTemplateApplyModes(
  supportedModes: readonly string[] | undefined
): TemplateApplyModeDefinition[] {
  const normalizedModes = new Set(
    (supportedModes ?? [])
      .map(normalizeTemplateApplyMode)
      .filter((mode): mode is TemplateApplyMode => mode !== null)
  );

  const filteredModes = templateApplyModes.filter((mode) => normalizedModes.has(mode.id));
  return filteredModes.length > 0 ? [...filteredModes] : templateApplyModes.filter((mode) => mode.id === defaultTemplateApplyMode);
}

export function getDefaultSupportedTemplateApplyMode(supportedModes: readonly string[] | undefined): TemplateApplyMode {
  const supported = getSupportedTemplateApplyModes(supportedModes);
  if (supported.some((mode) => mode.id === defaultTemplateApplyMode)) {
    return defaultTemplateApplyMode;
  }

  return supported[0]?.id ?? defaultTemplateApplyMode;
}
