export type TemplateSummary = {
  templateKey: string;
  name: string;
  specialty: string;
  previewImageUrl: string;
  supportedModes: string[];
};

export type TemplateDetail = TemplateSummary & {
  description: string;
  defaultModules: string[];
  themeTokens: Record<string, string>;
};

export type TemplateList = {
  items: TemplateSummary[];
};

export type TemplateApplyApiMode = "full" | "style-only" | "content-only";

export type TemplateApplyRequest = {
  templateKey: string;
  mode: TemplateApplyApiMode;
  requestedBy?: string;
};

export type TemplateApplyResponse = {
  tenantId: string;
  templateKey: string;
  mode: TemplateApplyApiMode;
  appliedAtUtc: string;
  appliedBy?: string | null;
  status: string;
};

export type ActiveTemplateResponse = {
  tenantId: string;
  templateKey: string;
  mode: TemplateApplyApiMode;
  appliedAtUtc: string;
};

export type TemplateDiffResponse = {
  tenantId: string;
  templateKey: string;
  mode: TemplateApplyApiMode;
  changedAreas: string[];
};
