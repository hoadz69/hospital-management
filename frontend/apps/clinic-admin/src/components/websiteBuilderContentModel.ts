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
  { id: "home", label: "Trang chủ", isSelected: true },
  { id: "services", label: "Dịch vụ", isSelected: false },
  { id: "doctors", label: "Đội ngũ bác sĩ", isSelected: false },
  { id: "about", label: "Giới thiệu", isSelected: false },
  { id: "contact", label: "Liên hệ", isSelected: false },
  { id: "faq", label: "Câu hỏi thường gặp", isSelected: false },
  { id: "blog", label: "Tin tức sức khỏe", isSelected: false },
  { id: "privacy", label: "Chính sách bảo mật", isSelected: false }
] as const;

export const builderNavigationRows: readonly BuilderNavigationRow[] = [
  {
    id: "home",
    label: "Trang chủ",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "services",
    label: "Dịch vụ",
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
    label: "Đội ngũ bác sĩ",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "about",
    label: "Giới thiệu",
    level: 0,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "blog",
    label: "Tin tức sức khỏe",
    level: 0,
    visibility: { nav: false, footer: true, hidden: false }
  },
  {
    id: "privacy",
    label: "Chính sách bảo mật",
    level: 0,
    visibility: { nav: false, footer: false, hidden: true }
  }
] as const;

export const builderPublishHistoryRows: readonly BuilderPublishHistoryRow[] = [
  {
    id: "live",
    versionLabel: "Đang hiển thị",
    publishedAt: "10/05/2026 14:32",
    actor: "Mai (Quản trị viên)",
    summary: "Cập nhật banner trang chủ và bổ sung 2 dịch vụ mới",
    isLive: true,
    canRestore: false
  },
  {
    id: "v23",
    versionLabel: "v23",
    publishedAt: "09/05/2026 10:18",
    actor: "Mai (Quản trị viên)",
    summary: "Áp dụng giao diện mẫu Chuyên khoa Da liễu (Chỉ đổi giao diện)",
    isLive: false,
    canRestore: true
  },
  {
    id: "v22",
    versionLabel: "v22",
    publishedAt: "07/05/2026 16:45",
    actor: "Hoa (Biên tập viên)",
    summary: "Cập nhật nội dung đầu trang và biểu tượng trang web",
    isLive: false,
    canRestore: true
  },
  {
    id: "v21",
    versionLabel: "v21",
    publishedAt: "05/05/2026 09:22",
    actor: "Mai (Quản trị viên)",
    summary: "Bổ sung BS. Hà vào danh sách đội ngũ bác sĩ",
    isLive: false,
    canRestore: true
  },
  {
    id: "v20",
    versionLabel: "v20",
    publishedAt: "03/05/2026 11:10",
    actor: "Mai (Quản trị viên)",
    summary: "Liên kết tên miền riêng thucphamthuytrang.site",
    isLive: false,
    canRestore: true
  }
] as const;

export const builderPublishRetentionNote =
  "Lưu trữ & khôi phục phiên bản trong 30 ngày gần nhất. Chỉ hỗ trợ khôi phục các phiên bản đã lưu bản sao đầy đủ.";

