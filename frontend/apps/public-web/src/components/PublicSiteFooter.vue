<script setup lang="ts">
import { Clock, HeartPulse, Mail, MapPin, Phone, ShieldCheck } from "lucide-vue-next";
import { computed } from "vue";
import { RouterLink } from "vue-router";
import {
  aboutRoutePath,
  authLoginRoutePath,
  blogListRoutePath,
  bookingRoutePath,
  contactRoutePath,
  doctorsRoutePath,
  faqRoutePath,
  homeRoutePath,
  patientDashboardRoutePath,
  pricingRoutePath,
  servicesRoutePath
} from "../router/paths";
import { readPatientSession } from "../services/patientSession";

const props = withDefaults(
  defineProps<{
    brandName?: string;
    phone?: string;
    email?: string;
    address?: string;
  }>(),
  {
    brandName: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    phone: "1900 8668",
    email: "lienhe@thucphamthuytrang.site",
    address: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
  }
);

const cleanBrandName = computed(() => {
  const raw = props.brandName?.trim() || "";
  if (!raw || raw.toLowerCase() === "demo clinic" || raw.toLowerCase().includes("smoke clinic")) {
    return "Phòng Khám Chuyên Khoa Mắt Ánh Sáng";
  }
  return raw;
});

const phoneHref = computed(() => `tel:${props.phone.replace(/\s+/g, "")}`);

const patientTarget = computed(() =>
  readPatientSession() ? patientDashboardRoutePath : `${authLoginRoutePath}?tab=patient`
);
</script>

<template>
  <footer class="v3-public-footer">
    <div class="v3-footer-grid">
      <div class="v3-footer-brand">
        <div class="v3-footer-logo">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>{{ cleanBrandName }}</strong>
        </div>
        <p>
          Phòng khám chuyên khoa Nhãn khoa tận tâm, minh bạch — Đặt lịch khám mắt trực tuyến không cần tài khoản và tra cứu hồ sơ thị lực an toàn trên Sổ khám bệnh điện tử.
        </p>
        <div class="v3-footer-trust">
          <ShieldCheck :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Bảo mật dữ liệu y tế theo Nghị định 13/2023/NĐ-CP</span>
        </div>
      </div>

      <div class="v3-footer-col">
        <h3>Khám phá</h3>
        <RouterLink :to="homeRoutePath">Trang chủ</RouterLink>
        <RouterLink :to="aboutRoutePath">Giới thiệu phòng khám</RouterLink>
        <RouterLink :to="servicesRoutePath">Dịch vụ chuyên khoa</RouterLink>
        <RouterLink :to="doctorsRoutePath">Đội ngũ bác sĩ</RouterLink>
        <RouterLink :to="pricingRoutePath">Bảng giá công khai</RouterLink>
      </div>

      <div class="v3-footer-col">
        <h3>Hỗ trợ &amp; Người bệnh</h3>
        <RouterLink :to="bookingRoutePath">Đặt lịch khám ngay</RouterLink>
        <RouterLink :to="patientTarget">Sổ khám bệnh điện tử</RouterLink>
        <RouterLink :to="blogListRoutePath">Cẩm nang sức khỏe</RouterLink>
        <RouterLink :to="faqRoutePath">Câu hỏi thường gặp</RouterLink>
        <RouterLink :to="contactRoutePath">Liên hệ &amp; Chỉ đường</RouterLink>
      </div>

      <div class="v3-footer-col v3-footer-contact-col">
        <h3>Thông tin liên hệ</h3>

        <a :href="phoneHref" class="v3-hotline-card">
          <span class="v3-hotline-icon" aria-hidden="true">
            <Phone :size="18" :stroke-width="2.1" />
          </span>
          <span class="v3-hotline-copy">
            <strong>{{ props.phone }}</strong>
            <small>Hỗ trợ đặt lịch &amp; tư vấn miễn phí</small>
          </span>
        </a>

        <a :href="`mailto:${props.email}`" class="v3-contact-line">
          <Mail :size="15" :stroke-width="1.9" aria-hidden="true" />
          <span>{{ props.email }}</span>
        </a>
        <span class="v3-contact-line">
          <MapPin :size="15" :stroke-width="1.9" aria-hidden="true" />
          <span>{{ props.address }}</span>
        </span>
        <span class="v3-contact-line v3-hours-line">
          <Clock :size="15" :stroke-width="1.9" aria-hidden="true" />
          <span class="v3-hours-text">
            <span class="v3-hours-dot" aria-hidden="true"></span>
            Thứ 2 – Chủ nhật: 07:30 – 20:00
          </span>
        </span>
      </div>
    </div>

    <div class="v3-footer-bottom">
      <span>© {{ new Date().getFullYear() }} {{ cleanBrandName }} · Nền tảng chăm sóc sức khỏe trực tuyến</span>
      <RouterLink :to="`${authLoginRoutePath}?tab=clinic-admin`" class="v3-staff-link">
        Dành cho nhân sự phòng khám
      </RouterLink>
    </div>
  </footer>
