// =============================================================================
// Clinic SaaS - Khởi tạo dữ liệu Website CMS MongoDB cho Phòng Khám Chuyên Khoa Mắt Ánh Sáng
// Database:   clinic_saas_cms_dev
// Tenant ID:  e1e00001-2026-4000-8000-000000000001
// Domain:     thucphamthuytrang.site (Phụ: mat-anh-sang.clinicos.vn)
// Đặc tính:   Idempotent. Dọn sạch toàn bộ dữ liệu cũ của các tenant trước đó và
//             khởi tạo đồng bộ website_settings, website_sliders (6 banner),
//             website_pages (8 trang chuẩn published) & website_publish_history (v1).
//             Tuyệt đối không chứa mật khẩu, khóa SSH, IP hay connection string thật.
// =============================================================================

const cmsDb = db.getSiblingDB("clinic_saas_cms_dev");
const now = new Date();
const tenantId = "e1e00001-2026-4000-8000-000000000001";

// -----------------------------------------------------------------------------
// 1. Dọn sạch toàn bộ document CMS cũ trên tất cả collection của Website CMS
// -----------------------------------------------------------------------------
cmsDb.tenant_cms_placeholders.deleteMany({});
cmsDb.website_settings.deleteMany({});
cmsDb.website_sliders.deleteMany({});
cmsDb.website_pages.deleteMany({});
cmsDb.website_publish_history.deleteMany({});
cmsDb.website_publish_rollback_requests.deleteMany({});
cmsDb.website_publish_export_requests.deleteMany({});

// -----------------------------------------------------------------------------
// 2. Cấu hình thương hiệu, module trang chủ & thanh điều hướng 2 cấp (website_settings)
// -----------------------------------------------------------------------------
const homepageModules = [
  { module_key: "hero", label: "Banner chính & Giới thiệu Nhãn khoa", order: 1, is_enabled: true },
  { module_key: "services", label: "Dịch vụ Nhãn khoa nổi bật", order: 2, is_enabled: true },
  { module_key: "doctors", label: "Đội ngũ bác sĩ chuyên khoa Mắt", order: 3, is_enabled: true },
  { module_key: "stats", label: "Năng lực chẩn đoán & Phẫu thuật", order: 4, is_enabled: true },
  { module_key: "testimonials", label: "Cảm nhận bệnh nhân sau điều trị", order: 5, is_enabled: true },
  { module_key: "booking-cta", label: "Đặt lịch khám mắt trực tuyến", order: 6, is_enabled: true },
  { module_key: "faq", label: "Giải đáp thắc mắc Nhãn khoa", order: 7, is_enabled: true },
  { module_key: "blog", label: "Cẩm nang chăm sóc thị lực", order: 8, is_enabled: true },
  { module_key: "contact", label: "Liên hệ & Chỉ đường Quận 3", order: 9, is_enabled: true }
];

// Điều hướng 2 cấp: level 0 (mục chính) và level 1 (chuyên mục con dưới Dịch vụ Nhãn khoa)
const navigationItems = [
  { item_key: "home", label: "Trang chủ", order: 1, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "services", label: "Dịch vụ Nhãn khoa", order: 2, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "services-refraction", label: "Khúc xạ & Ortho-K học đường", order: 3, level: 1, show_in_nav: true, show_in_footer: false, is_hidden: false },
  { item_key: "services-surgery", label: "Phaco & Femto LASIK / SMILE Pro", order: 4, level: 1, show_in_nav: true, show_in_footer: false, is_hidden: false },
  { item_key: "services-retina-glaucoma", label: "Đáy mắt OCT 3D & Glaucoma", order: 5, level: 1, show_in_nav: true, show_in_footer: false, is_hidden: false },
  { item_key: "services-dry-eye", label: "Điều trị khô mắt ánh sáng xung IPL", order: 6, level: 1, show_in_nav: true, show_in_footer: false, is_hidden: false },
  { item_key: "doctors", label: "Đội ngũ bác sĩ", order: 7, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "pricing", label: "Bảng giá", order: 8, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "about", label: "Giới thiệu", order: 9, level: 0, show_in_nav: true, show_in_footer: true, is_hidden: false },
  { item_key: "blog", label: "Kiến thức mắt", order: 10, level: 0, show_in_nav: false, show_in_footer: true, is_hidden: false },
  { item_key: "faq", label: "Câu hỏi thường gặp", order: 11, level: 0, show_in_nav: false, show_in_footer: true, is_hidden: false },
  { item_key: "contact", label: "Liên hệ", order: 12, level: 0, show_in_nav: false, show_in_footer: true, is_hidden: false }
];

