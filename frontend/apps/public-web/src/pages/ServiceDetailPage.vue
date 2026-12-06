<script setup lang="ts">
import { ArrowRight, Calendar, Clock, Phone, ShieldCheck, Stethoscope } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  buildPublicRelatedServices,
  buildPublicServiceDetail,
  findPublicServiceBySlug,
  type PublicServiceDetail
} from "../components/publicServiceDetailModel";
import { bookingRoutePath, homeRoutePath, servicesRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const imageFailed = ref(false);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const slug = computed(() => String(route.params.slug ?? ""));
const activeService = computed(() => findPublicServiceBySlug(services.value, slug.value));
const detail = computed<PublicServiceDetail | null>(() => {
  if (!activeService.value) {
    return null;
  }

  const model = buildPublicServiceDetail(activeService.value, staff.value);
  return {
    ...model,
    relatedServices: buildPublicRelatedServices(activeService.value, services.value)
  };
});
const bookingUrl = computed(() =>
  activeService.value ? `${bookingRoutePath}?service=${encodeURIComponent(activeService.value.id)}` : bookingRoutePath
);

onMounted(async () => {
  try {
    const [snapshotRes, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    services.value = serviceResult.items;
    staff.value = staffResult.items;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải thông tin chi tiết dịch vụ.";
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="service-detail-public">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="servicesRoutePath"
      back-label="Quay lại Danh sách Dịch vụ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Dịch vụ khám', to: servicesRoutePath },
        { label: activeService?.name ?? 'Chi tiết dịch vụ' }
      ]"
    />

    <div class="container page-wrap">
      <p v-if="isLoading" class="load-note">Đang tải thông tin dịch vụ...</p>
      <p v-else-if="loadError" class="load-note error-note">{{ loadError }}</p>

      <section v-else-if="!detail || !activeService" class="not-found-box" aria-live="polite">
        <h1>Không tìm thấy dịch vụ</h1>
        <p>Dịch vụ này hiện chưa được công khai hoặc đã cập nhật tên mới. Vui lòng xem danh sách dịch vụ đang mở.</p>
        <RouterLink :to="servicesRoutePath" class="btn-primary">Xem tất cả dịch vụ</RouterLink>
      </section>

      <template v-else>
        <section class="hero-section" aria-labelledby="service-detail-title">
          <div class="hero-main">
            <div v-if="!imageFailed" class="image-wrap">
              <img :src="detail.imageUrl" :alt="activeService.name" @error="imageFailed = true" />
            </div>
            <div v-else class="image-fallback">
              <Stethoscope :size="48" :stroke-width="1.6" aria-hidden="true" />
              <strong>{{ activeService.name }}</strong>
            </div>

            <span class="cat-badge">{{ detail.categoryLabel }}</span>
            <h1 id="service-detail-title">{{ activeService.name }}</h1>

            <div class="meta-grid" aria-label="Thông tin nhanh">
              <div class="meta-card">
                <span>Chi phí tham khảo</span>
                <strong>{{ detail.priceLabel }}</strong>
              </div>
              <div class="meta-card">
                <span>Thời lượng dự kiến</span>
                <strong>{{ detail.durationLabel }}</strong>
              </div>
              <div class="meta-card">
                <span>Bác sĩ phụ trách</span>
                <strong>{{ detail.doctorCountLabel }}</strong>
              </div>
            </div>
          </div>

          <aside class="booking-card" aria-label="Đặt lịch dịch vụ">
            <span class="sticky-chip">
              <ShieldCheck :size="14" :stroke-width="2" aria-hidden="true" />
              Không cần đăng nhập · Không cần đặt cọc
            </span>
            <h2>Đặt lịch dịch vụ này</h2>
            <p>Chọn khung giờ khám phù hợp và nhận xác nhận lịch hẹn ngay trong 60 giây.</p>
            <RouterLink :to="bookingUrl" class="btn-primary">
              <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám ngay</span>
            </RouterLink>
            <a :href="`tel:${brand.phone}`" class="btn-secondary">
              <Phone :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Gọi tư vấn {{ brand.phone }}</span>
            </a>
            <span class="booking-footnote">
              <Clock :size="14" :stroke-width="2" aria-hidden="true" />
              Tiếp nhận Thứ 2 – Chủ nhật (07:30 – 20:00)
            </span>
          </aside>
        </section>

        <section class="detail-body">
          <aside class="side-nav" aria-label="Mục lục nội dung">
            <p>Nội dung trên trang</p>
            <a v-for="section in detail.sections" :key="section.id" :href="`#${section.id}`">
              {{ section.title }}
            </a>
            <a href="#pricing">Bảng chi phí tham khảo</a>
            <a href="#related">Dịch vụ liên quan</a>
          </aside>

          <div class="content-stack">
            <article
              v-for="section in detail.sections"
              :id="section.id"
              :key="section.id"
              class="content-block"
            >
              <div class="block-title">
                <span class="dot" aria-hidden="true"></span>
                <h2>{{ section.title }}</h2>
              </div>
              <p>{{ section.body }}</p>
            </article>

            <article id="pricing" class="content-block">
              <h2>Bảng chi phí tham khảo</h2>
              <div class="pricing-list">
                <div v-for="row in detail.pricingRows" :key="row.label" class="pricing-row">
                  <span>{{ row.label }}</span>
                  <strong>{{ row.priceLabel }}</strong>
                </div>
              </div>
            </article>
          </div>
        </section>

        <section id="related" class="related-section" aria-labelledby="related-title">
          <h2 id="related-title">Dịch vụ liên quan</h2>
          <div class="related-grid">
            <RouterLink
              v-for="service in detail.relatedServices"
              :key="service.id"
              :to="`/services/${service.slug}`"
              class="related-card"
            >
              <strong>{{ service.name }}</strong>
              <div class="related-foot">
                <span>{{ service.priceLabel }}</span>
                <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
              </div>
            </RouterLink>
          </div>
        </section>
      </template>
    </div>

    <PublicSiteFooter
      :brand-name="brand.brandName"
      :phone="brand.phone"
      :email="brand.email"
      :address="brand.address"
    />
  </main>
</template>

<style scoped>
.service-detail-public {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.page-wrap {
  padding: 32px 0 64px;
  display: grid;
  gap: 32px;
}

.load-note {
  margin: 0;
  color: #0F766E;
  font-weight: 600;
}

.error-note {
  color: #DC2626;
}

.not-found-box {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 40px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.hero-section {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 360px;
  gap: 28px;
  align-items: start;
}

.hero-main {
  display: grid;
  gap: 16px;
}

.image-wrap {
  border-radius: 20px;
  overflow: hidden;
  border: 1px solid #E2E8F0;
}

.image-wrap img {
  width: 100%;
  height: 320px;
  object-fit: cover;
  display: block;
}

.image-fallback {
  height: 260px;
  border-radius: 20px;
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  align-content: center;
  gap: 10px;
}

.cat-badge {
  width: fit-content;
  padding: 4px 12px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.hero-main h1 {
  margin: 0;
  font-size: clamp(26px, 3.6vw, 36px);
  line-height: 1.25;
  font-weight: 800;
}

.meta-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.meta-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 14px 16px;
  display: grid;
  gap: 4px;
}

.meta-card span {
  font-size: 12px;
  color: #64748B;
  font-weight: 600;
}

.meta-card strong {
  font-size: 16px;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.booking-card {
  position: sticky;
  top: 96px;
  background: #FFFFFF;
  border: 1.5px solid #99F6E4;
  border-radius: 20px;
  padding: 24px;
  display: grid;
  gap: 14px;
  box-shadow: 0 12px 28px rgba(13, 148, 136, 0.08);
}

.sticky-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 5px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.booking-card h2 {
  margin: 0;
  font-size: 20px;
}

.booking-card p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #475569;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 999px;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
}

.btn-primary {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.booking-footnote {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: #64748B;
}

.detail-body {
  display: grid;
  grid-template-columns: 240px minmax(0, 1fr);
  gap: 28px;
  align-items: start;
}

.side-nav {
  position: sticky;
  top: 96px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 18px;
  display: grid;
  gap: 6px;
}

.side-nav p {
  margin: 0 0 6px;
  font-size: 12px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
}

.side-nav a {
  padding: 8px 10px;
  border-radius: 10px;
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.side-nav a:hover {
  background: #F0FDFA;
  color: #0F766E;
}

.content-stack {
  display: grid;
  gap: 20px;
}

.content-block {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 24px 28px;
  display: grid;
  gap: 10px;
}

.block-title {
  display: flex;
  align-items: center;
  gap: 10px;
}

.dot {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  background: #0D9488;
}

.content-block h2,
.related-section h2 {
  margin: 0;
  font-size: 20px;
}

.content-block p {
  margin: 0;
  color: #334155;
  font-size: 15px;
  line-height: 1.65;
}

.pricing-list {
  display: grid;
  gap: 10px;
}

.pricing-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 12px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.pricing-row strong {
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.related-section {
  display: grid;
  gap: 16px;
}

.related-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.related-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px;
  display: grid;
  gap: 12px;
  text-decoration: none;
  color: #0F172A;
}

.related-card:hover {
  border-color: #0D9488;
}

.related-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  color: #0F766E;
  font-weight: 700;
}

@media (max-width: 960px) {
  .hero-section,
  .detail-body,
  .related-grid {
    grid-template-columns: 1fr;
  }

  .booking-card,
  .side-nav {
    position: static;
  }
}

@media (max-width: 640px) {
  .meta-grid {
    grid-template-columns: 1fr;
  }
}
</style>
