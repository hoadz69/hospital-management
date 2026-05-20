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
};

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
    isLive: true
  },
  {
    id: "v23",
    versionLabel: "v23",
    publishedAt: "2026-05-09 10:18",
    actor: "Mai (Admin)",
    summary: "Áp dụng template Dermatology Studio (Style Only)",
    isLive: false
  },
  {
    id: "v22",
    versionLabel: "v22",
    publishedAt: "2026-05-07 16:45",
    actor: "Hoa (Editor)",
    summary: "Sửa text hero + đổi favicon",
    isLive: false
  },
  {
    id: "v21",
    versionLabel: "v21",
    publishedAt: "2026-05-05 09:22",
    actor: "Mai (Admin)",
    summary: "Thêm bác sĩ Hà vào doctor list",
    isLive: false
  },
  {
    id: "v20",
    versionLabel: "v20",
    publishedAt: "2026-05-03 11:10",
    actor: "Mai (Admin)",
    summary: "Thêm subdomain custom clinic-saigon.vn",
    isLive: false
  }
] as const;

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