const settingsDocument = {
  _id: `${tenantId}:settings`,
  tenant_id: tenantId,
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
    phone: "1900 8668",
    email: "lienhe@thucphamthuytrang.site",
    address: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    map_url: "https://maps.google.com/?q=268+Dien+Bien+Phu+Phuong+Vo+Thi+Sau+Quan+3+TPHCM"
  },
  social_links: {
    facebook: "https://facebook.com/matanhsang.official",
    zalo: "https://zalo.me/19008668"
  },
  seo_meta: {
    title: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    description: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng tại Quận 3, TP.HCM — Khám mắt tổng quát, kiểm soát cận thị Ortho-K, chụp OCT 3D, tầm soát Glaucoma, điều trị khô mắt IPL và tư vấn phẫu thuật Phaco, SMILE Pro.",
    keywords: [
      "phòng khám mắt",
      "nhãn khoa chuyên sâu",
      "đo khúc xạ",
      "kính áp tròng đêm Ortho-K",
      "chụp OCT 3D võng mạc",
      "tầm soát Glaucoma",
      "điều trị khô mắt IPL",
      "phẫu thuật Phaco",
      "SMILE Pro"
    ],
    og_image_url: null
  },
  custom_domain: "thucphamthuytrang.site",
  homepage_modules: homepageModules,
  navigation_items: navigationItems,
  updated_at_utc: now
};

cmsDb.website_settings.replaceOne(
  { _id: settingsDocument._id },
  settingsDocument,
  { upsert: true }
);

