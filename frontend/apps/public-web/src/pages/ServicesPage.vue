<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";
import {
  buildPublicServiceFilters,
  filterPublicServiceCards,
  toPublicServiceCard
} from "../components/publicServicesV3Model";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

type PublicServiceCard = ReturnType<typeof toPublicServiceCard>;

const services = ref<ClinicService[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const selectedCategories = ref<string[]>([]);
const selectedInsuranceProviders = ref<string[]>([]);
const serviceFilterDraft = ref("");
const serviceActionDraft = ref<{
  label: string;
  title: string;
  detail: string;
  backendScope: string;
} | null>(null);

const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));
const serviceCards = computed(() =>
  services.value
    .filter((service) => service.status === "active")
    .map((service, index) => toPublicServiceCard(service, index))
);
const filters = computed(() => buildPublicServiceFilters(serviceCards.value));
const visibleCards = computed(() => filterPublicServiceCards(serviceCards.value, selectedCategories.value));
const resultText = computed(() => {
  const count = visibleCards.value.length;
  return count > 0 ? `Hien thi ${count} dich vu cong khai` : "Chua co dich vu phu hop";
});
const insuranceSummary = computed(() =>
  selectedInsuranceProviders.value.length > 0
    ? `Bao hiem: ${selectedInsuranceProviders.value.join(", ")}`
    : "Chua chon bao hiem"
);

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.listServices();
    services.value = result.items;
    source.value = result.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc danh sach dich vu.";
  } finally {
    isLoading.value = false;
  }
});

function toggleCategory(label: string) {
  selectedCategories.value = selectedCategories.value.includes(label)
    ? selectedCategories.value.filter((item) => item !== label)
    : [...selectedCategories.value, label];
  serviceFilterDraft.value = `${label}: da cap nhat filter chuyen khoa local; service catalog API filter audit van la backend slice sau.`;
}

function toggleInsuranceProvider(provider: string) {
  selectedInsuranceProviders.value = selectedInsuranceProviders.value.includes(provider)
    ? selectedInsuranceProviders.value.filter((item) => item !== provider)
    : [...selectedInsuranceProviders.value, provider];
  serviceFilterDraft.value = `${provider}: da ghi nhan filter bao hiem local; insurance acceptance matrix API van la provider/backend slice sau.`;
}

function clearFilters() {
  selectedCategories.value = [];
  selectedInsuranceProviders.value = [];
  serviceFilterDraft.value = "Da xoa filter local; API-side filter/pagination van la backend slice sau.";
}

function recordBookingIntent(surface: "topbar" | "pricing-nav" = "topbar") {
  const surfaceLabel = surface === "pricing-nav" ? "Bang gia nav" : "Topbar";
  serviceActionDraft.value = {
    label: "Local services booking intent",
    title: "Dat lich tu danh sach dich vu",
    detail: `${surfaceLabel}: ${resultText.value}; ${insuranceSummary.value}.`,
    backendScope:
      "Booking intent analytics, selected filter attribution, eligibility precheck va pricing snapshot van la backend/provider slice sau."
  };
}

function recordServiceDetailIntent(service: PublicServiceCard) {
  serviceActionDraft.value = {
    label: "Local service detail intent",
    title: service.name,
    detail: `Mo chi tiet dich vu voi gia hien thi ${service.priceLabel} va thoi luong ${service.durationLabel}.`,
    backendScope:
      "Service detail analytics, CMS click attribution, ranking feedback va pricing audit persistence van la Website CMS/search API slice sau."
  };
}
</script>

