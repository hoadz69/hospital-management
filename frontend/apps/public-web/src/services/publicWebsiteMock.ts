import type { ClinicService, StaffMember, WebsitePage, WebsiteSettings, WebsiteSlider } from "@clinic-saas/shared-types";

export type PublicWebsiteSnapshot = {
  settings: WebsiteSettings;
  sliders: WebsiteSlider[];
  pages: WebsitePage[];
};

const now = "2026-05-19T00:00:00.000Z";
const defaultEyeClinicTenantId = "e1e00001-2026-4000-8000-000000000001";

const mockWebsiteSettings: WebsiteSettings = {
  tenantId: defaultEyeClinicTenantId,
  themeKey: "default",
  logoUrl: null,
  faviconUrl: null,
  brandColors: {
    primary: "#0D9488",
    accent: "#14B8A6"
  },
  contactInfo: {
    phone: "1900 8668",
    email: "lienhe@thucphamthuytrang.site",
    address: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    mapUrl: null
  },
  socialLinks: {},
  seoMeta: {
    title: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    description: "Chăm sóc thị lực toàn diện với đội ngũ bác sĩ nhãn khoa giàu kinh nghiệm, công nghệ chụp OCT võng mạc và đặt lịch khám mắt không cần đăng nhập.",
    keywords: ["phòng khám mắt", "nhãn khoa", "khám mắt", "ortho-k", "phẫu thuật phaco", "đặt lịch khám mắt"],
    ogImageUrl: null
  },
  customDomain: "thucphamthuytrang.site",
  homepageModules: [
    {
      moduleKey: "intro",
      label: "Giới thiệu phòng khám",
      order: 1,
      isEnabled: true
    },
    {
      moduleKey: "services",
      label: "Dịch vụ nhãn khoa nổi bật",
      order: 2,
      isEnabled: true
    },
    {
      moduleKey: "doctors",
      label: "Đội ngũ bác sĩ nhãn khoa",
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
    tenantId: defaultEyeClinicTenantId,
    title: "Chăm sóc thị lực toàn diện, sáng rõ mỗi ngày",
    subtitle: "Đặt lịch khám mắt trực tuyến trong 60 giây không cần đăng nhập — Chọn bác sĩ nhãn khoa và nhận xác nhận tức thì.",
    imageUrl: "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80",
    ctaText: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  }
];

const mockWebsitePages: WebsitePage[] = [
  {
    tenantId: defaultEyeClinicTenantId,
    pageKey: "home",
    sections: [
      {
        sectionKey: "hero",
        componentType: "HeroPrimary",
        content: {
          title: "Chăm sóc thị lực toàn diện, sáng rõ mỗi ngày",
          subtitle: "Đặt lịch khám mắt trực tuyến trong 60 giây không cần đăng nhập — Chọn bác sĩ nhãn khoa và nhận xác nhận tức thì."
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
    tenantId: defaultEyeClinicTenantId,
    name: "Khám mắt tổng quát & Đo khúc xạ chuyên sâu",
    category: "general",
    description: "Đo thị lực, đo khúc xạ tự động, soi sinh hiển vi đèn khe, đo nhãn áp không tiếp xúc và kê đơn kính chuẩn xác.",
    duration: 30,
    price: 250000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-002",
    tenantId: defaultEyeClinicTenantId,
    name: "Chụp cắt lớp võng mạc OCT & Tầm soát Glaucoma",
    category: "specialist",
    description: "Quét vi cấu trúc hoàng điểm, gai thị RNFL và chụp ảnh đáy mắt giúp phát hiện sớm Glaucoma và võng mạc đái tháo đường.",
    duration: 45,
    price: 650000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-003",
    tenantId: defaultEyeClinicTenantId,
    name: "Tư vấn & Kiểm soát cận thị học đường Ortho-K",
    category: "specialist",
    description: "Đo bản đồ giác mạc 3D, đo chiều dài trục nhãn cầu và thiết kế kính áp tròng ban đêm Ortho-K cho trẻ từ 7–18 tuổi.",
    duration: 45,
    price: 500000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  },
  {
    id: "svc-004",
    tenantId: defaultEyeClinicTenantId,
    name: "Khám & Điều trị hội chứng khô mắt chuyên sâu",
    category: "specialist",
    description: "Đánh giá thời gian vỡ phim nước mắt, chụp tuyến Meibomius bờ mi và xây dựng phác đồ phục hồi bề mặt nhãn cầu.",
    duration: 40,
    price: 380000,
    currency: "VND",
    status: "active",
    createdAt: now,
    updatedAt: now
  }
];

const mockStaff: StaffMember[] = [
  {
    id: "staff-001",
    tenantId: defaultEyeClinicTenantId,
    fullName: "BS.CKII Nguyễn Minh Quang",
    role: "doctor",
    specialization: "Khúc xạ & Ortho-K",
    phone: "0901234567",
    email: "quang.nguyen@thucphamthuytrang.site",
    avatarUrl: null,
    status: "active",
    schedule: [{ dayOfWeek: 1, startTime: "08:00", endTime: "17:00", isAvailable: true }],
    assignedServices: ["svc-001", "svc-003"],
    createdAt: now,
    updatedAt: now
  },
  {
    id: "staff-002",
    tenantId: defaultEyeClinicTenantId,
    fullName: "ThS.BS Trần Bảo Ngọc",
    role: "doctor",
    specialization: "Phẫu thuật Phaco & Võng mạc",
    phone: "0912345678",
    email: "ngoc.tran@thucphamthuytrang.site",
    avatarUrl: null,
    status: "active",
    schedule: [{ dayOfWeek: 3, startTime: "08:00", endTime: "17:00", isAvailable: true }],
    assignedServices: ["svc-002", "svc-004"],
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
