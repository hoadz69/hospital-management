<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import {
  buildPublicRelatedServices,
  buildPublicServiceDetail,
  findPublicServiceBySlug,
  type PublicServiceDetail
} from "../components/publicServiceDetailModel";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

const route = useRoute();
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const serviceDetailActionDraft = ref<{
  label: string;
  title: string;
  detail: string;
  backendScope: string;
} | null>(null);

const slug = computed(() => String(route.params.slug ?? ""));
const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));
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
  activeService.value ? `/booking?service=${encodeURIComponent(activeService.value.id)}` : "/booking"
);

function recordBookingIntent(surface: "topbar" | "hero" | "pricing-nav") {
  const serviceName = activeService.value?.name ?? "Dich vu dang xem";
  const surfaceLabel = surface === "hero"
    ? "Hero"
    : surface === "pricing-nav"
      ? "Bang gia nav"
      : "Topbar";
  serviceDetailActionDraft.value = {
    label: "Local service booking intent",
    title: serviceName,
    detail: `${surfaceLabel} CTA da chuyen sang Booking voi service id hien tai.`,
    backendScope:
      "Booking intent analytics, service eligibility, pricing snapshot va attribution audit van la backend/provider slice sau."
  };
}

function recordPhoneIntent() {
  const serviceName = activeService.value?.name ?? "Dich vu dang xem";
  serviceDetailActionDraft.value = {
    label: "Local service phone intent",
    title: serviceName,
    detail: "Nguoi dung chon goi hotline tu trang chi tiet dich vu.",
    backendScope:
      "Call tracking, CRM lead capture, notification handoff va conversion audit van la provider/API slice sau."
  };
}

function recordRelatedServiceIntent(service: PublicServiceDetail["relatedServices"][number]) {
  serviceDetailActionDraft.value = {
    label: "Local related service intent",
    title: service.name,
    detail: `Chuyen sang dich vu lien quan voi gia hien thi ${service.priceLabel}.`,
    backendScope:
      "Related-service ranking, recommendation analytics va click attribution persistence van la Website CMS/search API slice sau."
  };
}

