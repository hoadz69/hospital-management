import type {
  WebsitePublishDiff,
  WebsitePublishHistory,
  WebsitePublishHistoryExportResponse,
  WebsitePublishHistoryExportList,
  WebsitePublishRollbackHistory,
  WebsitePublishRollbackResponse,
  WebsitePublishRestoreResponse,
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest,
  WebsiteSlider
} from "@clinic-saas/shared-types";
import { mockTenant } from "@clinic-saas/shared-types";

export type WebsiteSettingsSnapshot = {
  settings: WebsiteSettings;
  sliders: WebsiteSlider[];
};

export function createMockWebsiteSettingsSnapshot(): WebsiteSettingsSnapshot {
  return {
    settings: {
      tenantId: mockTenant.id,
      themeKey: "clinic-growth",
      logoUrl: null,
      faviconUrl: null,
      brandColors: {
        primary: "var(--color-brand-primary)",
        secondary: "var(--color-brand-accent)",
        accent: "var(--color-brand-secondary)"
      },
      contactInfo: {
        phone: "1900 6688",
        email: mockTenant.contactEmail,
        address: "Tầng 6, tòa nhà MediCare, Quận 1",
        mapUrl: null
      },
      socialLinks: {},
      seoMeta: {
        title: mockTenant.clinicName,
        description: `Website chính thức của ${mockTenant.clinicName}.`,
        keywords: [mockTenant.specialty, "clinic", "booking"],
        ogImageUrl: null
      },
      customDomain: mockTenant.defaultDomainName,
      homepageModules: [
        {
          moduleKey: "intro",
          label: "Giới thiệu phòng khám",
          order: 1,
          isEnabled: true
        },
        {
          moduleKey: "services",
          label: "Dịch vụ nổi bật",
          order: 2,
          isEnabled: true
        },
        {
          moduleKey: "doctors",
          label: "Bác sĩ phụ trách",
          order: 3,
          isEnabled: true
        },
        {
          moduleKey: "articles",
          label: "Bài viết sức khỏe",
          order: 4,
          isEnabled: false
        }
      ],
      navigationItems: [
        {
          itemKey: "home",
          label: "Trang chủ",
          order: 1,
          level: 0,
          showInNav: true,
          showInFooter: false,
          isHidden: false
        },
        {
          itemKey: "services",
          label: "Dịch vụ",
          order: 2,
          level: 0,
          showInNav: true,
          showInFooter: false,
          isHidden: false
        },
        {
          itemKey: "doctors",
          label: "Đội ngũ bác sĩ",
          order: 3,
          level: 0,
          showInNav: true,
          showInFooter: false,
          isHidden: false
        },
        {
          itemKey: "blog",
          label: "Tin tức sức khỏe",
          order: 4,
          level: 0,
          showInNav: false,
          showInFooter: true,
          isHidden: false
        },
        {
          itemKey: "privacy",
          label: "Chính sách bảo mật",
          order: 5,
          level: 0,
          showInNav: false,
          showInFooter: false,
          isHidden: true
        }
      ],
      updatedAt: new Date().toISOString()
    },
    sliders: [
      {
        id: "slide-primary",
        tenantId: mockTenant.id,
        title: "Chăm sóc sức khỏe chủ động",
        subtitle: "Đặt lịch nhanh, nhắc hẹn tự động và theo dõi hồ sơ sau khám.",
        imageUrl: "/assets/clinic-slide-primary.webp",
        ctaText: "Đặt lịch khám",
        ctaUrl: "/booking",
        order: 1,
        isEnabled: true
      },
      {
        id: "slide-family",
        tenantId: mockTenant.id,
        title: "Gói khám tổng quát mùa hè",
        subtitle: "Ưu đãi cho gia đình và doanh nghiệp trong tháng này.",
        imageUrl: "/assets/clinic-slide-family.webp",
        ctaText: "Xem gói khám",
        ctaUrl: "/services",
        order: 2,
        isEnabled: true
      },
      {
        id: "slide-online",
        tenantId: mockTenant.id,
        title: "Tư vấn trực tuyến",
        subtitle: "Kết nối bác sĩ chuyên khoa trước khi đến phòng khám.",
        imageUrl: "/assets/clinic-slide-online.webp",
        ctaText: "Tư vấn ngay",
        ctaUrl: "/contact",
        order: 3,
        isEnabled: false
      }
    ]
  };
}

