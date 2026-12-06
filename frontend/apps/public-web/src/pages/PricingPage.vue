<script setup lang="ts">
import { Check } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { ClinicService, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  defaultPricingComparisonRows,
  defaultPricingTiers,
  formatVndCurrency,
  getCmsSectionText,
  mapActiveCatalogServices,
  resolveClinicBrandInfo
} from "../components/publicEditorialV3Model";
import { serviceCategoryLabels } from "../components/publicServicesV3Model";
import { bookingRoutePath, contactRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const billingCycle = ref<"annual" | "monthly">("annual");
const settings = ref<WebsiteSettings | null>(null);
const pricingPage = ref<WebsitePage | null>(null);
const catalogServices = ref<ClinicService[]>([]);
const isLoading = ref(true);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const activeServices = computed(() => mapActiveCatalogServices(catalogServices.value));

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
        <p>{{ pageSubtitle }}</p>

        <div class="cycle-toggle" role="group" aria-label="Chu kỳ gói khám">
          <button
            type="button"
            :class="{ active: billingCycle === 'annual' }"
            :aria-pressed="billingCycle === 'annual'"
            @click="billingCycle = 'annual'"
          >
            Hằng năm <span class="save-badge">Tiết kiệm 16%</span>
          </button>
          <button
            type="button"
            :class="{ active: billingCycle === 'monthly' }"
            :aria-pressed="billingCycle === 'monthly'"
            @click="billingCycle = 'monthly'"
          >
            Hằng tháng
          </button>
        </div>
      </div>
    </section>

    <!-- 3-Column Tiers -->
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
              <strong>
                {{ formatVndCurrency(billingCycle === "annual" ? tier.annualPriceVnd : tier.monthlyPriceVnd) }}
              </strong>
              <span>/ {{ billingCycle === "annual" ? "lượt (gói năm)" : "lượt lẻ" }}</span>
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
              {{ tier.ctaLabel }}
            </RouterLink>
          </article>
        </div>
      </div>
    </section>

    <!-- 4-Column Comparison Table -->
    <section class="v3-section table-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">SO SÁNH QUYỀN LỢI</span>
          <h2>Chi tiết từng hạng mục giữa các gói</h2>
        </div>

        <div class="table-wrap">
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
                <td>{{ row.starter }}</td>
                <td class="highlight-col">{{ row.standard }}</td>
                <td>{{ row.premium }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </section>

    <!-- Live Catalog Services Reference -->
    <section v-if="activeServices.length > 0" class="v3-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">DANH MỤC DỊCH VỤ PHÒNG KHÁM</span>
          <h2>Biểu phí dịch vụ lẻ theo chuyên khoa</h2>
          <p v-if="isLoading" class="muted">Đang đồng bộ danh mục dịch vụ...</p>
        </div>

        <div class="catalog-grid">
          <article v-for="service in activeServices" :key="service.id" class="catalog-card">
            <div>
              <span class="cat-badge">{{ serviceCategoryLabels[service.category] ?? "Chuyên khoa" }}</span>
              <h3>{{ service.name }}</h3>
              <p>{{ service.description || "Khám và tư vấn trực tiếp với bác sĩ chuyên khoa." }}</p>
            </div>
            <div class="catalog-footer">
              <div>
                <strong>{{ formatVndCurrency(service.price) }}</strong>
                <span>{{ service.duration }} phút</span>
              </div>
              <RouterLink :to="`${bookingRoutePath}?serviceId=${encodeURIComponent(service.id)}`" class="btn-small">
                Đặt lịch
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
          <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch ngay</RouterLink>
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

.pricing-hero {
  padding: 64px 0 40px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  border-bottom: 1px solid #E2E8F0;
}

.centered {
  text-align: center;
  display: grid;
  justify-items: center;
}

.eyebrow {
  display: inline-block;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 800;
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
  font-size: clamp(32px, 4.2vw, 44px);
  font-weight: 800;
}

.pricing-hero p {
  max-width: 640px;
  margin: 0 0 28px;
  color: #475569;
  font-size: 16.5px;
  line-height: 25px;
}

.cycle-toggle {
  display: inline-flex;
  padding: 5px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  gap: 6px;
}

.cycle-toggle button {
  border: 0;
  background: transparent;
  padding: 10px 18px;
  border-radius: 999px;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  color: #475569;
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.cycle-toggle button.active {
  background: #0D7A72;
  color: #FFFFFF;
}

.save-badge {
  padding: 2px 8px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11px;
  font-weight: 800;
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
  padding: 32px;
  display: grid;
  grid-template-rows: auto auto 1fr auto;
  gap: 24px;
}

.tier-card.highlighted {
  background: #0F172A;
  color: #FFFFFF;
  border-color: #0F172A;
  box-shadow: 0 20px 44px rgba(15, 23, 42, 0.16);
}

.tier-head {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 12px;
}

.tier-head h2 {
  margin: 0 0 8px;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: 22px;
}

.tier-head p {
  margin: 0;
  font-size: 14px;
  line-height: 21px;
  color: #64748B;
}

.tier-card.highlighted .tier-head p {
  color: #CBD5E1;
}

.popular-pill {
  padding: 4px 10px;
  border-radius: 999px;
  background: #14B8A6;
  color: #0F172A;
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.tier-price strong {
  display: block;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: 32px;
  font-weight: 800;
}

.tier-price span {
  font-size: 13.5px;
  color: #64748B;
}

.tier-card.highlighted .tier-price span {
  color: #94A3B8;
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
  line-height: 21px;
}

.feat-check {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.tier-card.highlighted .feat-check {
  color: #5EEAD4;
}

.tier-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 48px;
  border-radius: 12px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #0F172A;
  font-weight: 700;
  text-decoration: none;
}

.tier-card.highlighted .tier-cta {
  background: #0D7A72;
  border-color: #0D7A72;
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

.comparison-table th {
  background: #F8FAFC;
  font-weight: 700;
}

.comparison-table .highlight-col {
  background: #F0FDFA;
  color: #0F172A;
  font-weight: 600;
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
}

.cat-badge {
  display: inline-block;
  padding: 3px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.catalog-card h3 {
  margin: 0 0 6px;
  font-size: 17px;
}

.catalog-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 20px;
}

.catalog-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-top: 14px;
  border-top: 1px solid #E2E8F0;
}

.catalog-footer strong {
  display: block;
  color: #0D7A72;
  font-size: 17px;
}

.catalog-footer span {
  font-size: 12.5px;
  color: #64748B;
}

.btn-small {
  padding: 8px 14px;
  border-radius: 10px;
  background: #0D7A72;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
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
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font-weight: 700;
  text-decoration: none;
}

.btn-primary {
  background: #0D7A72;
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
  .catalog-grid {
    grid-template-columns: 1fr;
  }
}
</style>
