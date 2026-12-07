// =============================================================================
// Clinic SaaS - Chuẩn hóa dữ liệu Website CMS tiếng Việt có dấu trên MongoDB
// Database:   clinic_saas_cms_dev
// Tenant ID:  e1e00001-2026-4000-8000-000000000001 (Phòng Khám Chuyên Khoa Mắt Ánh Sáng)
// Lưu ý:      Đã loại bỏ hoàn toàn dữ liệu các phòng khám cũ để tránh ghi đè ngược.
//             Để dọn sạch và khởi tạo đầy đủ từ đầu, chạy infrastructure/scripts/seed-dev-data.ps1
//             (thực thi infrastructure/scripts/bootstrap-eye-clinic-mongo.js).
//             Không chứa secret, mật khẩu, IP hay connection string thật.
// =============================================================================

const cmsDb = db.getSiblingDB("clinic_saas_cms_dev");
const now = new Date();
const tenantId = "e1e00001-2026-4000-8000-000000000001";

cmsDb.website_settings.updateOne(
  { _id: `${tenantId}:settings` },
  {
    $set: {
      tenant_id: tenantId,
      theme_key: "medical-teal",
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
      updated_at_utc: now
    }
  }
);

print("Normalized MongoDB Website CMS metadata for Eye Clinic:", {
  tenantId,
  settingsCount: cmsDb.website_settings.countDocuments({ tenant_id: tenantId }),
  slidersCount: cmsDb.website_sliders.countDocuments({ tenant_id: tenantId }),
  pagesCount: cmsDb.website_pages.countDocuments({ tenant_id: tenantId })
});
