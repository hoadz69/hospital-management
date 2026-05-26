export type BuilderContentPage = {
  id: string;
  label: string;
  isSelected: boolean;
};

export type BuilderNavigationVisibility = {
  nav: boolean;
  footer: boolean;
  hidden: boolean;
};

export type BuilderNavigationRow = {
  id: string;
  label: string;
  level: 0 | 1;
  visibility: BuilderNavigationVisibility;
};

export type BuilderNavigationVisibilityTarget = keyof BuilderNavigationVisibility;

export type BuilderPublishHistoryRow = {
  id: string;
  versionLabel: string;
  publishedAt: string;
  actor: string;
  summary: string;
  isLive: boolean;
  canRestore: boolean;
};

export type BuilderPublishHistoryDiffRow = {
  id: string;
  label: string;
  before: string;
  after: string;
};

export type BuilderPublishHistoryAction = "diff" | "rollback" | "export";

export type BuilderPublishHistoryDataSource = "api" | "mock";

export const builderContentPages: readonly BuilderContentPage[] = [
  { id: "home", label: "Home", isSelected: true },
  { id: "services", label: "Services", isSelected: false },
  { id: "doctors", label: "Doctors", isSelected: false },
  { id: "about", label: "About", isSelected: false },
  { id: "contact", label: "Contact", isSelected: false },
  { id: "faq", label: "FAQ", isSelected: false },
  { id: "blog", label: "Blog", isSelected: false },
  { id: "privacy", label: "Privacy policy", isSelected: false }
] as const;

export const builderNavigationRows: readonly BuilderNavigationRow[] = [
  {
    id: "home",
    label: "Home",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "services",
    label: "Services",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "cardiology",
    label: "Tim mạch",
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "dermatology",
    label: "Da liễu",
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "pediatrics",
    label: "Nhi khoa",
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "doctors",
    label: "Doctors",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "about",
    label: "About",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "blog",
    label: "Blog",
    level: 0,
    visibility: { nav: false, footer: true, hidden: false }
  },
  {
    id: "privacy",
    label: "Privacy policy",
    level: 0,
    visibility: { nav: false, footer: false, hidden: true }
  }
] as const;

export const builderPublishHistoryRows: readonly BuilderPublishHistoryRow[] = [
  {
    id: "live",
    versionLabel: "LIVE",
    publishedAt: "2026-05-10 14:32",
    actor: "Mai (Admin)",
    summary: "Cập nhật slider hero + thêm 2 dịch vụ mới",
    isLive: true,
    canRestore: false
  },
  {
    id: "v23",
    versionLabel: "v23",
    publishedAt: "2026-05-09 10:18",
    actor: "Mai (Admin)",
    summary: "Áp dụng template Dermatology Studio (Style Only)",
    isLive: false,
    canRestore: true
  },
  {
    id: "v22",
    versionLabel: "v22",
    publishedAt: "2026-05-07 16:45",
    actor: "Hoa (Editor)",
    summary: "Sửa text hero + đổi favicon",
    isLive: false,
    canRestore: true
  },
  {
    id: "v21",
    versionLabel: "v21",
    publishedAt: "2026-05-05 09:22",
    actor: "Mai (Admin)",
    summary: "Thêm bác sĩ Hà vào doctor list",
    isLive: false,
    canRestore: true
  },
  {
    id: "v20",
    versionLabel: "v20",
    publishedAt: "2026-05-03 11:10",
    actor: "Mai (Admin)",
    summary: "Thêm subdomain custom clinic-saigon.vn",
    isLive: false,
    canRestore: true
  }
] as const;

export const builderPublishRetentionNote =
  "Retention: 90 day rolling window. Rollback restore chỉ bật cho snapshot có dữ liệu restorable và không phải bản LIVE hiện tại.";

