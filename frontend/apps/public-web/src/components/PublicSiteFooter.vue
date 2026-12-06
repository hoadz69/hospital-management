<script setup lang="ts">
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
    brandName: "ClinicOS",
    phone: "1900 6688",
    email: "care@clinicos.vn",
    address: "123 Lê Lợi, Quận 1, TP.HCM"
  }
);

const patientTarget = computed(() =>
  readPatientSession() ? patientDashboardRoutePath : `${authLoginRoutePath}?tab=patient`
);
</script>

<template>
  <footer class="v3-public-footer">
    <div class="v3-footer-grid">
      <div class="v3-footer-brand">
        <div class="v3-footer-logo">
          <span aria-hidden="true">+</span>
          <strong>{{ props.brandName }}</strong>
        </div>
        <p>
          Hệ thống phòng khám đa khoa chuẩn quốc tế — Đặt lịch khám trực tuyến, theo dõi hồ sơ y khoa và kết nối bác sĩ chuyên khoa 24/7.
        </p>
      </div>

      <div class="v3-footer-col">
        <h3>Khám phá</h3>
        <RouterLink :to="homeRoutePath">Trang chủ</RouterLink>
        <RouterLink :to="aboutRoutePath">Giới thiệu</RouterLink>
        <RouterLink :to="servicesRoutePath">Dịch vụ</RouterLink>
        <RouterLink :to="doctorsRoutePath">Đội ngũ bác sĩ</RouterLink>
        <RouterLink :to="pricingRoutePath">Bảng giá</RouterLink>
      </div>

      <div class="v3-footer-col">
        <h3>Hỗ trợ & Bệnh nhân</h3>
        <RouterLink :to="blogListRoutePath">Blog sức khỏe</RouterLink>
        <RouterLink :to="faqRoutePath">Hỏi đáp (FAQ)</RouterLink>
        <RouterLink :to="bookingRoutePath">Đặt lịch khám</RouterLink>
        <RouterLink :to="patientTarget">Cổng bệnh nhân</RouterLink>
        <RouterLink :to="contactRoutePath">Liên hệ</RouterLink>
      </div>

      <div class="v3-footer-col">
        <h3>Thông tin liên hệ</h3>
        <a :href="`tel:${props.phone}`">Hotline: {{ props.phone }}</a>
        <a :href="`mailto:${props.email}`">{{ props.email }}</a>
        <span>{{ props.address }}</span>
        <span>Thứ 2 – Chủ nhật: 07:30 – 20:00</span>
      </div>
    </div>

    <div class="v3-footer-bottom">
      <span>© {{ new Date().getFullYear() }} {{ props.brandName }} · Calm Clinical Care Platform</span>
      <span>Bảo mật dữ liệu y tế chuẩn HIPAA & Nghị định 13</span>
    </div>
  </footer>
</template>

<style scoped>
.v3-public-footer {
  background: #0F172A;
  color: #CBD5E1;
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
  padding: 56px 0 32px;
}

.v3-footer-grid {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  display: grid;
  grid-template-columns: 1.4fr repeat(3, minmax(0, 1fr));
  gap: 32px;
}

.v3-footer-logo {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #FFFFFF;
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: 18px;
  font-weight: 800;
  margin-bottom: 14px;
}

.v3-footer-logo span {
  display: inline-grid;
  place-items: center;
  width: 32px;
  height: 32px;
  border-radius: 8px;
  background: #0D7A72;
  color: #FFFFFF;
  font-weight: 900;
}

.v3-footer-brand p {
  margin: 0;
  font-size: 14px;
  line-height: 22px;
  color: #94A3B8;
  max-width: 340px;
}

.v3-footer-col {
  display: grid;
  align-content: start;
  gap: 10px;
}

.v3-footer-col h3 {
  margin: 0 0 6px;
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
}

.v3-footer-col a,
.v3-footer-col span {
  color: #94A3B8;
  font-size: 14px;
  line-height: 20px;
  text-decoration: none;
}

.v3-footer-col a:hover {
  color: #5EEAD4;
}

.v3-footer-bottom {
  width: min(1240px, calc(100% - 32px));
  margin: 40px auto 0;
  padding-top: 24px;
  border-top: 1px solid #1E293B;
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 12px;
  font-size: 13px;
  color: #64748B;
}

@media (max-width: 900px) {
  .v3-footer-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 560px) {
  .v3-footer-grid {
    grid-template-columns: 1fr;
  }
}
</style>
