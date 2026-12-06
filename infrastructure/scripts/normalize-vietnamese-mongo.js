// =============================================================================
// Clinic SaaS - Chuẩn hóa dữ liệu Website CMS tiếng Việt có dấu trên MongoDB
// Database: clinic_saas_cms_dev
// Idempotent: Dùng replaceOne(..., { upsert: true }) cho website_settings,
// website_sliders, website_pages. Không chứa secret/IP/connection string.
// =============================================================================

const cmsDb = db.getSiblingDB("clinic_saas_cms_dev");
const now = new Date();

const activeTenantId = "b73f1d08-c105-4171-8e56-9b133c437de6";

const defaultHomepageModules = [
  { module_key: "hero", label: "Trang đầu & Giới thiệu", order: 1, is_enabled: true },
  { module_key: "services", label: "Dịch vụ nổi bật", order: 2, is_enabled: true },
  { module_key: "doctors", label: "Đội ngũ bác sĩ", order: 3, is_enabled: true },
  { module_key: "stats", label: "Chỉ số nổi bật", order: 4, is_enabled: true },
  { module_key: "testimonials", label: "Cảm nhận bệnh nhân", order: 5, is_enabled: true },
  { module_key: "booking-cta", label: "Đặt lịch nhanh", order: 6, is_enabled: true },
  { module_key: "faq", label: "Câu hỏi thường gặp", order: 7, is_enabled: true },
  { module_key: "blog", label: "Kiến thức sức khỏe", order: 8, is_enabled: true },
  { module_key: "contact", label: "Liên hệ & Chỉ đường", order: 9, is_enabled: true }
];

const defaultNavigationItems = [
  { item_key: "home", label: "Trang chủ", order: 1, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "services", label: "Dịch vụ", order: 2, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "doctors", label: "Đội ngũ bác sĩ", order: 3, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "about", label: "Giới thiệu", order: 4, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "blog", label: "Kiến thức y khoa", order: 5, level: 0, show_in_nav: false, show_in_footer: true, is_hidden: false },
  { item_key: "privacy", label: "Chính sách bảo mật", order: 6, level: 0, show_in_nav: false, show_in_footer: true, is_hidden: true }
];

// 1. Cập nhật website_settings cho tenant active (Medical Teal #0D9488 / #0F766E)
cmsDb.website_settings.replaceOne(
  { _id: `${activeTenantId}:settings` },
  {
    _id: `${activeTenantId}:settings`,
    tenant_id: activeTenantId,
    theme_key: "medical-teal",
    logo_url: null,
    favicon_url: null,
    brand_colors: {
      primary: "#0D9488",
      secondary: "#0F766E",
      surface: "#F0FDFA",
      accent: "#14B8A6"
    },
    contact_info: {
      phone: "1900 6868",
      email: "lienhe@antamclinic.vn",
      address: "128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
      map_url: "https://maps.google.com/?q=128+Nguyen+Thi+Minh+Khai+Quan+3+TPHCM"
    },
    social_links: {
      facebook: "https://facebook.com/phongkhamantam",
      zalo: "https://zalo.me/19006868"
    },
    seo_meta: {
      title: "Phòng khám Đa khoa An Tâm",
      description: "Hệ thống chăm sóc sức khỏe toàn diện cùng đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm — đặt lịch khám trực tuyến nhanh chóng, minh bạch.",
      keywords: [
        "phòng khám đa khoa",
        "đặt lịch khám bệnh",
        "khám tổng quát",
        "tim mạch",
        "nhi khoa",
        "da liễu",
        "TP. Hồ Chí Minh"
      ],
      og_image_url: null
    },
    custom_domain: "antam.clinicos.vn",
    homepage_modules: defaultHomepageModules,
    navigation_items: defaultNavigationItems,
    updated_at_utc: now
  },
  { upsert: true }
);

// Chuẩn hóa website_settings của các tenant phụ đã tồn tại để không còn text tiếng Anh mặc định
const secondaryTenants = [
  {
    tenantId: "7d2e8775-f573-4b67-9118-6f83e296b5fb",
    title: "Phòng khám Đa khoa Minh Tâm",
    phone: "028 3822 6868",
    email: "lienhe@minhtamclinic.vn",
    address: "42 Điện Biên Phủ, Quận Bình Thạnh, TP. Hồ Chí Minh",
    domain: "minhtam.clinicos.vn"
  },
  {
    tenantId: "a6176a88-aeaa-4506-91cf-8e9398c9f7e4",
    title: "Phòng khám Tim mạch Việt Khang",
    phone: "024 3942 8899",
    email: "hotro@vietkhangheart.vn",
    address: "68 Trần Quốc Toản, Quận Hoàn Kiếm, Hà Nội",
    domain: "vietkhang.clinicos.vn"
  }
];