const builderPublishHistoryDiffRows: Record<string, readonly BuilderPublishHistoryDiffRow[]> = {
  live: [
    {
      id: "hero-slider",
      label: "Hero slider",
      before: "Slider cũ: Health check tổng quát",
      after: "Slider live: Tim mạch chuyên sâu + CTA đặt lịch"
    },
    {
      id: "services",
      label: "Services",
      before: "7 dịch vụ công khai",
      after: "9 dịch vụ công khai, thêm Da liễu và Nhi khoa"
    }
  ],
  v23: [
    {
      id: "template",
      label: "Template",
      before: "Family Clinic layout",
      after: "Dermatology Studio style only"
    },
    {
      id: "palette",
      label: "Brand tokens",
      before: "Teal primary + coral accent",
      after: "Dermatology palette, giữ nguyên content"
    }
  ],
  v22: [
    {
      id: "hero-copy",
      label: "Hero copy",
      before: "Chăm sóc sức khỏe toàn diện",
      after: "Đặt lịch khám nhanh trong 60 giây"
    },
    {
      id: "favicon",
      label: "Favicon",
      before: "Default clinic mark",
      after: "Custom medicare-demo icon"
    }
  ],
  v21: [
    {
      id: "doctor-list",
      label: "Doctor list",
      before: "3 bác sĩ hiển thị",
      after: "4 bác sĩ hiển thị, thêm BS Hà"
    },
    {
      id: "profile-link",
      label: "Profile link",
      before: "Không có profile công khai",
      after: "Có thẻ doctor profile trong navigation"
    }
  ],
  v20: [
    {
      id: "domain",
      label: "Custom domain",
      before: "medicare-demo.clinicos.local",
      after: "clinic-saigon.vn pending DNS verify"
    },
    {
      id: "seo",
      label: "SEO canonical",
      before: "Subdomain canonical",
      after: "Custom domain canonical queued"
    }
  ]
};

export function getBuilderPublishHistoryDiffRows(
  rowId: string
): readonly BuilderPublishHistoryDiffRow[] {
  return builderPublishHistoryDiffRows[rowId] ?? [];
}

export function getBuilderPublishHistoryActionMessage(
  row: BuilderPublishHistoryRow,
  action: BuilderPublishHistoryAction
) {
  if (action === "diff") {
    return `Diff preview ${row.versionLabel}: side-by-side content/style snapshot từ Website CMS khi API khả dụng.`;
  }

  if (action === "rollback") {
    return row.canRestore
      ? `Rollback ${row.versionLabel}: restore content + style trong một atomic transaction khi API khả dụng.`
      : `Rollback ${row.versionLabel}: snapshot hiện tại hoặc thiếu dữ liệu restore nên chỉ xem diff.`;
  }

  return `Export log ${row.versionLabel}: CSV đã được tạo từ publish history hiện đang load; audit export API ghi nhận khi runtime khả dụng.`;
}

function escapeCsvCell(value: string): string {
  const normalized = value.replace(/\r?\n/g, " ").trim();
  if (!/[",]/.test(normalized)) {
    return normalized;
  }

  return `"${normalized.replace(/"/g, '""')}"`;
}

export function buildBuilderPublishHistoryCsv(rows: readonly BuilderPublishHistoryRow[]): string {
  const csvRows = [
    ["Version", "Published at", "Actor", "Summary", "Live"],
    ...rows.map((row) => [
      row.versionLabel,
      row.publishedAt,
      row.actor,
      row.summary,
      row.isLive ? "yes" : "no"
    ])
  ];

  return csvRows.map((row) => row.map(escapeCsvCell).join(",")).join("\n");
}

export function buildBuilderPublishHistoryExportFileName(source: BuilderPublishHistoryDataSource): string {
  return `website-publish-history-${source}.csv`;
}

export function getBuilderNavigationVisibilityCounts(rows: readonly BuilderNavigationRow[] = builderNavigationRows) {
  return rows.reduce(
    (counts, row) => ({
      nav: counts.nav + (row.visibility.nav ? 1 : 0),
      footer: counts.footer + (row.visibility.footer ? 1 : 0),
      hidden: counts.hidden + (row.visibility.hidden ? 1 : 0)
    }),
    { nav: 0, footer: 0, hidden: 0 }
  );
}

export function getBuilderNavigationVisibility(
  target: BuilderNavigationVisibilityTarget
): BuilderNavigationVisibility {
  return {
    nav: target === "nav",
    footer: target === "footer",
    hidden: target === "hidden"
  };
}