onMounted(async () => {
  try {
    const [serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);
    services.value = serviceResult.items;
    staff.value = staffResult.items;
    source.value = serviceResult.source === "api" ? "api" : staffResult.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc chi tiet dich vu.";
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="service-detail-public">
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
      </div>
      <RouterLink to="/booking" class="topbar-cta" @click="recordBookingIntent('topbar')">Dat lich ngay</RouterLink>
    </nav>

    <div class="breadcrumb" aria-label="Duong dan">
      <RouterLink to="/">Trang chu</RouterLink>
      <span>/</span>
      <RouterLink to="/services">Dich vu</RouterLink>
      <span>/</span>
      <strong>{{ activeService?.name ?? "Chi tiet dich vu" }}</strong>
      <StatusPill :label="sourceLabel" :tone="sourceTone" />
    </div>

    <p v-if="isLoading" class="load-state">Dang tai chi tiet dich vu...</p>
    <p v-else-if="loadError" class="load-state error-state">{{ loadError }}</p>
    <section v-else-if="!detail || !activeService" class="not-found-state" aria-live="polite">
      <h1>Khong tim thay dich vu</h1>
      <p>Dich vu nay chua cong khai hoac da duoc cap nhat. Vui long quay lai danh sach dich vu.</p>
      <RouterLink to="/services">Xem tat ca dich vu</RouterLink>
    </section>

    <template v-else>
      <section class="hero-section" aria-labelledby="service-detail-title">
        <div class="hero-copy">
          <img :src="detail.imageUrl" :alt="activeService.name" class="procedure-image" />
          <h1 id="service-detail-title">{{ activeService.name }}</h1>
          <div class="meta-grid" aria-label="Thong tin nhanh">
            <div class="meta-card">
              <span>Gia tu</span>
              <strong>{{ detail.priceLabel }}</strong>
            </div>
            <div class="meta-card accent">
              <span>Thoi gian</span>
              <strong>{{ detail.durationLabel }}</strong>
            </div>
            <div class="meta-card secondary">
              <span>Bac si phu trach</span>
              <strong>{{ detail.doctorCountLabel }}</strong>
            </div>
          </div>
        </div>

        <aside class="booking-card" aria-label="Dat lich dich vu">
          <span class="sticky-chip">Uu tien dat lich</span>
          <h2>Dat lich dich vu nay</h2>
          <p>Chon khung gio phu hop, phong kham se xac nhan lai thong tin truoc khi den kham.</p>
          <RouterLink :to="bookingUrl" class="primary-action" @click="recordBookingIntent('hero')">Dat lich ngay &gt;</RouterLink>
          <a href="tel:19006688" class="secondary-action" @click="recordPhoneIntent">Goi 1900 6688</a>
        </aside>
      </section>

      <section
        v-if="serviceDetailActionDraft"
        class="service-detail-action-draft-card"
        aria-labelledby="service-detail-action-draft-title"
      >
        <p>{{ serviceDetailActionDraft.label }}</p>
        <h2 id="service-detail-action-draft-title">{{ serviceDetailActionDraft.title }}</h2>
        <span>{{ serviceDetailActionDraft.detail }}</span>
        <small>{{ serviceDetailActionDraft.backendScope }}</small>
      </section>

      <section class="detail-body">
        <aside class="side-nav" aria-label="Muc trong trang">
          <p>Tren trang</p>
          <a v-for="section in detail.sections" :key="section.id" :href="`#${section.id}`">
            {{ section.title }}
          </a>
          <a href="#pricing">Chi phi</a>
          <a href="#related">Dich vu lien quan</a>
        </aside>

        <div class="content-stack">
          <article
            v-for="section in detail.sections"
            :id="section.id"
            :key="section.id"
            class="content-block"
          >
            <div class="block-title">
              <span :class="`tone-${section.tone}`" aria-hidden="true"></span>
              <h2>{{ section.title }}</h2>
            </div>
            <p>{{ section.body }}</p>
          </article>

          <article id="pricing" class="content-block pricing-block">
            <h2>Chi phi</h2>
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
        <h2 id="related-title">Dich vu lien quan</h2>
        <div class="related-grid">
          <RouterLink
            v-for="service in detail.relatedServices"
            :key="service.id"
            :to="`/services/${service.slug}`"
            class="related-card"
            @click="recordRelatedServiceIntent(service)"
          >
            <strong>{{ service.name }}</strong>
            <span>{{ service.priceLabel }}</span>
          </RouterLink>
          <p v-if="detail.relatedServices.length === 0" class="empty-related">
            Chua co dich vu lien quan cong khai.
          </p>
        </div>
      </section>
    </template>
  </main>
</template>

<style scoped>
.service-detail-public {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.site-nav,
.brand-mark,
.nav-links,
.breadcrumb,
.hero-section,
.meta-grid,
.detail-body,
.side-nav a,
.block-title,
.pricing-row,
.related-grid {
  display: flex;
}

.site-nav {
  align-items: center;
  justify-content: space-between;
  gap: 32px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 7vw, 64px);
}

.brand-mark,
.nav-links a,
.topbar-cta,
.breadcrumb a,
.primary-action,
.secondary-action,
.side-nav a,
.related-card {
  text-decoration: none;
}

.brand-mark {
  align-items: center;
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

.topbar-cta,
.primary-action,
.secondary-action {
  min-height: 40px;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  font-weight: 850;
}

.topbar-cta {
  display: inline-flex;
  background: var(--color-brand-primary);
  padding: 0 22px;
  color: var(--color-on-brand);
  font-size: 14px;
}

.breadcrumb {
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  padding: 16px clamp(16px, 7vw, 64px) 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 650;
}

.breadcrumb a {
  color: var(--color-text-secondary);
}

.breadcrumb span {
  color: var(--color-text-muted);
}

.breadcrumb strong {
  color: var(--color-text-primary);
}

.load-state,
.not-found-state,
.hero-section,
.service-detail-action-draft-card,
.detail-body,
.related-section {
  margin: 0;
  padding-right: clamp(16px, 7vw, 64px);
  padding-left: clamp(16px, 7vw, 64px);
}

.load-state,
.not-found-state {
  padding-top: 40px;
  color: var(--color-text-secondary);
  font-size: 14px;
  font-weight: 750;
}

.error-state {
  color: var(--color-status-danger);
}

.not-found-state {
  display: grid;
  gap: 12px;
}

.not-found-state h1,
.not-found-state p,
.hero-copy h1,
.booking-card h2,
.booking-card p,
.content-block h2,
.content-block p,
.related-section h2,
.service-detail-action-draft-card p,
.service-detail-action-draft-card h2,
.service-detail-action-draft-card span,
.service-detail-action-draft-card small,
.empty-related {
  margin: 0;
}

.not-found-state a {
  width: fit-content;
  border-radius: 8px;
  background: var(--color-brand-primary);
  padding: 12px 18px;
  color: var(--color-on-brand);
  text-decoration: none;
}

.hero-section {
  align-items: flex-start;
  gap: 32px;
  padding-top: 24px;
  padding-bottom: 32px;
}

.hero-copy {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 16px;
}

.procedure-image {
  width: 100%;
  height: 320px;
  display: block;
  border-radius: 8px;
  object-fit: cover;
}

.hero-copy h1 {
  color: var(--color-text-primary);
  font-size: 36px;
  line-height: 44px;
}

.meta-grid {
  gap: 16px;
}

.meta-card {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 12px 16px;
}

.meta-card span,
.side-nav p {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 750;
  letter-spacing: 0;
  text-transform: uppercase;
}

.meta-card strong {
  color: var(--color-brand-primary);
  font-size: 16px;
}

.meta-card.accent strong {
  color: var(--color-brand-accent);
}

.meta-card.secondary strong {
  color: var(--color-brand-secondary);
}

.booking-card {
  position: sticky;
  top: 20px;
  width: 360px;
  flex: 0 0 360px;
  display: grid;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 24px;
}

.sticky-chip {
  width: fit-content;
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  padding: 6px 10px;
  color: var(--color-brand-accent);
  font-size: 11px;
  font-weight: 850;
}

.booking-card h2 {
  font-size: 18px;
  line-height: 24px;
}

.booking-card p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.primary-action,
.secondary-action {
  display: inline-flex;
  width: 100%;
}

.primary-action {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.secondary-action {
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
}

.service-detail-action-draft-card {
  display: grid;
  gap: 8px;
  padding-top: 0;
  padding-bottom: 8px;
}

.service-detail-action-draft-card {
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 18%, var(--color-border-subtle));
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
  margin: 0 clamp(16px, 7vw, 64px);
  padding: 16px 18px;
}

.service-detail-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 850;
  text-transform: uppercase;
}

.service-detail-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  line-height: 24px;
}

.service-detail-action-draft-card span,
.service-detail-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.detail-body {
  align-items: flex-start;
  gap: 32px;
  padding-top: 24px;
  padding-bottom: 24px;
}

.side-nav {
  position: sticky;
  top: 20px;
  width: 220px;
  flex: 0 0 220px;
  display: grid;
  gap: 6px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 16px;
}

.side-nav p {
  margin: 0 0 4px;
}

.side-nav a {
  align-items: center;
  border-radius: 8px;
  padding: 8px 10px;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 650;
}

.side-nav a:hover,
.side-nav a:focus-visible {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.content-stack {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 24px;
}

.content-block {
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 24px 28px;
}

.block-title {
  align-items: center;
  gap: 10px;
}

.block-title span {
  width: 8px;
  height: 8px;
  border-radius: 999px;
}

.tone-primary {
  background: var(--color-brand-primary);
}

.tone-accent {
  background: var(--color-brand-accent);
}

.tone-secondary {
  background: var(--color-brand-secondary);
}

.tone-specialty {
  background: var(--color-status-specialty);
}

.content-block h2,
.related-section h2 {
  color: var(--color-text-primary);
  font-size: 22px;
  line-height: 28px;
}

.content-block p {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 24px;
}

.pricing-list {
  display: grid;
  gap: 8px;
}

.pricing-row {
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border-radius: 8px;
  background: var(--color-surface-muted);
  padding: 12px 16px;
}

.pricing-row span {
  color: var(--color-text-primary);
  font-size: 14px;
}

.pricing-row strong {
  color: var(--color-brand-primary);
  font-size: 16px;
}

.related-section {
  display: grid;
  gap: 12px;
  padding-top: 32px;
  padding-bottom: 48px;
}

.related-grid {
  gap: 16px;
}

.related-card {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 16px 18px;
}

.related-card strong {
  color: var(--color-text-primary);
  font-size: 15px;
}

.related-card span,
.empty-related {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 650;
}

.empty-related {
  width: 100%;
}

@media (max-width: 980px) {
  .hero-section,
  .detail-body {
    display: grid;
    grid-template-columns: 1fr;
  }

  .booking-card,
  .side-nav {
    position: static;
    width: auto;
    max-width: none;
    flex: none;
  }
}

@media (max-width: 760px) {
  .nav-links,
  .topbar-cta {
    display: none;
  }

  .meta-grid,
  .related-grid {
    display: grid;
    grid-template-columns: 1fr;
  }

  .procedure-image {
    height: 240px;
  }

  .hero-copy h1 {
    font-size: 30px;
    line-height: 38px;
  }

  .pricing-row {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