for (const t of secondaryTenants) {
  cmsDb.website_settings.updateOne(
    { _id: `${t.tenantId}:settings` },
    {
      $set: {
        theme_key: "medical-teal",
        logo_url: null,
        brand_colors: {
          primary: "#0D9488",
          secondary: "#0F766E",
          surface: "#F0FDFA",
          accent: "#14B8A6"
        },
        contact_info: {
          phone: t.phone,
          email: t.email,
          address: t.address,
          map_url: null
        },
        seo_meta: {
          title: t.title,
          description: `${t.title} — Chăm sóc sức khỏe chuẩn mực, đặt lịch trực tuyến thuận tiện và bảo mật.`,
          keywords: ["phòng khám", "chăm sóc sức khỏe", "đặt lịch khám"],
          og_image_url: null
        },
        custom_domain: t.domain,
        homepage_modules: defaultHomepageModules,
        navigation_items: defaultNavigationItems,
        updated_at_utc: now
      }
    }
  );
}

// 2. Seed website_sliders cho tenant active (3 banner tiếng Việt có dấu)
const sliders = [
  {
    slideId: "9a100001-b73f-4171-8e56-9b133c437de6",
    title: "Chăm sóc sức khỏe tận tâm cho cả gia đình",
    subtitle: "Đội ngũ bác sĩ chuyên khoa đầu ngành, thiết bị chẩn đoán hiện đại và đặt lịch trực tuyến không cần chờ đợi.",
    imageUrl: "",
    ctaText: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  },
  {
    slideId: "9a100002-b73f-4171-8e56-9b133c437de6",
    title: "Tầm soát Tim mạch & Nội tổng quát chuyên sâu",
    subtitle: "Đo điện tâm đồ 12 chuyển đạo, siêu âm Doppler tim mạch và xét nghiệm sinh hóa trả kết quả nhanh trong ngày.",
    imageUrl: "",
    ctaText: "Xem bảng giá dịch vụ",
    ctaUrl: "/services",
    order: 2,
    isEnabled: true
  },
  {
    slideId: "9a100003-b73f-4171-8e56-9b133c437de6",
    title: "Sổ khám bệnh điện tử tiện lợi mọi lúc mọi nơi",
    subtitle: "Tra cứu kết quả xét nghiệm, đơn thuốc và trao đổi trực tiếp với bác sĩ phụ trách ngay trên cổng bệnh nhân.",
    imageUrl: "",
    ctaText: "Mở Sổ khám bệnh",
    ctaUrl: "/auth/login?tab=patient",
    order: 3,
    isEnabled: true
  }
];

for (const s of sliders) {
  cmsDb.website_sliders.replaceOne(
    { _id: `${activeTenantId}:slider:${s.slideId}` },
    {
      _id: `${activeTenantId}:slider:${s.slideId}`,
      tenant_id: activeTenantId,
      slide_id: s.slideId,
      title: s.title,
      subtitle: s.subtitle,
      image_url: s.imageUrl,
      cta_text: s.ctaText,
      cta_url: s.ctaUrl,
      order: s.order,
      is_enabled: s.isEnabled,
      updated_at_utc: now
    },
    { upsert: true }
  );
}