// -----------------------------------------------------------------------------
// 3. Seed 6 Hero Slider Nhãn khoa chuyên sâu (website_sliders)
// -----------------------------------------------------------------------------
const sliderDocuments = [
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000001`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000001",
    title: "Chăm Sóc Đôi Mắt Sáng Khỏe Cùng Chuyên Gia Nhãn Khoa Đầu Ngành",
    subtitle: "Hệ thống chẩn đoán OCT 3D, bản đồ giác mạc Pentacam và đo sinh trắc học IOLMaster 700 chuẩn quốc tế ngay tại Quận 3, TP.HCM.",
    image_url: "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Đặt lịch khám mắt ngay",
    cta_url: "/booking",
    order: 1,
    is_enabled: true,
    updated_at_utc: now
  },
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000002`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000002",
    title: "Kiểm Soát Cận Thị Học Đường Với Kính Áp Tròng Đêm Ortho-K",
    subtitle: "Giải pháp định hình giác mạc an toàn ban đêm giúp trẻ nhìn rõ ban ngày không cần kính gọng và hạn chế tăng độ cận tiến triển.",
    image_url: "https://images.unsplash.com/photo-1579684385127-1ef15d508118?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Tư vấn Ortho-K học đường",
    cta_url: "/services",
    order: 2,
    is_enabled: true,
    updated_at_utc: now
  },
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000003`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000003",
    title: "Khám & Tư Vấn Phẫu Thuật Đục Thủy Tinh Thể Phaco Đa Tiêu Cự",
    subtitle: "Trực tiếp TTƯT.BS.CKII Nguyễn Minh Quang thăm khám, đo IOLMaster 700 và cá nhân hóa thủy tinh thể nhân tạo phục hồi thị lực tối ưu.",
    image_url: "https://images.unsplash.com/photo-1584982751601-97dcc096659c?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Đặt lịch tư vấn Phaco",
    cta_url: "/booking",
    order: 3,
    is_enabled: true,
    updated_at_utc: now
  },
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000004`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000004",
    title: "Tầm Soát Sớm Glaucoma & Bệnh Võng Mạc Đái Tháo Đường Bằng OCT 3D",
    subtitle: "Phát hiện sớm tổn thương lớp sợi thần kinh RNFL và phù hoàng điểm trước khi thị lực suy giảm không hồi phục.",
    image_url: "https://images.unsplash.com/photo-1576091160550-2173dba999ef?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Xem gói tầm soát đáy mắt",
    cta_url: "/pricing",
    order: 4,
    is_enabled: true,
    updated_at_utc: now
  },
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000005`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000005",
    title: "Điều Trị Khô Mắt Chuyên Sâu Bằng Công Nghệ Ánh Sáng Xung IPL",
    subtitle: "Khơi thông tuyến Meibomius, ổn định lớp mỡ phim nước mắt và giảm nhanh cảm giác cộm rát mỏi mắt cho dân văn phòng.",
    image_url: "https://images.unsplash.com/photo-1582719478250-c89cae4dc85b?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Tìm hiểu liệu trình IPL",
    cta_url: "/services",
    order: 5,
    is_enabled: true,
    updated_at_utc: now
  },
  {
    _id: `${tenantId}:slider:e1e00001-2026-4000-9100-000000000006`,
    tenant_id: tenantId,
    slide_id: "e1e00001-2026-4000-9100-000000000006",
    title: "Khám Tiền Phẫu Khúc Xạ 7 Bước Femto LASIK & SMILE Pro",
    subtitle: "Đánh giá toàn diện độ dày giác mạc, quang sai bậc cao và độ ổn định độ cận để chọn phương pháp xóa cận an toàn nhất.",
    image_url: "https://images.unsplash.com/photo-1551076805-e1869033e561?auto=format&fit=crop&w=1200&q=80",
    cta_text: "Mở Sổ khám bệnh điện tử",
    cta_url: "/auth/login?tab=patient",
    order: 6,
    is_enabled: true,
    updated_at_utc: now
  }
];

for (const slide of sliderDocuments) {
  cmsDb.website_sliders.replaceOne(
    { _id: slide._id },
    slide,
    { upsert: true }
  );
}

// -----------------------------------------------------------------------------
// 4. Seed 8 trang Website CMS đồng bộ (website_pages — mọi content value đều là string)
// -----------------------------------------------------------------------------
const pageDocuments = [
  {
    _id: `${tenantId}:page:home`,
    tenant_id: tenantId,
    page_key: "home",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng — Gìn Giữ Thị Lực Sáng Khỏe",
          subtitle: "Chẩn đoán chính xác bằng OCT 3D, Pentacam, IOLMaster 700 cùng đội ngũ bác sĩ Nhãn khoa giàu kinh nghiệm. Đặt lịch khám trực tuyến chỉ trong 3 bước và tra cứu kết quả đo mắt ngay trên Sổ khám bệnh.",
          ctaLabel: "Đặt lịch khám mắt",
          ctaUrl: "/booking",
          layout: "split-hero",
          isVisible: "true"
        }
      },
      {
        section_key: "services",
        component_type: "ServiceGrid",
        content: {
          title: "Dịch vụ Nhãn khoa chuyên sâu",
          subtitle: "Chi phí niêm yết minh bạch từ khám khúc xạ, Ortho-K học đường, chụp OCT 3D, tầm soát Glaucoma đến điều trị khô mắt IPL và tư vấn phẫu thuật Phaco, SMILE Pro.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "doctors",
        component_type: "DoctorShowcase",
        content: {
          title: "Đội ngũ bác sĩ & Chuyên viên Nhãn khoa",
          subtitle: "Quy tụ các Thầy thuốc Ưu tú, Tiến sĩ, Thạc sĩ và Cử nhân Khúc xạ tận tâm đồng hành chăm sóc thị lực cho mọi lứa tuổi.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "stats",
        component_type: "ClinicStatsBar",
        content: {
          title: "Dấu ấn chuyên môn Nhãn khoa",
          patientsServed: "18.500+",
          satisfactionRate: "99,1%",
          layout: "row-4",
          isVisible: "true"
        }
      },
      {
        section_key: "testimonials",
        component_type: "PatientTestimonials",
        content: {
          title: "Cảm nhận từ bệnh nhân & Phụ huynh",
          subtitle: "Chia sẻ thực tế của khách hàng sau khi điều trị khô mắt IPL, kiểm soát cận thị Ortho-K và phẫu thuật Phaco tại Mắt Ánh Sáng.",
          layout: "cards-3",
          isVisible: "true"
        }
      },
      {
        section_key: "booking-cta",
        component_type: "BookingCallout",
        content: {
          title: "Chủ động đặt lịch khám mắt ngay hôm nay",
          subtitle: "Chọn dịch vụ nhãn khoa, bác sĩ chuyên sâu và khung giờ thuận tiện — nhận xác nhận ngay không cần chờ đợi.",
          ctaLabel: "Đặt lịch khám ngay",
          ctaUrl: "/booking",
          layout: "banner",
          isVisible: "true"
        }
      },
      {
        section_key: "faq",
        component_type: "FaqAccordion",
        content: {
          title: "Câu hỏi thường gặp về khám & Phẫu thuật mắt",
          subtitle: "Giải đáp chi tiết quy trình khám tiền phẫu SMILE Pro, lưu ý khi sử dụng Ortho-K, chụp OCT 3D và chế độ bảo hiểm y tế.",
          layout: "accordion",
          isVisible: "true"
        }
      },
      {
        section_key: "blog",
        component_type: "HealthArticles",
        content: {
          title: "Cẩm nang chăm sóc thị lực",
          subtitle: "Kiến thức nhãn khoa chuẩn y khoa được biên soạn bởi đội ngũ bác sĩ Phòng Khám Chuyên Khoa Mắt Ánh Sáng.",
          layout: "grid-3",
          isVisible: "true"
        }
      },
      {
        section_key: "contact",
        component_type: "ClinicContactMap",
        content: {
          title: "Liên hệ & Chỉ đường",
          subtitle: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh · Tổng đài tư vấn nhãn khoa 1900 8668.",
          layout: "split-contact",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:about`,
    tenant_id: tenantId,
    page_key: "about",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Về Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
          subtitle: "Thành lập bởi Công ty TNHH Y Khoa Nhãn Khoa Ánh Sáng (GPHĐ 00892/HCM-GPHĐ), chuyên sâu Khúc xạ, Phaco, Đáy mắt & Glaucoma và Nhãn nhi.",
          isVisible: "true"
        }
      },
      {
        section_key: "mission",
        component_type: "EditorialHighlight",
        content: {
          title: "Sứ mệnh bảo vệ thị lực bền vững",
          subtitle: "Kết hợp chuyên môn y khoa chuẩn mực, hệ thống máy chẩn đoán nhãn khoa thế hệ mới và hồ sơ theo dõi thị lực điện tử trọn đời.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:services`,
    tenant_id: tenantId,
    page_key: "services",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Danh mục 8 dịch vụ Nhãn khoa chuyên sâu",
          subtitle: "Quy trình thăm khám 1:1 chuẩn xác, trang thiết bị hiện đại và chi phí minh bạch trước khi thực hiện.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:doctors`,
    tenant_id: tenantId,
    page_key: "doctors",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Đội ngũ bác sĩ & Cử nhân Khúc xạ Nhãn khoa",
          subtitle: "Trực tiếp thăm khám và theo dõi bởi TTƯT.BS.CKII Nguyễn Minh Quang, TS.BS Trần Thu Hà cùng các chuyên gia nhãn khoa đầu ngành.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:pricing`,
    tenant_id: tenantId,
    page_key: "pricing",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Bảng giá dịch vụ khám & Chẩn đoán Nhãn khoa",
          subtitle: "Công khai toàn bộ chi phí đo khúc xạ, chụp OCT 3D, tầm soát Glaucoma, điều trị khô mắt IPL và gói khám tiền phẫu.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:contact`,
    tenant_id: tenantId,
    page_key: "contact",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Liên hệ Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
          subtitle: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh · Hotline 1900 8668 · Email lienhe@thucphamthuytrang.site.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:faq`,
    tenant_id: tenantId,
    page_key: "faq",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Giải đáp thắc mắc khi đi khám mắt",
          subtitle: "Chuẩn bị trước khi khám khúc xạ liệt điều tiết, ngưng kính áp tròng trước khám tiền phẫu SMILE Pro và tra cứu hồ sơ trực tuyến.",
          isVisible: "true"
        }
      }
    ]
  },
  {
    _id: `${tenantId}:page:blog`,
    tenant_id: tenantId,
    page_key: "blog",
    publish_status: "published",
    last_modified_at_utc: now,
    sections: [
      {
        section_key: "hero",
        component_type: "HeroPrimary",
        content: {
          title: "Kiến thức Nhãn khoa & Bảo vệ đôi mắt",
          subtitle: "Cập nhật bài viết chuyên sâu về kiểm soát cận thị học đường Ortho-K, phẫu thuật Phaco, hội chứng khô mắt văn phòng và phòng ngừa Glaucoma.",
          isVisible: "true"
        }
      }
    ]
  }
];

for (const page of pageDocuments) {
  cmsDb.website_pages.replaceOne(
    { _id: page._id },
    page,
    { upsert: true }
  );
}

// -----------------------------------------------------------------------------
// 5. Ghi nhận lịch sử xuất bản v1 đồng bộ toàn bộ settings, sliders & pages
// -----------------------------------------------------------------------------
const publishHistoryV1 = {
  _id: `${tenantId}:publish:v1`,
  tenant_id: tenantId,
  version: "v1",
  status: "published",
  published_at_utc: now,
  published_by: "quanly@thucphamthuytrang.site",
  settings_snapshot: settingsDocument,
  slider_snapshots: sliderDocuments,
  page_snapshots: pageDocuments
};

cmsDb.website_publish_history.replaceOne(
  { _id: publishHistoryV1._id },
  publishHistoryV1,
  { upsert: true }
);

print("Bootstrapped MongoDB Website CMS for Eye Clinic successfully:", {
  tenantId,
  settingsCount: cmsDb.website_settings.countDocuments(),
  slidersCount: cmsDb.website_sliders.countDocuments({ tenant_id: tenantId }),
  pagesCount: cmsDb.website_pages.countDocuments({ tenant_id: tenantId }),
  publishHistoryCount: cmsDb.website_publish_history.countDocuments({ tenant_id: tenantId })
});
