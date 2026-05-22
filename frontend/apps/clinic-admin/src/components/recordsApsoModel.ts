export type RecordsApsoSectionTone = "danger" | "success" | "neutral" | "info";

export type RecordsApsoSection = {
  key: "assessment" | "plan" | "subjective" | "objective";
  marker: "A" | "P" | "S" | "O";
  title: string;
  helper: string;
  body?: string;
  collapsed: boolean;
  tone: RecordsApsoSectionTone;
};

export type RecordsApsoAttachment = {
  id: string;
  label: string;
};

const expandedBodyBySectionKey: Partial<Record<RecordsApsoSection["key"], string>> = {
  subjective:
    "Bệnh nhân ghi nhận đau đầu nhẹ vào buổi sáng, thỉnh thoảng hồi hộp khi làm việc căng thẳng. Không đau ngực, không khó thở khi gắng sức nhẹ.",
  objective:
    "Mạch 78 lần/phút, huyết áp 145/92 mmHg sau nghỉ 5 phút. Tim đều, phổi thông khí rõ. ECG không ghi nhận ST-T bất thường, siêu âm tim EF 60%."
};

export const visitContext = {
  summary: "Khám tim mạch tổng quát · 10/05/2026 14:30 · BS Linh",
  patient: "BN Trần Thị B",
  statusLabel: "Visit completed" as const
};

export const recordsApsoAttachments: RecordsApsoAttachment[] = [
  { id: "ecg", label: "ECG_2026-05-10.pdf" },
  { id: "echo", label: "Echo_2026-05-10.jpg" }
];

export function buildRecordsApsoSections(): RecordsApsoSection[] {
  return [
    {
      key: "assessment",
      marker: "A",
      title: "Assessment",
      helper: "Đánh giá lâm sàng và chẩn đoán",
      body:
        "Tăng huyết áp giai đoạn 1 (BP 140-150/90-95). Không có dấu hiệu tổn thương cơ quan đích. ECG bình thường, EF 60% siêu âm. Risk stratification: thấp-trung bình.",
      collapsed: false,
      tone: "danger"
    },
    {
      key: "plan",
      marker: "P",
      title: "Plan",
      helper: "Kế hoạch điều trị và theo dõi",
      body:
        "Khởi đầu Amlodipine 5mg 1v/ngày sáng. Khuyến nghị giảm muối < 5g/ngày, tập thể dục 30p x 5 lần/tuần. Tái khám 4 tuần để đánh giá đáp ứng. Nếu BP > 140/90 sau 4 tuần -> tăng liều hoặc add thuốc thứ 2.",
      collapsed: false,
      tone: "success"
    },
    {
      key: "subjective",
      marker: "S",
      title: "S — Subjective",
      helper: "Lời kể bệnh nhân, triệu chứng chủ quan",
      collapsed: true,
      tone: "neutral"
    },
    {
      key: "objective",
      marker: "O",
      title: "O — Objective",
      helper: "Kết quả khám và xét nghiệm khách quan",
      collapsed: true,
      tone: "info"
    }
  ];
}

export function createRecordsApsoDraft(sections: readonly RecordsApsoSection[]): RecordsApsoSection[] {
  return sections.map((section) => ({ ...section }));
}

export function expandRecordsApsoSection(
  sections: readonly RecordsApsoSection[],
  sectionKey: RecordsApsoSection["key"]
): RecordsApsoSection[] {
  return sections.map((section) =>
    section.key === sectionKey
      ? {
          ...section,
          collapsed: false,
          body: section.body ?? expandedBodyBySectionKey[section.key] ?? section.helper
        }
      : { ...section }
  );
}
