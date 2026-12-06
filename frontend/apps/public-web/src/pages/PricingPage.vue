<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowRight,
  BadgeCheck,
  Check,
  FlaskConical,
  HeartPulse,
  Minus,
  Receipt,
  ScanLine,
  ShieldCheck,
  Smile,
  Sparkles,
  Star,
  Stethoscope
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { ClinicService, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  canonicalizeVietnameseSpecialty,
  defaultPricingComparisonRows,
  defaultPricingTiers,
  formatVndCurrency,
  getCmsSectionText,
  mapActiveCatalogServices,
  resolveClinicBrandInfo
} from "../components/publicEditorialV3Model";
import {
  resolveServiceCategoryLabel,
  resolveServiceIconKey,
  type PublicServiceIconKey
} from "../components/publicServicesV3Model";
import { bookingRoutePath, contactRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type MobileComparisonTierKey = "starter" | "standard" | "premium";

const billingCycle = ref<"annual" | "monthly">("annual");
const mobileCompareTier = ref<MobileComparisonTierKey>("standard");
const selectedCatalogCategory = ref<string>("Tất cả");
const settings = ref<WebsiteSettings | null>(null);
const pricingPage = ref<WebsitePage | null>(null);
const catalogServices = ref<ClinicService[]>([]);
const isLoading = ref(true);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const activeServices = computed(() => mapActiveCatalogServices(catalogServices.value));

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

const trustCommitments = [
  {
    icon: ShieldCheck,
    title: "Niêm yết công khai 100%",
    detail: "Không phụ phí ẩn, rõ ràng trước khi thăm khám."
  },
  {
    icon: Receipt,
    title: "Hóa đơn VAT & Bảo lãnh BHYT",
    detail: "Hỗ trợ xuất hóa đơn điện tử và liên kết 20+ hãng bảo hiểm."
  },
  {
    icon: BadgeCheck,
    title: "Báo giá trước mọi xét nghiệm",
    detail: "Bác sĩ tư vấn kỹ từng chỉ định phát sinh để bạn chủ động chọn."
  }
];

const mobileComparisonTabs: { key: MobileComparisonTierKey; label: string; featured?: boolean }[] = [
  { key: "starter", label: "Cơ bản" },
  { key: "standard", label: "Tiêu chuẩn", featured: true },
  { key: "premium", label: "Chuyên sâu" }
];

const enrichedCatalogServices = computed(() =>
  activeServices.value.map((service) => {
    const categoryLabel = canonicalizeVietnameseSpecialty(
      resolveServiceCategoryLabel(service.category, service.name)
    );
    const iconKey = resolveServiceIconKey(service.category, service.name);
    return {
      ...service,
      categoryLabel,
      iconComponent: serviceIconMap[iconKey] ?? Stethoscope
    };
  })
);

const catalogCategoriesWithCounts = computed(() => {
  const counts = new Map<string, number>();
  for (const service of enrichedCatalogServices.value) {
    counts.set(service.categoryLabel, (counts.get(service.categoryLabel) ?? 0) + 1);
  }
  const sorted = Array.from(counts.entries())
    .map(([label, count]) => ({ label, count }))
    .sort((a, b) => a.label.localeCompare(b.label, "vi"));

  return [{ label: "Tất cả", count: enrichedCatalogServices.value.length }, ...sorted];
});

const filteredCatalogServices = computed(() => {
  if (selectedCatalogCategory.value === "Tất cả") {
    return enrichedCatalogServices.value;
  }
  return enrichedCatalogServices.value.filter(
    (service) => service.categoryLabel === selectedCatalogCategory.value
  );
});

const pageHeading = computed(() =>
  getCmsSectionText(
    pricingPage.value,
    "hero",
    "title",
    "Bảng giá gói khám & Dịch vụ minh bạch"
  )
);

const pageSubtitle = computed(() =>
  getCmsSectionText(
    pricingPage.value,
    "hero",
    "subtitle",
    "Chọn gói tầm soát phù hợp hoặc tham khảo chi phí từng chuyên khoa. Hỗ trợ xuất hóa đơn và bảo lãnh viện phí."
  )
);

function isUnavailableCell(value: string): boolean {
  return value.trim().toLowerCase() === "không bao gồm";
}

onMounted(async () => {
  try {
    const [snapshotRes, pageRes, servicesRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.getWebsitePage("pricing"),
      publicWebsiteClient.listServices()
    ]);
    settings.value = snapshotRes.data.settings;
    pricingPage.value = pageRes.data ?? snapshotRes.data.pages.find((p) => p.pageKey === "pricing") ?? null;
    catalogServices.value = servicesRes.items;
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="v3-pricing-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Bảng giá dịch vụ' }
      ]"
    />

    <section class="pricing-hero">
      <div class="v3-container centered">
        <span class="eyebrow">BẢNG GIÁ NIÊM YẾT · {{ brand.brandName }}</span>
        <h1>{{ pageHeading }}</h1>
        <p class="hero-sub">{{ pageSubtitle }}</p>

        <div class="cycle-toggle" role="group" aria-label="Hình thức gói khám">
          <button
            type="button"
            :class="{ active: billingCycle === 'annual' }"
            :aria-pressed="billingCycle === 'annual'"
            @click="billingCycle = 'annual'"
          >
            <span>Gói định kỳ năm</span>
            <span class="save-badge num-value">Tiết kiệm 16%</span>
          </button>
          <button
            type="button"
            :class="{ active: billingCycle === 'monthly' }"
            :aria-pressed="billingCycle === 'monthly'"
            @click="billingCycle = 'monthly'"
          >
            <span>Khám lẻ từng lượt</span>
          </button>
        </div>

        <!-- Dải 3 Cam kết minh bạch -->
        <div class="commitment-strip">
          <div v-for="item in trustCommitments" :key="item.title" class="commitment-item">
            <span class="commitment-icon" aria-hidden="true">
              <component :is="item.icon" :size="18" :stroke-width="2" />
            </span>
            <div class="commitment-copy">
              <strong>{{ item.title }}</strong>
              <span>{{ item.detail }}</span>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 3 Thẻ Gói Khám -->
    <section class="v3-section">
      <div class="v3-container">
        <div class="tiers-grid">
          <article
            v-for="tier in defaultPricingTiers"
            :key="tier.id"
            class="tier-card"
            :class="{ highlighted: tier.highlighted }"
          >
            <div class="tier-head">
              <div>
                <h2>{{ tier.name }}</h2>
                <p>{{ tier.description }}</p>
              </div>
              <span v-if="tier.badge" class="popular-pill">{{ tier.badge }}</span>
            </div>

            <div class="tier-price">
              <div class="price-row">
                <strong class="num-value">
                  {{ formatVndCurrency(billingCycle === "annual" ? tier.annualPriceVnd : tier.monthlyPriceVnd) }}
                </strong>
                <del v-if="billingCycle === 'annual'" class="price-strike num-value">
                  {{ formatVndCurrency(tier.monthlyPriceVnd) }}
                </del>
              </div>
              <span>/ {{ billingCycle === "annual" ? "lượt (gói định kỳ năm)" : "lượt khám lẻ" }}</span>
            </div>

            <ul class="tier-features">
              <li v-for="feat in tier.features" :key="feat">
                <Check :size="16" :stroke-width="2.4" class="feat-check" aria-hidden="true" />
                <span>{{ feat }}</span>
              </li>
            </ul>

            <RouterLink
              :to="`${bookingRoutePath}?package=${encodeURIComponent(tier.id)}`"
              class="tier-cta"
            >
              <span>{{ tier.ctaLabel }}</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </article>
        </div>
      </div>
    </section>

    <!-- Bảng So Sánh Quyền Lợi (Desktop 4 cột / Mobile 3 tab + danh sách dọc) -->
    <section class="v3-section table-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">SO SÁNH QUYỀN LỢI</span>
          <h2>Chi tiết từng hạng mục giữa các gói</h2>
        </div>

        <!-- Desktop 4-Column Table -->
        <div class="table-wrap desktop-comparison">
          <table class="comparison-table">
            <thead>
              <tr>
                <th>Hạng mục chuyên môn</th>
                <th>Gói Cơ bản</th>
                <th class="highlight-col">Gói Tiêu chuẩn</th>
                <th>Gói Chuyên sâu</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in defaultPricingComparisonRows" :key="row.feature">
                <td><strong>{{ row.feature }}</strong></td>
                <td>
                  <span class="cell-with-icon" :class="{ muted: isUnavailableCell(row.starter) }">
                    <Minus v-if="isUnavailableCell(row.starter)" :size="15" :stroke-width="2.4" class="icon-muted" aria-hidden="true" />
                    <Check v-else :size="15" :stroke-width="2.4" class="icon-teal" aria-hidden="true" />
                    <span>{{ row.starter }}</span>
                  </span>
                </td>
                <td class="highlight-col">
                  <span class="cell-with-icon" :class="{ muted: isUnavailableCell(row.standard) }">
                    <Minus v-if="isUnavailableCell(row.standard)" :size="15" :stroke-width="2.4" class="icon-muted" aria-hidden="true" />
                    <Check v-else :size="15" :stroke-width="2.4" class="icon-teal" aria-hidden="true" />
                    <span>{{ row.standard }}</span>
                  </span>
                </td>
                <td>
                  <span class="cell-with-icon" :class="{ muted: isUnavailableCell(row.premium) }">
                    <Minus v-if="isUnavailableCell(row.premium)" :size="15" :stroke-width="2.4" class="icon-muted" aria-hidden="true" />
                    <Check v-else :size="15" :stroke-width="2.4" class="icon-teal" aria-hidden="true" />
                    <span>{{ row.premium }}</span>
                  </span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <!-- Mobile Tab Comparison (<= 768px) -->
        <div class="mobile-comparison">
          <div class="mobile-tier-tabs" role="tablist" aria-label="Chọn gói để so sánh quyền lợi">
            <button
              v-for="tab in mobileComparisonTabs"
              :key="tab.key"
              type="button"
              role="tab"
              class="mobile-tier-tab"
              :class="{ active: mobileCompareTier === tab.key }"
              :aria-selected="mobileCompareTier === tab.key"
              @click="mobileCompareTier = tab.key"
            >
              <span>{{ tab.label }}</span>
              <Star
                v-if="tab.featured"
                :size="13"
                :stroke-width="2.2"
                fill="currentColor"
                aria-hidden="true"
              />
            </button>
          </div>

          <ul class="mobile-compare-list">
            <li v-for="row in defaultPricingComparisonRows" :key="row.feature" class="mobile-compare-item">
              <div class="mobile-compare-label">{{ row.feature }}</div>
              <div
                class="mobile-compare-val"
                :class="{ unavailable: isUnavailableCell(row[mobileCompareTier]) }"
              >
                <Minus
                  v-if="isUnavailableCell(row[mobileCompareTier])"
                  :size="16"
                  :stroke-width="2.4"
                  class="icon-muted"
                  aria-hidden="true"
                />
                <Check v-else :size="16" :stroke-width="2.4" class="icon-teal" aria-hidden="true" />
                <span>{{ row[mobileCompareTier] }}</span>
              </div>
            </li>
          </ul>
        </div>
      </div>
    </section>

    <!-- Biểu phí dịch vụ lẻ theo chuyên khoa -->
    <section v-if="enrichedCatalogServices.length > 0" class="v3-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">DANH MỤC DỊCH VỤ PHÒNG KHÁM</span>
          <h2>Biểu phí dịch vụ lẻ theo chuyên khoa</h2>
          <p v-if="isLoading" class="muted">Đang đồng bộ danh mục dịch vụ...</p>
        </div>

        <div class="catalog-filter-chips" role="tablist" aria-label="Lọc biểu phí theo chuyên khoa">
          <button
            v-for="cat in catalogCategoriesWithCounts"
            :key="cat.label"
            type="button"
            class="filter-chip"
            :class="{ active: selectedCatalogCategory === cat.label }"
            :aria-pressed="selectedCatalogCategory === cat.label"
            @click="selectedCatalogCategory = cat.label"
          >
            <span>{{ cat.label }}</span>
            <small class="chip-count num-value">{{ cat.count }}</small>
          </button>
        </div>

        <div class="catalog-grid">
          <article v-for="service in filteredCatalogServices" :key="service.id" class="catalog-card">
            <div class="catalog-top">
              <div class="catalog-head-row">
                <span class="service-icon-box" aria-hidden="true">
                  <component :is="service.iconComponent" :size="18" :stroke-width="2" />
                </span>
                <span class="cat-badge">{{ service.categoryLabel }}</span>
              </div>
              <h3>{{ service.name }}</h3>
              <p>{{ service.description || "Khám và tư vấn trực tiếp với bác sĩ chuyên khoa." }}</p>
            </div>
            <div class="catalog-footer">
              <div class="catalog-price-col">
                <strong class="num-value">{{ formatVndCurrency(service.price) }}</strong>
                <span class="num-value">{{ service.duration }} phút</span>
              </div>
              <RouterLink :to="`${bookingRoutePath}?serviceId=${encodeURIComponent(service.id)}`" class="btn-small">
                <span>Đặt lịch</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>
          </article>
        </div>
      </div>
    </section>

    <!-- Booking CTA -->
    <section class="v3-section">
      <div class="v3-container cta-banner">
        <div>
          <h2>Cần báo giá gói khám doanh nghiệp hoặc gia đình?</h2>
          <p>Đội ngũ tư vấn sẽ thiết kế danh mục xét nghiệm phù hợp với ngân sách và bảo hiểm của bạn.</p>
        </div>
        <div class="cta-actions">
          <RouterLink :to="bookingRoutePath" class="btn-primary">
            <span>Đặt lịch ngay</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
          <RouterLink :to="contactRoutePath" class="btn-secondary">Nhận tư vấn chi phí</RouterLink>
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
.v3-pricing-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.v3-container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.v3-section {
  padding: 56px 0;
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.pricing-hero {
  padding: 56px 0 42px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.centered {
  text-align: center;
  display: grid;
  justify-items: center;
}

.eyebrow {
  display: inline-block;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 10px;
}

.pricing-hero h1,
.section-heading h2,
.cta-banner h2 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  margin: 0 0 12px;
}

.pricing-hero h1 {
  font-size: clamp(30px, 4vw, 44px);
  font-weight: 800;
  line-height: 1.2;
}

.hero-sub {
  max-width: 650px;
  margin: 0 0 26px;
  color: #475569;
  font-size: 16px;
  line-height: 1.6;
}

.cycle-toggle {
  display: inline-flex;
  flex-wrap: wrap;
  justify-content: center;
  padding: 5px;
  background: #FFFFFF;
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  gap: 6px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.05);
}

.cycle-toggle button {
  border: 0;
  background: transparent;
  min-height: 42px;
  padding: 8px 18px;
  border-radius: 999px;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  color: #475569;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  transition: background-color 160ms ease, color 160ms ease;
}

.cycle-toggle button.active {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.save-badge {
  padding: 2px 9px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11px;
  font-weight: 800;
}

.cycle-toggle button.active .save-badge {
  background: rgba(255, 255, 255, 0.22);
  color: #FFFFFF;
}

.commitment-strip {
  margin-top: 28px;
  width: 100%;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
  text-align: left;
}

.commitment-item {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 16px;
  display: flex;
  align-items: flex-start;
  gap: 12px;
}

.commitment-icon {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: #F0FDFA;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.commitment-copy strong {
  display: block;
  font-size: 13.5px;
  font-weight: 700;
  color: #0F172A;
}

.commitment-copy span {
  display: block;
  margin-top: 2px;
  font-size: 12.5px;
  color: #475569;
  line-height: 1.45;
}

.tiers-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 24px;
  align-items: stretch;
}

.tier-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 30px;
  display: grid;
  grid-template-rows: auto auto 1fr auto;
  gap: 22px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  transition: transform 180ms ease, box-shadow 180ms ease, border-color 180ms ease;
}

.tier-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 14px 32px rgba(15, 23, 42, 0.08);
}

