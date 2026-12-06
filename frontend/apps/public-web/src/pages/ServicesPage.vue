<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowRight,
  Check,
  Clock,
  FlaskConical,
  HeartPulse,
  ScanLine,
  ShieldCheck,
  SlidersHorizontal,
  Smile,
  Sparkles,
  Stethoscope
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onMounted, ref } from "vue";
import type { ClinicService, WebsiteSettings } from "@clinic-saas/shared-types";
import { RouterLink } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  buildPublicServiceFilters,
  filterPublicServiceCards,
  toPublicServiceCard,
  type PublicServiceIconKey
} from "../components/publicServicesV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const selectedCategories = ref<string[]>([]);
const selectedInsuranceProviders = ref<string[]>([]);

const serviceIconMap: Record<PublicServiceIconKey, Component> = {
  stethoscope: Stethoscope,
  heart: HeartPulse,
  smile: Smile,
  sparkles: Sparkles,
  apple: Apple,
  activity: Activity,
  flask: FlaskConical,
  scan: ScanLine,
  shield: ShieldCheck
};

const insuranceOptions = ["BHYT", "Bảo Việt", "Manulife", "Prudential"] as const;

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const serviceCards = computed(() =>
  services.value
    .filter((service) => service.status === "active")
    .map((service, index) => toPublicServiceCard(service, index))
);
const filters = computed(() => buildPublicServiceFilters(serviceCards.value));
const visibleCards = computed(() => filterPublicServiceCards(serviceCards.value, selectedCategories.value));

const resultText = computed(() => {
  const count = visibleCards.value.length;
  return count > 0 ? `Hiển thị ${count} dịch vụ chuyên khoa` : "Chưa có dịch vụ phù hợp bộ lọc";
});

onMounted(async () => {
  try {
    const [snapshotRes, serviceRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices()
    ]);
    settings.value = snapshotRes.data.settings;
    services.value = serviceRes.items;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải danh sách dịch vụ lúc này.";
  } finally {
    isLoading.value = false;
  }
});

function toggleCategory(label: string) {
  selectedCategories.value = selectedCategories.value.includes(label)
    ? selectedCategories.value.filter((item) => item !== label)
    : [...selectedCategories.value, label];
}

function toggleInsuranceProvider(provider: string) {
  selectedInsuranceProviders.value = selectedInsuranceProviders.value.includes(provider)
    ? selectedInsuranceProviders.value.filter((item) => item !== provider)
    : [...selectedInsuranceProviders.value, provider];
}

function clearFilters() {
  selectedCategories.value = [];
  selectedInsuranceProviders.value = [];
}
</script>

<template>
  <main class="services-public">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Dịch vụ khám' }
      ]"
    />

    <section class="page-hero" aria-labelledby="public-services-title">
      <div class="container">
        <span class="eyebrow">DỊCH VỤ Y KHOA · {{ brand.brandName }}</span>
        <h1 id="public-services-title">Tất cả dịch vụ chuyên khoa</h1>
        <p>Lọc theo chuyên khoa, mức phí công khai và chế độ bảo hiểm hỗ trợ tại {{ brand.brandName }}.</p>
        <p v-if="isLoading" class="load-note">Đang tải danh sách dịch vụ...</p>
        <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>
      </div>
    </section>

    <section class="services-section">
      <div class="container services-layout">
        <aside class="filter-rail" aria-label="Bộ lọc dịch vụ">
          <div class="filter-title">
            <SlidersHorizontal :size="17" :stroke-width="2" aria-hidden="true" />
            <h2>Bộ lọc dịch vụ</h2>
          </div>

          <div class="filter-group">
            <p>Chuyên khoa</p>
            <button
              v-for="filter in filters"
              :key="filter.label"
              type="button"
              class="filter-option"
              :class="{ selected: selectedCategories.includes(filter.label) }"
              :aria-pressed="selectedCategories.includes(filter.label)"
              @click="toggleCategory(filter.label)"
            >
              <span class="checkmark" aria-hidden="true">
                <Check v-if="selectedCategories.includes(filter.label)" :size="12" :stroke-width="3" />
              </span>
              <span class="filter-label">{{ filter.label }}</span>
              <small>{{ filter.count }}</small>
            </button>
          </div>

          <div class="filter-group">
            <p>Bảo hiểm hỗ trợ</p>
            <button
              v-for="item in insuranceOptions"
              :key="item"
              type="button"
              class="filter-option"
              :class="{ selected: selectedInsuranceProviders.includes(item) }"
              :aria-pressed="selectedInsuranceProviders.includes(item)"
              @click="toggleInsuranceProvider(item)"
            >
              <span class="checkmark" aria-hidden="true">
                <Check v-if="selectedInsuranceProviders.includes(item)" :size="12" :stroke-width="3" />
              </span>
              <span class="filter-label">{{ item }}</span>
            </button>
          </div>

          <div class="filter-help">
            <strong>Cần tư vấn chọn gói khám?</strong>
            <span>Gọi ngay hotline {{ brand.phone }} hoặc đặt lịch trực tuyến, bác sĩ sẽ tư vấn chi tiết tại phòng khám.</span>
          </div>
        </aside>

        <div class="services-panel">
          <div class="result-bar" aria-live="polite">
            <p>{{ resultText }}</p>
            <button
              v-if="selectedCategories.length > 0 || selectedInsuranceProviders.length > 0"
              type="button"
              class="clear-btn"
              @click="clearFilters"
            >
              Xóa bộ lọc
            </button>
          </div>

          <div class="service-grid" aria-label="Danh sách dịch vụ">
            <article v-for="service in visibleCards" :key="service.id" class="service-card">
              <div class="card-top">
                <span class="service-icon" :class="service.iconTone" aria-hidden="true">
                  <component :is="serviceIconMap[service.icon]" :size="20" :stroke-width="2" />
                </span>
                <span class="duration-pill">
                  <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                  {{ service.durationLabel }}
                </span>
              </div>

              <span class="cat-tag">{{ service.categoryLabel }}</span>
              <h2>{{ service.name }}</h2>
              <p>{{ service.description }}</p>

              <div class="card-footer">
                <strong>{{ service.priceLabel }}</strong>
                <div class="card-actions">
                  <RouterLink :to="`/services/${service.slug}`" class="detail-link">
                    <span>Chi tiết</span>
                    <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                  </RouterLink>
                  <RouterLink :to="`${bookingRoutePath}?service=${encodeURIComponent(service.id)}`" class="book-pill">
                    Đặt lịch
                  </RouterLink>
                </div>
              </div>
            </article>

            <div v-if="!isLoading && visibleCards.length === 0" class="empty-box">
              <h3>Không có dịch vụ khớp bộ lọc hiện tại</h3>
              <p>Hãy bỏ chọn một vài tiêu chí lọc để xem đầy đủ danh mục dịch vụ khám.</p>
              <button type="button" class="clear-btn" @click="clearFilters">Xem tất cả dịch vụ</button>
            </div>
          </div>
        </div>
      </div>
    </section>

    <PublicSiteFooter
      :brand-name="brand.brandName"
      :phone="brand.phone"
      :email="brand.email"
      :address="brand.address"
    />
  </main>