export function applyMockWebsiteSettingsUpdate(payload: WebsiteSettingsUpdateRequest): WebsiteSettings {
  return {
    ...createMockWebsiteSettingsSnapshot().settings,
    ...payload,
    updatedAt: new Date().toISOString()
  };
}

export function createMockWebsitePublishResponse(): WebsitePublishResponse {
  return {
    tenantId: mockTenant.id,
    status: "queued-mock",
    version: `mock-${Date.now()}`,
    publishedAt: new Date().toISOString()
  };
}

export function createMockWebsitePublishHistory(): WebsitePublishHistory {
  return {
    items: [
      {
        version: "LIVE",
        status: "published",
        publishedAt: "2026-05-10T14:32:00.000Z",
        publishedBy: "Mai (Admin)",
        canRestore: false
      },
      {
        version: "v23",
        status: "published",
        publishedAt: "2026-05-09T10:18:00.000Z",
        publishedBy: "Mai (Admin)",
        canRestore: true
      },
      {
        version: "v22",
        status: "published",
        publishedAt: "2026-05-07T16:45:00.000Z",
        publishedBy: "Hoa (Editor)",
        canRestore: true
      }
    ]
  };
}

export function createMockWebsitePublishHistoryExport(itemCount: number): WebsitePublishHistoryExportResponse {
  return {
    requestId: `mock-export-${Date.now()}`,
    tenantId: mockTenant.id,
    status: "recorded-mock",
    format: "csv",
    itemCount,
    requestedBy: "clinic-admin-ui",
    auditReason: "publish-history.export.from.mock",
    createdAt: new Date().toISOString()
  };
}

export function createMockWebsitePublishHistoryExports(): WebsitePublishHistoryExportList {
  return {
    items: [
      createMockWebsitePublishHistoryExport(createMockWebsitePublishHistory().items.length),
      {
        requestId: "mock-export-previous",
        tenantId: mockTenant.id,
        status: "recorded-mock",
        format: "csv",
        itemCount: 2,
        requestedBy: "clinic-admin-ui",
        auditReason: "publish-history.export.previous.mock",
        createdAt: "2026-05-09T09:30:00.000Z"
      }
    ]
  };
}

export function createMockWebsitePublishDiff(version: string): WebsitePublishDiff {
  return {
    version,
    comparedToVersion: version === "LIVE" ? "v23" : "previous-mock",
    rows: [
      {
        key: "version",
        label: "Phiên bản",
        before: version === "LIVE" ? "v23" : "Phiên bản trước",
        after: version
      },
      {
        key: "status",
        label: "Trạng thái xuất bản",
        before: "Đã xuất bản",
        after: "Đã xuất bản"
      }
    ]
  };
}

export function createMockWebsitePublishRollback(version: string): WebsitePublishRollbackResponse {
  return {
    requestId: `mock-rollback-${Date.now()}`,
    tenantId: mockTenant.id,
    sourceVersion: version,
    status: "queued-mock",
    requestedBy: "clinic-admin-ui",
    auditReason: "rollback.requested.from.mock",
    createdAt: new Date().toISOString()
  };
}

export function createMockWebsitePublishRollbackHistory(): WebsitePublishRollbackHistory {
  return {
    items: [
      createMockWebsitePublishRollback("v23"),
      {
        requestId: "mock-restore-v22",
        tenantId: mockTenant.id,
        sourceVersion: "v22",
        status: "completed-mock",
        requestedBy: "clinic-admin-ui",
        auditReason: "restore.requested.from.mock",
        createdAt: "2026-05-08T08:15:00.000Z"
      }
    ]
  };
}

export function createMockWebsitePublishRestore(version: string): WebsitePublishRestoreResponse {
  return {
    requestId: `mock-restore-${Date.now()}`,
    tenantId: mockTenant.id,
    sourceVersion: version,
    status: "completed-mock",
    restoredSettings: true,
    restoredPages: 2,
    restoredSliders: 3,
    requestedBy: "clinic-admin-ui",
    auditReason: "restore.requested.from.mock",
    restoredAt: new Date().toISOString()
  };
}