.tier-card.highlighted {
  background: #0F172A;
  color: #FFFFFF;
  border: 2px solid #0D9488;
  box-shadow: 0 22px 44px rgba(13, 148, 136, 0.18);
}

.tier-head {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 12px;
}

.tier-head h2 {
  margin: 0 0 8px;
  font-size: 22px;
  font-weight: 700;
}

.tier-head p {
  margin: 0;
  font-size: 14px;
  line-height: 1.55;
  color: #64748B;
}

.tier-card.highlighted .tier-head p {
  color: #CBD5E1;
}

.popular-pill {
  padding: 5px 11px;
  border-radius: 999px;
  background: #14B8A6;
  color: #0F172A;
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.price-row {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 10px;
}

.tier-price strong {
  font-size: 32px;
  font-weight: 800;
  line-height: 1.15;
}

.price-strike {
  font-size: 15px;
  font-weight: 600;
  color: #94A3B8;
  text-decoration: line-through;
}

.tier-card.highlighted .price-strike {
  color: #94A3B8;
}

.tier-price span {
  display: block;
  margin-top: 4px;
  font-size: 13.5px;
  color: #64748B;
}

.tier-card.highlighted .tier-price span {
  color: #CBD5E1;
}

.tier-features {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  align-content: start;
  gap: 12px;
}

.tier-features li {
  display: flex;
  gap: 10px;
  font-size: 14px;
  line-height: 1.5;
}

.feat-check {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.tier-card.highlighted .feat-check {
  color: #14B8A6;
}

.tier-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #F8FAFC;
  color: #0F172A;
  font-weight: 700;
  font-size: 14.5px;
  text-decoration: none;
  transition: background-color 160ms ease, border-color 160ms ease, color 160ms ease, transform 160ms ease;
}

.tier-cta:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.tier-card.highlighted .tier-cta {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.35);
}

