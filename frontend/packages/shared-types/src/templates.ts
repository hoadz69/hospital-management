export type TemplateSummary = {
  templateKey: string;
  name: string;
  specialty: string;
  previewImageUrl: string;
  supportedModes: string[];
};

export type TemplateList = {
  items: TemplateSummary[];
};
