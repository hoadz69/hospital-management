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
    title: "Apply Full Template",
    description: "Đổi style + content + layout. Override toàn bộ tuỳ chỉnh hiện tại.",
    badge: "⚠ Override custom changes",
    tone: "danger",
    recommended: false,
    actionLabel: "Áp dụng Full Template →"
  },
  {
    id: defaultTemplateApplyMode,
    title: "Apply Style Only",
    description: "Đổi color + typography + spacing. Giữ nguyên content (services, doctors, pages).",
    badge: "🛡 An toàn — Recommended",
    tone: "success",
    recommended: true,
    actionLabel: "Áp dụng Style Only →"
  },
  {
    id: "content",
    title: "Apply Content Only",
    description: "Nạp content mẫu (sample services, doctors, slider). Giữ nguyên style hiện tại.",
    badge: "ℹ Sample data — chỉnh sau khi áp dụng",
    tone: "info",
    recommended: false,
    actionLabel: "Áp dụng Content Only →"
  }
] as const satisfies readonly TemplateApplyModeDefinition[];