// 3. Seed website_pages tiếng Việt có dấu cho tenant active
const pages = [
  {
    pageKey: "home",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Chăm sóc sức khỏe chuẩn mực cho gia đình bạn",
          subtitle: "Đội ngũ bác sĩ chuyên khoa tận tâm, đặt lịch trực tuyến nhanh chóng chỉ trong 3 bước và tra cứu kết quả ngay trên Sổ khám bệnh.",
          ctaLabel: "Đặt lịch khám ngay",
          ctaUrl: "/booking",
          layout: "split-hero",
          isVisible: "true"
        }
      },
      {
        section_key: "services",
        component_type: "ServiceGrid",
        content: {
          title: "Chuyên khoa & Dịch vụ nổi bật",
          subtitle: "Bảng giá công khai, quy trình thăm khám bài bản từ Nội tổng quát, Tim mạch, Nhi khoa đến Da liễu và Nha khoa.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "doctors",
        component_type: "DoctorShowcase",
        content: {
          title: "Đội ngũ bác sĩ chuyên khoa",
          subtitle: "Các bác sĩ giàu kinh nghiệm lâm sàng, luôn lắng nghe và đồng hành xuyên suốt cùng người bệnh.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "stats",
        component_type: "ClinicStatsBar",
        content: {
          title: "Năng lực phục vụ thực tế",
          patientsServed: "12.800+",
          satisfactionRate: "98,6%",
          layout: "row-4",
          isVisible: "true"
        }
      },
      {
        section_key: "testimonials",
        component_type: "PatientTestimonials",
        content: {
          title: "Cảm nhận từ người bệnh",
          subtitle: "Những chia sẻ chân thực sau trải nghiệm thăm khám tại Phòng khám Đa khoa An Tâm.",
          layout: "cards-3",
          isVisible: "true"
        }
      },
      {
        section_key: "booking-cta",
        component_type: "BookingCallout",
        content: {
          title: "Sẵn sàng đặt lịch thăm khám ngay hôm nay?",
          subtitle: "Chọn chuyên khoa, bác sĩ và khung giờ phù hợp hoàn toàn trực tuyến — không cần đăng nhập tài khoản.",
          ctaLabel: "Đặt lịch khám",
          ctaUrl: "/booking",
          layout: "banner",
          isVisible: "true"
        }
      },
      {
        section_key: "faq",
        component_type: "FaqAccordion",
        content: {
          title: "Câu hỏi thường gặp",
          subtitle: "Giải đáp nhanh quy trình đặt lịch, thanh toán bảo hiểm và chuẩn bị trước khi đến khám.",
          layout: "accordion",
          isVisible: "true"
        }
      },
      {
        section_key: "blog",
        component_type: "HealthArticles",
        content: {
          title: "Kiến thức sức khỏe & Phòng bệnh",
          subtitle: "Cập nhật cẩm nang chăm sóc sức khỏe tin cậy được biên soạn bởi đội ngũ bác sĩ phòng khám.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "contact",
        component_type: "ClinicContactMap",
        content: {
          title: "Liên hệ & Chỉ đường",
          subtitle: "Đội ngũ tiếp đón luôn sẵn sàng hỗ trợ tư vấn lịch khám và giải đáp thắc mắc của quý khách.",
          layout: "split-contact",
          isVisible: "true"
        }
      }
    ]
  },
  {
    pageKey: "about",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Về Phòng khám Đa khoa An Tâm",
          subtitle: "Nơi kết hợp chuyên môn y khoa vững vàng, trang thiết bị hiện đại và sự ân cần trong từng lần thăm khám."
        }
      }
    ]
  },
  {
    pageKey: "services",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Danh mục dịch vụ & Bảng giá minh bạch",
          subtitle: "Đa dạng chuyên khoa với thời lượng khám chuẩn mực và chi phí niêm yết rõ ràng."
        }
      }
    ]
  },
  {
    pageKey: "doctors",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm",
          subtitle: "Chủ động lựa chọn bác sĩ phù hợp chuyên môn và đặt lịch khám trực tuyến ngay lập tức."
        }
      }
    ]
  },
  {
    pageKey: "pricing",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Bảng giá dịch vụ khám & Tầm soát sức khỏe",
          subtitle: "Mọi chi phí thăm khám, siêu âm và xét nghiệm đều được công khai rõ ràng trước khi thực hiện."
        }
      }
    ]
  },
  {
    pageKey: "contact",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Liên hệ Phòng khám Đa khoa An Tâm",
          subtitle: "128 Nguyễn Thị Minh Khai, Quận 3, TP. Hồ Chí Minh · Tổng đài 1900 6868."
        }
      }
    ]
  },
  {
    pageKey: "faq",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Câu hỏi thường gặp khi thăm khám",
          subtitle: "Hướng dẫn chi tiết về đặt lịch trực tuyến, bảo hiểm y tế và tra cứu Sổ khám bệnh."
        }
      }
    ]
  },
  {
    pageKey: "blog",
    publishStatus: "published",
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Kiến thức sức khỏe & Sống khỏe mỗi ngày",
          subtitle: "Bài viết chuyên môn dễ hiểu giúp bạn chủ động chăm sóc sức khỏe cho bản thân và gia đình."
        }
      }
    ]
  }
];

for (const p of pages) {
  cmsDb.website_pages.replaceOne(
    { _id: `${activeTenantId}:page:${p.pageKey}` },
    {
      _id: `${activeTenantId}:page:${p.pageKey}`,
      tenant_id: activeTenantId,
      page_key: p.pageKey,
      sections: p.sections,
      publish_status: p.publishStatus,
      last_modified_at_utc: now
    },
    { upsert: true }
  );
}

print("Normalized MongoDB Website CMS successfully:", {
  settingsCount: cmsDb.website_settings.countDocuments(),
  slidersCount: cmsDb.website_sliders.countDocuments({ tenant_id: activeTenantId }),
  pagesCount: cmsDb.website_pages.countDocuments({ tenant_id: activeTenantId })
});