<template>
  <main class="services-public">
    <nav class="site-nav" aria-label="Website navigation">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>
      <div class="nav-links">
        <RouterLink to="/">Trang chu</RouterLink>
        <RouterLink to="/search">Tim kiem</RouterLink>
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <RouterLink to="/booking" @click="recordBookingIntent('pricing-nav')">Bang gia</RouterLink>
        <RouterLink to="/contact">Ve chung toi</RouterLink>
      </div>
      <RouterLink to="/booking" class="topbar-cta" @click="recordBookingIntent">Dat lich ngay</RouterLink>
    </nav>

    <section class="page-heading" aria-labelledby="public-services-title">
      <div class="heading-kicker">
        <p>Dich vu y te</p>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>
      <h1 id="public-services-title">Tat ca dich vu tai ClinicOS</h1>
      <p>Loc theo chuyen khoa, muc gia va bao hiem ap dung tai {{ mockTenant.clinicName }}.</p>
      <p v-if="isLoading" class="load-state">Dang tai danh sach dich vu...</p>
      <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
    </section>

    <section class="services-body">
      <aside class="filter-rail" aria-label="Bo loc dich vu">
        <h2>Bo loc</h2>

        <div class="filter-group">
          <p>Chuyen khoa</p>
          <button
            v-for="filter in filters"
            :key="filter.label"
            type="button"
            class="filter-option"
            :class="{ selected: selectedCategories.includes(filter.label) }"
            :aria-pressed="selectedCategories.includes(filter.label)"
            @click="toggleCategory(filter.label)"
          >
            <span class="checkmark" aria-hidden="true"></span>
            <span>{{ filter.label }}</span>
            <small>{{ filter.count }}</small>
          </button>
        </div>

        <div class="filter-group">
          <p>Khoang gia (VND)</p>
          <div class="price-track" aria-hidden="true"></div>
          <div class="price-range">
            <span>200K</span>
            <span>5M</span>
          </div>
        </div>

        <div class="filter-group">
          <p>Bao hiem</p>
          <button
            v-for="item in ['BHYT', 'Bao Viet', 'Manulife', 'Prudential']"
            :key="item"
            type="button"
            class="filter-option"
            :class="{ selected: selectedInsuranceProviders.includes(item) }"
            :aria-pressed="selectedInsuranceProviders.includes(item)"
            @click="toggleInsuranceProvider(item)"
          >
            <span class="checkmark" aria-hidden="true"></span>
            <span>{{ item }}</span>
          </button>
        </div>

        <div class="filter-help">
          <strong>Can tu van?</strong>
          <span>Chon dich vu va dat lich, phong kham se xac nhan lai khung gio phu hop.</span>
        </div>
      </aside>

      <div class="services-panel">
        <div class="result-row" aria-live="polite">
          <p>{{ resultText }} · {{ insuranceSummary }}</p>
          <button v-if="selectedCategories.length > 0 || selectedInsuranceProviders.length > 0" type="button" @click="clearFilters">
            Xoa bo loc
          </button>
        </div>
        <section v-if="serviceFilterDraft" class="service-filter-draft-card" aria-label="Service filter draft local">
          <p>Local service filter draft</p>
          <strong>{{ serviceFilterDraft }}</strong>
        </section>
        <section v-if="serviceActionDraft" class="service-action-draft-card" aria-labelledby="service-action-draft-title">
          <p>{{ serviceActionDraft.label }}</p>
          <h2 id="service-action-draft-title">{{ serviceActionDraft.title }}</h2>
          <span>{{ serviceActionDraft.detail }}</span>
          <small>{{ serviceActionDraft.backendScope }}</small>
        </section>

        <div class="service-grid" aria-label="Danh sach dich vu">
          <article v-for="service in visibleCards" :key="service.id" class="service-card">
            <div class="service-icon" :class="service.iconTone" aria-hidden="true">{{ service.icon }}</div>
            <h2>{{ service.name }}</h2>
            <p>{{ service.description }} · {{ service.durationLabel }}</p>
            <div class="card-footer">
              <strong>{{ service.priceLabel }}</strong>
              <RouterLink :to="`/services/${service.slug}`" @click="recordServiceDetailIntent(service)">Xem chi tiet &gt;</RouterLink>
            </div>
          </article>

          <p v-if="!isLoading && visibleCards.length === 0" class="empty-state">
            Chua co dich vu cong khai phu hop voi bo loc hien tai.
          </p>
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.services-public {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.site-nav,
.brand-mark,
.nav-links,
.heading-kicker,
.services-body,
.filter-option,
.price-range,
.result-row,
.card-footer {
  display: flex;
  align-items: center;
}

.site-nav {
  justify-content: space-between;
  gap: 32px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 7vw, 64px);
}

.brand-mark,
.nav-links a,
.topbar-cta,
.card-footer a {
  text-decoration: none;
}

.brand-mark {
  gap: 8px;
  color: var(--color-text-primary);
}

.brand-mark span {
  width: 28px;
  height: 28px;
  border-radius: 999px;
  background: var(--color-brand-primary);
}

.brand-mark strong {
  font-size: 18px;
  font-weight: 900;
}

.nav-links {
  flex: 1;
  justify-content: center;
  gap: 24px;
}

.nav-links a {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 650;
}

.nav-links a.router-link-active {
  color: var(--color-brand-primary);
  font-weight: 850;
}

.topbar-cta {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  border-radius: 8px;
  background: var(--color-brand-primary);
  padding: 0 22px;
  color: var(--color-on-brand);
  font-size: 14px;
  font-weight: 850;
}

.page-heading {
  display: grid;
  gap: 8px;
  padding: 56px clamp(16px, 7vw, 64px) 32px;
}

.heading-kicker,
.result-row,
.card-footer {
  gap: 10px;
}

.heading-kicker {
  flex-wrap: wrap;
}

.heading-kicker p,
.page-heading h1,
.page-heading > p,
.filter-rail h2,
.filter-group p,
.result-row p,
.service-card h2,
.service-card p,
.empty-state {
  margin: 0;
}

