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
    primary: "#0D9488",
    accent: "#14B8A6"
  },
  contactInfo: {
    phone: "1900 6868",
    email: "lienhe@antamclinic.vn",
    address: "128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    mapUrl: null
  },
  socialLinks: {},
  seoMeta: {
    title: "Phòng khám Đa khoa An Tâm",
    description: "Chăm sóc sức khỏe nhanh hơn, an tâm hơn với đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm và đặt lịch khám không cần đăng nhập.",
    keywords: ["phòng khám", "đặt lịch khám", "chăm sóc sức khỏe"],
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
      label: "Đội ngũ bác sĩ",
      order: 3,
      isEnabled: true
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
      label: "Bác sĩ",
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
    title: "Chăm sóc sức khỏe nhanh hơn, an tâm hơn",
    subtitle: "Đặt lịch khám trực tuyến trong 60 giây không cần đăng nhập — Chọn bác sĩ chuyên khoa và nhận xác nhận tức thì.",
    imageUrl: "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80",
    ctaText: "Đặt lịch khám ngay",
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
          title: "Chăm sóc sức khỏe nhanh hơn, an tâm hơn",
          subtitle: "Đặt lịch khám trực tuyến trong 60 giây không cần đăng nhập — Chọn bác sĩ chuyên khoa và nhận xác nhận tức thì."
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
    name: "Khám tổng quát chuyên sâu",
    category: "general",
    description: "Sàng lọc sức khỏe định kỳ, đo huyết áp, xét nghiệm cơ bản và tư vấn phòng bệnh.",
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
    name: "Siêu âm & Tư vấn Tim mạch",
    category: "specialist",
    description: "Đo điện tâm đồ 12 chuyển đạo, siêu âm Doppler tim mạch và tư vấn huyết áp.",
    duration: 45,
    price: 550000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-003",
    tenantId: mockTenant.id,
    name: "Khám Nha khoa tổng quát & Cạo vôi răng",
    category: "dental",
    description: "Cạo vôi răng siêu âm, đánh bóng men răng và kiểm tra sức khỏe răng miệng toàn diện.",
    duration: 45,
    price: 400000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-004",
    tenantId: mockTenant.id,
    name: "Tư vấn dinh dưỡng & Kiểm soát bệnh mạn tính",
    category: "nutrition",
    description: "Xây dựng thực đơn cá thể hóa theo chỉ số xét nghiệm và mục tiêu sức khỏe.",
    duration: 40,
    price: 300000,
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
    fullName: "BS.CKII Nguyễn Minh Khoa",
    role: "doctor",
    specialization: "Nội Tổng Quát",
    phone: "0901234567",
    email: "khoa.nguyen@antamclinic.vn",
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
    fullName: "ThS.BS Trần Bảo Ngọc",
    role: "doctor",
    specialization: "Tim Mạch",
    phone: "0912345678",
    email: "ngoc.tran@antamclinic.vn",
    avatarUrl: null,
    status: "active",
    schedule: [{ dayOfWeek: 3, startTime: "08:00", endTime: "17:00", isAvailable: true }],
    assignedServices: ["svc-002"],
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