.tier-card.highlighted .tier-cta:hover {
  transform: translateY(-1px);
  color: #FFFFFF;
}

.table-section {
  background: #FFFFFF;
  border-top: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
}

.section-heading {
  margin-bottom: 24px;
}

.section-heading h2 {
  font-size: clamp(24px, 3vw, 30px);
  font-weight: 700;
}

.table-wrap {
  overflow-x: auto;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
}

.comparison-table {
  width: 100%;
  border-collapse: collapse;
  min-width: 680px;
  font-size: 14px;
}

.comparison-table th,
.comparison-table td {
  padding: 16px 20px;
  text-align: left;
  border-bottom: 1px solid #E2E8F0;
}

.comparison-table tbody tr:last-child td {
  border-bottom: 0;
}

.comparison-table th {
  background: #F8FAFC;
  font-weight: 700;
  color: #0F172A;
}

.comparison-table .highlight-col {
  background: #F0FDFA;
  color: #0F172A;
  font-weight: 600;
}

.cell-with-icon {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.cell-with-icon.muted {
  color: #64748B;
}

.icon-teal {
  color: #0D9488;
  flex-shrink: 0;
}

.icon-muted {
  color: #94A3B8;
  flex-shrink: 0;
}

/* Mobile comparison (hidden on desktop) */
.mobile-comparison {
  display: none;
}

.mobile-tier-tabs {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
  padding: 5px;
  background: #F1F5F9;
  border-radius: 14px;
  margin-bottom: 16px;
}

.mobile-tier-tab {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  min-height: 44px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  padding: 6px 8px;
}

.mobile-tier-tab.active {
  background: #0D9488;
  color: #FFFFFF;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.25);
}

.mobile-compare-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 10px;
}

