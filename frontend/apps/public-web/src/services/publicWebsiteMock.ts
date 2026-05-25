import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService, StaffMember, WebsitePage, WebsiteSettings, WebsiteSlider } from "@clinic-saas/shared-types";

export type PublicWebsiteSnapshot = {
  settings: WebsiteSettings;
  sliders: WebsiteSlider[];
  pages: WebsitePage[];
};

const now = "2026-05-19T00:00:00.000Z";

const mockWebsiteSettings: WebsiteSettings = {
  tenantId: mockTenant.id,
  themeKey: "default",
  logoUrl: null,
  faviconUrl: null,
  brandColors: {
    primary: "#0e7c86",
    accent: "#14b8a6"
  },
  contactInfo: {
    phone: "1900 6688",
    email: mockTenant.contactEmail,
    address: "12 Nguyen Hue, Quan 1, TP.HCM",
    mapUrl: null
  },
  socialLinks: {},
  seoMeta: {
    title: mockTenant.displayName,
    description: `Website dat lich va gioi thieu dich vu cua ${mockTenant.clinicName}.`,
    keywords: ["clinic", "booking", "healthcare"],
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
    }
  ],
  navigationItems: [
    {
      itemKey: "home",
      label: "Home",
      order: 1,
      level: 0,
      showInNav: true,
      showInFooter: false,
      isHidden: false
    },
    {
      itemKey: "services",
      label: "Services",
      order: 2,
      level: 0,
      showInNav: true,
      showInFooter: false,
      isHidden: false
    },
    {
      itemKey: "doctors",
      label: "Doctors",
      order: 3,
      level: 0,
      showInNav: true,
      showInFooter: false,
      isHidden: false
    }
  ],
  updatedAt: now
};

const mockWebsiteSliders: WebsiteSlider[] = [
  {
    id: "slide-001",
    tenantId: mockTenant.id,
    title: mockTenant.displayName,
    subtitle: `Dat lich kham nhanh va theo doi dich vu tai ${mockTenant.clinicName}.`,
    imageUrl: "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80",
    ctaText: "Dat lich kham",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  }
];

const mockWebsitePages: WebsitePage[] = [
  {
    tenantId: mockTenant.id,
    pageKey: "home",
    sections: [
      {
        sectionKey: "hero",
        componentType: "HeroPrimary",
        content: {
          title: mockTenant.displayName,
          subtitle: `Dat lich kham nhanh va theo doi dich vu tai ${mockTenant.clinicName}.`
        }
      }
    ],
    publishStatus: "published",
    lastModifiedAt: now
  }
];

const mockServices: ClinicService[] = [
  {
    id: "svc-001",
    tenantId: mockTenant.id,
    name: "Kham tong quat",
    category: "general",
    description: "Sang loc suc khoe dinh ky, do huyet ap, xet nghiem co ban va tu van phong benh.",
    duration: 30,
    price: 350000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-002",
    tenantId: mockTenant.id,
    name: "Nha khoa - Lay cao rang",
    category: "dental",
    description: "Lay cao rang sieu am, danh bong men rang, kiem tra suc khoe rang mieng.",
    duration: 45,
    price: 250000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-003",
    tenantId: mockTenant.id,
    name: "Tu van dinh duong",
    category: "nutrition",
    description: "Tu van che do an, lap thuc don theo tinh trang suc khoe va muc tieu ca nhan.",
    duration: 40,
    price: 200000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  }
];

const mockStaff: StaffMember[] = [
  {
    id: "staff-001",
    tenantId: mockTenant.id,
    fullName: "BS. Nguyen Thanh Lan",
    role: "doctor",
    specialization: "Noi tong quat",
    phone: "0901234567",
    email: "lan.nguyen@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [{ dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true }],
    assignedServices: ["svc-001"],
    createdAt: now,
    updatedAt: now
  },
  {
    id: "staff-002",
    tenantId: mockTenant.id,
    fullName: "BS. Tran Quoc Huy",
    role: "doctor",
    specialization: "Tim mach",
    phone: "0912345678",
    email: "huy.tran@clinic.local",
    avatarUrl: null,
    status: "active",
    schedule: [{ dayOfWeek: 3, startTime: "08:00", endTime: "17:00", isAvailable: true }],
    assignedServices: ["svc-001"],
    createdAt: now,
    updatedAt: now
  }
];

function clone<T>(value: T): T {
  return JSON.parse(JSON.stringify(value)) as T;
}

export function createMockPublicWebsiteSnapshot(): PublicWebsiteSnapshot {
  return {
    settings: clone(mockWebsiteSettings),
    sliders: clone(mockWebsiteSliders),
    pages: clone(mockWebsitePages)
  };
}

export function listMockPublicServices(): ClinicService[] {
  return clone(mockServices);
}

export function listMockPublicStaff(): StaffMember[] {
  return clone(mockStaff);
}