.heading-kicker p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 850;
  letter-spacing: 0;
  text-transform: uppercase;
}

.page-heading h1 {
  color: var(--color-text-primary);
  font-size: 40px;
  line-height: 48px;
}

.page-heading > p,
.load-state,
.result-row p,
.service-card p {
  color: var(--color-text-secondary);
  font-size: 15px;
  font-weight: 600;
}

.load-state {
  font-size: 13px;
  font-weight: 750;
}

.error-state {
  color: var(--color-status-danger);
}

.services-body {
  align-items: flex-start;
  gap: 32px;
  padding: 0 clamp(16px, 7vw, 64px) 48px;
}

.filter-rail,
.service-filter-draft-card,
.service-action-draft-card,
.service-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
}

.filter-rail {
  width: 280px;
  flex: 0 0 280px;
  display: grid;
  gap: 20px;
  padding: 24px;
}

.filter-rail h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 22px;
}

.filter-group {
  display: grid;
  gap: 10px;
}

.filter-group p {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 850;
  letter-spacing: 0;
  text-transform: uppercase;
}

.filter-option {
  width: 100%;
  gap: 10px;
  border: 0;
  background: transparent;
  padding: 6px 0;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 650;
  text-align: left;
  cursor: pointer;
}

.filter-option small {
  color: var(--color-text-muted);
  font-size: 12px;
}

.checkmark {
  width: 18px;
  height: 18px;
  display: inline-grid;
  flex: 0 0 18px;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 900;
}

.filter-option.selected .checkmark {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
}

.filter-option.selected .checkmark::after {
  width: 8px;
  height: 4px;
  border-bottom: 2px solid var(--color-on-brand);
  border-left: 2px solid var(--color-on-brand);
  content: "";
  transform: translateY(-1px) rotate(-45deg);
}

.price-track {
  height: 6px;
  border-radius: 999px;
  background: var(--color-surface-muted);
}

.price-range {
  justify-content: space-between;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 650;
}

.filter-help {
  display: grid;
  gap: 4px;
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-brand-secondary) 44%, var(--color-surface-elevated));
  padding: 10px 12px;
}

.filter-help strong {
  color: var(--color-text-secondary);
  font-size: 10px;
  letter-spacing: 0;
  text-transform: uppercase;
}

.filter-help span {
  color: var(--color-text-primary);
  font-size: 11px;
  line-height: 16px;
}

.services-panel {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 16px;
}

.service-filter-draft-card,
.service-action-draft-card {
  display: grid;
  gap: 4px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.service-filter-draft-card p,
.service-filter-draft-card strong,
.service-action-draft-card p,
.service-action-draft-card h2,
.service-action-draft-card span,
.service-action-draft-card small {
  margin: 0;
}

.service-filter-draft-card p,
.service-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.service-filter-draft-card strong,
.service-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 850;
}

.service-action-draft-card h2 {
  font-size: 16px;
  line-height: 22px;
}

.service-action-draft-card span,
.service-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.result-row {
  justify-content: space-between;
}

.result-row button {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 8px 12px;
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 850;
  cursor: pointer;
}

.service-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.service-card {
  min-height: 170px;
  display: grid;
  align-content: start;
  gap: 12px;
  overflow: hidden;
  padding: 24px;
}

.service-icon {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
}

.service-tone-blue {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.service-tone-amber {
  background: var(--color-status-warning);
  color: var(--color-on-brand);
}

.service-tone-coral {
  background: var(--color-brand-secondary);
}

.service-tone-teal {
  background: var(--color-brand-accent);
}

.service-tone-sky {
  background: var(--color-status-info);
  color: var(--color-on-brand);
}

.service-tone-violet {
  background: var(--color-status-specialty);
  color: var(--color-on-brand);
}

.service-card h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 22px;
}

.service-card p {
  font-size: 13px;
  line-height: 20px;
}

.card-footer {
  justify-content: space-between;
  padding-top: 8px;
}

.card-footer strong {
  color: var(--color-brand-primary);
  font-size: 14px;
}

.card-footer a {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 850;
}

.empty-state {
  grid-column: 1 / -1;
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 750;
}

@media (max-width: 1180px) {
  .service-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 860px) {
  .nav-links,
  .topbar-cta {
    display: none;
  }

  .services-body {
    display: grid;
    grid-template-columns: 1fr;
  }

  .filter-rail {
    width: auto;
    max-width: none;
  }
}

@media (max-width: 560px) {
  .page-heading h1 {
    font-size: 32px;
    line-height: 40px;
  }

  .result-row {
    align-items: flex-start;
    flex-direction: column;
  }

  .service-grid {
    grid-template-columns: 1fr;
  }

  .card-footer {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