</template>

<style scoped>
.v3-public-footer {
  background: #0F172A;
  color: #CBD5E1;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  padding: 56px 0 32px;
}

.v3-footer-grid {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  display: grid;
  grid-template-columns: 1.4fr repeat(2, minmax(0, 0.9fr)) 1.25fr;
  gap: 32px;
}

.v3-footer-logo {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #FFFFFF;
  font-size: 17px;
  font-weight: 700;
  margin-bottom: 14px;
}

.v3-footer-logo span {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  flex-shrink: 0;
}

.v3-footer-brand p {
  margin: 0 0 16px;
  font-size: 14px;
  line-height: 22px;
  color: #CBD5E1;
  max-width: 360px;
}

.v3-footer-trust {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 7px 13px;
  border-radius: 999px;
  background: rgba(13, 148, 136, 0.18);
  border: 1px solid rgba(45, 212, 191, 0.25);
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 600;
}

.v3-footer-col {
  display: grid;
  align-content: start;
  gap: 10px;
}

.v3-footer-col h3 {
  margin: 0 0 6px;
  color: #FFFFFF;
  font-size: 14.5px;
  font-weight: 700;
}

.v3-footer-col a,
.v3-footer-col span {
  color: #CBD5E1;
  font-size: 14px;
  line-height: 21px;
  text-decoration: none;
  transition: color 150ms ease;
}

.v3-footer-col a:hover {
  color: #5EEAD4;
}

.v3-hotline-card {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 14px;
  margin-bottom: 4px;
  border-radius: 14px;
  background: rgba(30, 41, 59, 0.78);
  border: 1px solid rgba(45, 212, 191, 0.3);
  transition: border-color 150ms ease, background-color 150ms ease, transform 150ms ease;
}

.v3-hotline-card:hover {
  border-color: #2DD4BF;
  background: rgba(15, 118, 110, 0.24);
  transform: translateY(-1px);
}

.v3-hotline-icon {
  width: 40px;
  height: 40px;
  border-radius: 999px;
  background: rgba(13, 148, 136, 0.24);
  color: #5EEAD4 !important;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
}

.v3-hotline-copy {
  display: grid;
  gap: 2px;
  min-width: 0;
}

.v3-hotline-copy strong {
  color: #FFFFFF;
  font-size: 16px;
  font-weight: 700;
  line-height: 1.25;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.v3-hotline-copy small {
  color: #CBD5E1;
  font-size: 12px;
  font-weight: 500;
  line-height: 1.35;
}

.v3-contact-line {
  display: inline-flex;
  align-items: flex-start;
  gap: 8px;
}

.v3-contact-line svg {
  flex-shrink: 0;
  margin-top: 3px;
  color: #2DD4BF;
}

.v3-hours-text {
  display: inline-flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 7px;
  color: #E2E8F0 !important;
  font-weight: 500;
}

.v3-hours-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: #10B981;
  box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.22);
  flex-shrink: 0;
}

.v3-footer-bottom {
  width: min(1240px, calc(100% - 32px));
  margin: 40px auto 0;
  padding-top: 24px;
  border-top: 1px solid #1E293B;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  font-size: 13px;
  color: #94A3B8;
}

.v3-staff-link {
  color: #CBD5E1;
  text-decoration: none;
  font-size: 13px;
  font-weight: 500;
  transition: color 150ms ease;
}

.v3-staff-link:hover {
  color: #5EEAD4;
  text-decoration: underline;
}

@media (max-width: 960px) {
  .v3-footer-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 768px) {
  .v3-public-footer {
    padding: 44px 0 96px;
  }
}

@media (max-width: 560px) {
  .v3-footer-grid {
    grid-template-columns: 1fr;
    gap: 26px;
  }

  .v3-footer-bottom {
    margin-top: 32px;
  }
}
</style>