const builderPublishHistoryDiffRows: Record<string, readonly BuilderPublishHistoryDiffRow[]> = {
  live: [
    {
      id: "hero-slider",
      label: "Biểu ngữ đầu trang",
      before: "Biểu ngữ cũ: Gói khám sức khỏe tổng quát",
      after: "Biểu ngữ mới: Tim mạch chuyên sâu kèm nút đặt lịch"
    },
    {
      id: "services",
      label: "Dịch vụ khám",
      before: "7 dịch vụ công khai",
      after: "9 dịch vụ công khai, bổ sung Da liễu và Nhi khoa"
    }
  ],
  v23: [
    {
      id: "template",
      label: "Giao diện mẫu",
      before: "Bố cục Phòng khám Gia đình",
      after: "Áp dụng màu sắc giao diện Da liễu"
    },
    {
      id: "palette",
      label: "Bảng màu thương hiệu",
      before: "Xanh ngọc chủ đạo và màu cam nhấn",
      after: "Bảng màu y khoa hiện đại, giữ nguyên nội dung"
    }
  ],
  v22: [
    {
      id: "hero-copy",
      label: "Nội dung đầu trang",
      before: "Chăm sóc sức khỏe toàn diện",
      after: "Đặt lịch khám nhanh trong 60 giây"
    },
    {
      id: "favicon",
      label: "Biểu tượng tab (Favicon)",
      before: "Biểu tượng phòng khám mặc định",
      after: "Biểu tượng thương hiệu tùy chỉnh"
    }
  ],
  v21: [
    {
      id: "doctor-list",
      label: "Danh sách bác sĩ",
      before: "3 bác sĩ hiển thị",
      after: "4 bác sĩ hiển thị, thêm BS Hà"
    },
    {
      id: "profile-link",
      label: "Liên kết hồ sơ",
      before: "Chưa có trang hồ sơ công khai",
      after: "Đã thêm trang đội ngũ bác sĩ trên menu"
    }
  ],
  v20: [
    {
      id: "domain",
      label: "Tên miền riêng",
      before: "mat-anh-sang.clinicos.vn",
      after: "thucphamthuytrang.site (đã xác minh DNS & SSL)"
    },
    {
      id: "seo",
      label: "Đường dẫn chuẩn SEO",
      before: "Tên miền phụ mặc định",
      after: "Đã cấu hình tên miền riêng chính thức"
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
    return `Đang xem so sánh chi tiết thay đổi của phiên bản ${row.versionLabel}.`;
  }

  if (action === "rollback") {
    return row.canRestore
      ? `Khôi phục phiên bản ${row.versionLabel}: khôi phục đồng bộ nội dung và giao diện.`
      : `Phiên bản ${row.versionLabel} đang là bản hiển thị trực tiếp hoặc chưa có bản sao khôi phục.`;
  }

  return `Đã xuất nhật ký phiên bản ${row.versionLabel} ra tệp CSV.`;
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

/**
 * Chuẩn hóa trạng thái hiển thị của một mục điều hướng để không bao giờ mâu thuẫn
 * giữa Tạm ẩn và Thanh menu / Chân trang.
 */
export function sanitizeBuilderNavigationVisibility(
  visibility: BuilderNavigationVisibility,
  isLockedHome = false
): BuilderNavigationVisibility {
  if (isLockedHome) {
    return {
      nav: true,
      footer: Boolean(visibility.footer),
      hidden: false
    };
  }

  if (visibility.hidden) {
    return {
      nav: false,
      footer: false,
      hidden: true
    };
  }

  const nav = Boolean(visibility.nav);
  const footer = Boolean(visibility.footer);

  if (!nav && !footer) {
    return {
      nav: false,
      footer: false,
      hidden: true
    };
  }

  return {
    nav,
    footer,
    hidden: false
  };
}

/**
 * Chuyển đổi vị trí hiển thị cho mục điều hướng:
 * - Thanh menu và Chân trang có thể bật đồng thời hoặc riêng lẻ.
 * - Khi bật Tạm ẩn sẽ tự tắt cả Thanh menu và Chân trang.
 * - Khi bật Thanh menu hoặc Chân trang sẽ tự tắt Tạm ẩn.
 * - Nếu tắt cả Thanh menu và Chân trang sẽ tự chuyển về Tạm ẩn.
 */
export function toggleBuilderNavigationVisibility(
  current: BuilderNavigationVisibility,
  target: BuilderNavigationVisibilityTarget,
  isLockedHome = false
): BuilderNavigationVisibility {
  const safeCurrent = sanitizeBuilderNavigationVisibility(current, isLockedHome);

  if (isLockedHome) {
    if (target === "footer") {
      return {
        nav: true,
        footer: !safeCurrent.footer,
        hidden: false
      };
    }
    return {
      nav: true,
      footer: safeCurrent.footer,
      hidden: false
    };
  }

  if (target === "hidden") {
    if (safeCurrent.hidden) {
      return { nav: true, footer: false, hidden: false };
    }
    return { nav: false, footer: false, hidden: true };
  }

  if (target === "nav") {
    const nextNav = !safeCurrent.nav;
    if (nextNav) {
      return { nav: true, footer: safeCurrent.footer, hidden: false };
    }
    return safeCurrent.footer
      ? { nav: false, footer: true, hidden: false }
      : { nav: false, footer: false, hidden: true };
  }

  const nextFooter = !safeCurrent.footer;
  if (nextFooter) {
    return { nav: safeCurrent.nav, footer: true, hidden: false };
  }
  return safeCurrent.nav
    ? { nav: true, footer: false, hidden: false }
    : { nav: false, footer: false, hidden: true };
}