.mobile-compare-item {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 16px;
  display: grid;
  gap: 8px;
}

.mobile-compare-label {
  font-size: 13.5px;
  font-weight: 700;
  color: #0F172A;
}

.mobile-compare-val {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
  font-weight: 600;
  color: #0F766E;
}

.mobile-compare-val.unavailable {
  color: #64748B;
  font-weight: 500;
}

/* Biểu phí dịch vụ lẻ */
.catalog-filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 22px;
}

.filter-chip {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 40px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.filter-chip:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.filter-chip.active {
  background: #0D9488;
  border-color: #0D9488;
  color: #FFFFFF;
}

.chip-count {
  padding: 2px 7px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
}

.filter-chip.active .chip-count {
  background: rgba(255, 255, 255, 0.22);
  color: #FFFFFF;
}

.catalog-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

.catalog-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 22px;
  display: grid;
  gap: 16px;
  align-content: space-between;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
  transition: transform 160ms ease, border-color 160ms ease, box-shadow 160ms ease;
}

.catalog-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 24px rgba(13, 148, 136, 0.08);
}

.catalog-head-row {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 12px;
}

.service-icon-box {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.cat-badge {
  display: inline-block;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #334155;
  font-size: 11.5px;
  font-weight: 700;
}

.catalog-card h3 {
  margin: 0 0 6px;
  font-size: 17px;
  font-weight: 700;
  line-height: 1.35;
}

.catalog-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.55;
}