</template>

<style scoped>
.services-public {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

.page-hero {
  padding: 40px 0 32px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.eyebrow {
  display: inline-block;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.page-hero h1 {
  margin: 0 0 8px;
  font-size: clamp(28px, 3.8vw, 40px);
  font-weight: 800;
}

.page-hero p {
  margin: 0;
  color: #475569;
  font-size: 15.5px;
  line-height: 1.6;
}

.load-note {
  margin-top: 10px !important;
  font-size: 13.5px !important;
  font-weight: 600;
  color: #0F766E !important;
}

.error-note {
  color: #DC2626 !important;
}

.services-section {
  padding: 36px 0 64px;
}

.services-layout {
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr);
  gap: 28px;
  align-items: start;
}

.filter-rail {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 20px;
}

.filter-title {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.filter-title h2 {
  margin: 0;
  font-size: 16px;
  color: #0F172A;
}

.filter-group {
  display: grid;
  gap: 8px;
}

.filter-group p {
  margin: 0;
  font-size: 12px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.filter-option {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  border: 0;
  background: transparent;
  padding: 6px 0;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 500;
  text-align: left;
  cursor: pointer;
}

.filter-label {
  flex: 1;
}

.filter-option small {
  padding: 2px 8px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #64748B;
  font-size: 12px;
  font-weight: 700;
}

.checkmark {
  width: 18px;
  height: 18px;
  border-radius: 5px;
  border: 1.5px solid #CBD5E1;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.filter-option.selected .checkmark {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.filter-help {
  padding: 14px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  display: grid;
  gap: 6px;
}

.filter-help strong {
  font-size: 13.5px;
  color: #0F766E;
}

.filter-help span {
  font-size: 12.5px;
  line-height: 1.55;
  color: #475569;
}

.services-panel {
  display: grid;
  gap: 18px;
}

.result-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.result-bar p {
  margin: 0;
  font-size: 14.5px;
  font-weight: 600;
  color: #475569;
}

.clear-btn {
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  background: #FFFFFF;
  color: #0F766E;
  padding: 7px 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.service-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
}

.service-card {
  display: grid;
  grid-template-rows: auto auto auto 1fr auto;
  gap: 10px;
  padding: 22px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.service-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  background: #CCFBF1;
  color: #0F766E;
}

.service-icon.service-tone-rose { background: #FFE4E6; color: #BE123C; }
.service-icon.service-tone-violet { background: #EDE9FE; color: #6D28D9; }
.service-icon.service-tone-amber { background: #FEF3C7; color: #B45309; }
.service-icon.service-tone-emerald { background: #D1FAE5; color: #047857; }
.service-icon.service-tone-sky { background: #E0F2FE; color: #0369A1; }

.duration-pill {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.cat-tag {
  width: fit-content;
  font-size: 12px;
  font-weight: 700;
  color: #0D9488;
}

.service-card h2 {
  margin: 0;
  font-size: 17.5px;
  line-height: 1.4;
}

.service-card p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #475569;
}

.card-footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 14px;
  border-top: 1px solid #F1F5F9;
}

.card-footer strong {
  color: #0F766E;
  font-size: 17px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.card-actions {
  display: inline-flex;
  align-items: center;
  gap: 10px;
}

.detail-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.detail-link:hover {
  color: #0F766E;
}

.book-pill {
  display: inline-flex;
  align-items: center;
  padding: 7px 14px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.book-pill:hover {
  background: #0F766E;
}

.empty-box {
  grid-column: 1 / -1;
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 18px;
  padding: 36px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.empty-box h3,
.empty-box p {
  margin: 0;
}

.empty-box p {
  color: #475569;
  font-size: 14px;
}

@media (max-width: 960px) {
  .services-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .service-grid {
    grid-template-columns: 1fr;
  }
}
</style>