.catalog-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-top: 14px;
  border-top: 1px solid #E2E8F0;
}

.catalog-price-col strong {
  display: block;
  color: #0F766E;
  font-size: 17.5px;
  font-weight: 800;
}

.catalog-price-col span {
  font-size: 12.5px;
  color: #64748B;
}

.btn-small {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  min-height: 40px;
  padding: 0 15px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.cta-banner {
  background: #0F172A;
  color: #FFFFFF;
  border-radius: 20px;
  padding: 36px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
}

.cta-banner p {
  margin: 0;
  color: #CBD5E1;
  font-size: 15px;
  line-height: 1.6;
}

.cta-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font-weight: 700;
  font-size: 14.5px;
  text-decoration: none;
}

.btn-primary {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.btn-secondary {
  background: #FFFFFF;
  color: #0F172A;
}

.muted {
  color: #64748B;
  font-size: 13.5px;
}

@media (max-width: 960px) {
  .tiers-grid,
  .catalog-grid,
  .commitment-strip {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 768px) {
  .v3-section {
    padding: 40px 0;
  }

  .pricing-hero {
    padding: 36px 0 32px;
  }

  .desktop-comparison {
    display: none;
  }

  .mobile-comparison {
    display: block;
  }

  .btn-small {
    min-height: 44px;
    padding: 0 16px;
  }

  .cta-banner {
    padding: 24px;
  }
}
</style>
