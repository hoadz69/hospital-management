<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowRight,
  ArrowUpDown,
  Check,
  ChevronDown,
  Clock,
  FlaskConical,
  HeartPulse,
  Phone,
  RefreshCw,
  ScanLine,
  Search,
  ShieldCheck,
  SlidersHorizontal,
  Smile,
  Sparkles,
  Stethoscope,
  X
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import type { ClinicService, WebsiteSettings } from "@clinic-saas/shared-types";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  buildPublicServiceFilters,
  filterPublicServicesByCriteria,
  toPublicServiceCard,
  type PublicServiceIconKey,
  type PublicServiceSortKey
} from "../components/publicServicesV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const searchQuery = ref(typeof route.query.q === "string" ? route.query.q : "");
const selectedCategories = ref<string[]>([]);
const selectedInsuranceProviders = ref<string[]>([]);
const sortBy = ref<PublicServiceSortKey>("popular");
const mobileFilterSheetOpen = ref(false);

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

const sortOptions: { value: PublicServiceSortKey; label: string }[] = [
  { value: "popular", label: "Phổ biến nhất" },
  { value: "price-asc", label: "Giá thấp đến cao" },
  { value: "price-desc", label: "Giá cao đến thấp" },
  { value: "duration-asc", label: "Thời lượng ngắn nhất" }
];

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const phoneHref = computed(() => `tel:${brand.value.phone.replace(/\s+/g, "")}`);

const serviceCards = computed(() =>
  services.value
    .filter((service) => service.status === "active")
    .map((service, index) => toPublicServiceCard(service, index))
);

const filters = computed(() => buildPublicServiceFilters(serviceCards.value));

const visibleCards = computed(() =>
  filterPublicServicesByCriteria(serviceCards.value, {
    query: searchQuery.value,
    categories: selectedCategories.value,
    insuranceProviders: selectedInsuranceProviders.value,
    sortBy: sortBy.value
  })
);

const hasActiveFilters = computed(
  () =>
    searchQuery.value.trim().length > 0
    || selectedCategories.value.length > 0
    || selectedInsuranceProviders.value.length > 0
);

const activeInsuranceCount = computed(() => selectedInsuranceProviders.value.length);

const resultText = computed(() => {
  const count = visibleCards.value.length;
  if (isLoading.value) {
    return "Đang tải danh mục dịch vụ...";
  }
  return count > 0 ? `Hiển thị ${count} dịch vụ chuyên khoa` : "Chưa tìm thấy dịch vụ phù hợp";
});

watch(
  () => route.query.q,
  (nextQuery) => {
    searchQuery.value = typeof nextQuery === "string" ? nextQuery : "";
  }
);

async function loadServicesData() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [snapshotRes, serviceRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices()
    ]);
    settings.value = snapshotRes.data.settings;
    services.value = serviceRes.items;
  } catch {
    loadError.value = "Không thể tải danh sách dịch vụ từ máy chủ lúc này. Vui lòng thử lại sau giây lát.";
  } finally {
    isLoading.value = false;
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && mobileFilterSheetOpen.value) {
    mobileFilterSheetOpen.value = false;
  }
}

onMounted(() => {
  void loadServicesData();
  window.addEventListener("keydown", handleKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", handleKeydown);
});

function toggleCategory(label: string) {
  selectedCategories.value = selectedCategories.value.includes(label)
    ? selectedCategories.value.filter((item) => item !== label)
    : [...selectedCategories.value, label];
}

function selectAllCategories() {
  selectedCategories.value = [];
}

function toggleInsuranceProvider(provider: string) {
  selectedInsuranceProviders.value = selectedInsuranceProviders.value.includes(provider)
    ? selectedInsuranceProviders.value.filter((item) => item !== provider)
    : [...selectedInsuranceProviders.value, provider];
}

function clearSearchQuery() {
  searchQuery.value = "";
}

function clearFilters() {
  searchQuery.value = "";
  selectedCategories.value = [];
  selectedInsuranceProviders.value = [];
  sortBy.value = "popular";
}
</script>

<template>
  <main class="services-public">
    <PublicSiteHeader
      :brand-name="brand.brandName"
      :logo-url="brand.logoUrl"
      :phone="brand.phone"
    />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Dịch vụ khám' }
      ]"
    />

    <!-- Hero 2 cột kèm ô tìm kiếm tức thì -->
    <section class="page-hero" aria-labelledby="public-services-title">
      <div class="container hero-split">
        <div class="hero-text">
          <span class="eyebrow">DỊCH VỤ Y KHOA · {{ brand.brandName }}</span>
          <h1 id="public-services-title">Tất cả dịch vụ chuyên khoa</h1>
          <p>
            Tra cứu nhanh theo chuyên khoa, chi phí công khai và chế độ bảo hiểm hỗ trợ tại {{ brand.brandName }}.
          </p>
        </div>

        <div class="hero-search-wrap">
          <label for="services-search-input" class="sr-only">Tìm kiếm dịch vụ khám</label>
          <div class="search-box">
            <Search :size="18" :stroke-width="2" class="search-icon" aria-hidden="true" />
            <input
              id="services-search-input"
              v-model="searchQuery"
              type="search"
              placeholder="Tìm dịch vụ, chuyên khoa..."
              autocomplete="off"
            />
            <button
              v-if="searchQuery.trim()"
              type="button"
              class="search-clear-btn"
              aria-label="Xóa từ khóa tìm kiếm"
              @click="clearSearchQuery"
            >
              <X :size="15" :stroke-width="2.2" aria-hidden="true" />
            </button>
          </div>
        </div>
      </div>

      <div v-if="loadError" class="container">
        <div class="error-banner" role="alert">
          <span>{{ loadError }}</span>
          <button type="button" class="retry-btn" @click="loadServicesData">
            <RefreshCw :size="14" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </div>
      </div>
    </section>

    <section class="services-section">
      <div class="container services-layout">
        <!-- Thanh lọc trái trên Desktop (> 960px) -->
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
            <a :href="phoneHref" class="filter-help-call">
              <Phone :size="14" :stroke-width="2" aria-hidden="true" />
              <span>Gọi {{ brand.phone }}</span>
            </a>
          </div>
        </aside>

        <div class="services-panel">
          <!-- Dải Chip Chuyên khoa 1 dòng + Nút Bộ lọc cho Mobile / Tablet (≤ 960px) -->
          <div class="mobile-filter-bar" aria-label="Lọc nhanh trên di động">
            <div class="mobile-chips-scroll" role="group" aria-label="Chọn chuyên khoa">
              <button
                type="button"
                class="mobile-cat-chip"
                :class="{ active: selectedCategories.length === 0 }"
                @click="selectAllCategories"
              >
                Tất cả ({{ serviceCards.length }})
              </button>
              <button
                v-for="filter in filters"
                :key="filter.label"
                type="button"
                class="mobile-cat-chip"
                :class="{ active: selectedCategories.includes(filter.label) }"
                @click="toggleCategory(filter.label)"
              >
                {{ filter.label }}
              </button>
            </div>

            <button
              type="button"
              class="mobile-filter-trigger"
              :class="{ 'has-active': activeInsuranceCount > 0 }"
              @click="mobileFilterSheetOpen = true"
            >
              <SlidersHorizontal :size="15" :stroke-width="2" aria-hidden="true" />
              <span>Bộ lọc</span>
              <span v-if="activeInsuranceCount > 0" class="mobile-filter-badge">{{ activeInsuranceCount }}</span>
            </button>
          </div>

          <!-- Thanh kết quả & Sắp xếp -->
          <div class="result-bar" aria-live="polite">
            <p class="result-count">{{ resultText }}</p>

            <div class="sort-control sort-select-wrap">
              <ArrowUpDown :size="14" :stroke-width="2" class="sort-icon" aria-hidden="true" />
              <label for="services-sort-select" class="sr-only">Sắp xếp dịch vụ</label>
              <select id="services-sort-select" v-model="sortBy" class="sort-select">
                <option v-for="option in sortOptions" :key="option.value" :value="option.value">
                  {{ option.label }}
                </option>
              </select>
              <ChevronDown :size="16" :stroke-width="2" class="sort-select-chevron" aria-hidden="true" />
            </div>
          </div>

          <!-- Hàng Active Filter Chips -->
          <div v-if="hasActiveFilters" class="active-filters-row" aria-label="Bộ lọc đang áp dụng">
            <button
              v-if="searchQuery.trim()"
              type="button"
              class="active-chip"
              @click="clearSearchQuery"
            >
              <span>Từ khóa: “{{ searchQuery.trim() }}”</span>
              <X :size="13" :stroke-width="2.4" aria-hidden="true" />
            </button>

            <button
              v-for="cat in selectedCategories"
              :key="`cat-${cat}`"
              type="button"
              class="active-chip"
              @click="toggleCategory(cat)"
            >
              <span>{{ cat }}</span>
              <X :size="13" :stroke-width="2.4" aria-hidden="true" />
            </button>

            <button
              v-for="ins in selectedInsuranceProviders"
              :key="`ins-${ins}`"
              type="button"
              class="active-chip chip-insurance"
              @click="toggleInsuranceProvider(ins)"
            >
              <span>Bảo hiểm: {{ ins }}</span>
              <X :size="13" :stroke-width="2.4" aria-hidden="true" />
            </button>

            <button type="button" class="clear-all-link" @click="clearFilters">
              Xóa tất cả
            </button>
          </div>

          <!-- Skeleton cards khi đang tải -->
          <div v-if="isLoading" class="service-grid" aria-busy="true" aria-label="Đang tải dịch vụ">
            <div v-for="n in 6" :key="n" class="skeleton-card">
              <div class="skeleton-row">
                <span class="skeleton-box sk-icon"></span>
                <span class="skeleton-box sk-pill"></span>
              </div>
              <span class="skeleton-box sk-tag"></span>
              <span class="skeleton-box sk-title"></span>
              <span class="skeleton-box sk-line"></span>
              <span class="skeleton-box sk-line short"></span>
              <div class="skeleton-foot">
                <span class="skeleton-box sk-price"></span>
                <span class="skeleton-box sk-btn"></span>
              </div>
            </div>
          </div>

          <!-- Lưới thẻ dịch vụ -->
          <div v-else class="service-grid" aria-label="Danh sách dịch vụ">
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

              <div class="card-tags">
                <span class="cat-tag">{{ service.categoryLabel }}</span>
                <span v-if="service.insuranceSupport.includes('BHYT')" class="bhyt-badge">
                  <ShieldCheck :size="12" :stroke-width="2.2" aria-hidden="true" />
                  Hỗ trợ BHYT
                </span>
              </div>

              <h2>{{ service.name }}</h2>
              <p>{{ service.description }}</p>

              <div class="card-footer">
                <strong class="service-price">{{ service.priceLabel }}</strong>
                <div class="card-actions">
                  <RouterLink :to="`/services/${service.slug}`" class="detail-link">
                    <span>Chi tiết</span>
                    <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                  </RouterLink>
                  <RouterLink
                    :to="`${bookingRoutePath}?service=${encodeURIComponent(service.id)}`"
                    class="book-pill"
                  >
                    Đặt lịch
                  </RouterLink>
                </div>
              </div>
            </article>

            <div v-if="visibleCards.length === 0" class="empty-box">
              <div class="empty-icon" aria-hidden="true">
                <Search :size="26" :stroke-width="1.8" />
              </div>
              <h3>Không tìm thấy dịch vụ phù hợp</h3>
              <p>Hãy thử từ khóa khác hoặc bỏ bớt tiêu chí lọc chuyên khoa / bảo hiểm để xem đầy đủ danh mục.</p>
              <button type="button" class="clear-btn" @click="clearFilters">Xem tất cả dịch vụ</button>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- Sheet lọc Bảo hiểm cho Mobile / Tablet -->
    <div
      v-if="mobileFilterSheetOpen"
      class="sheet-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="mobile-filter-sheet-title"
      @click.self="mobileFilterSheetOpen = false"
    >
      <div class="filter-sheet">
        <div class="sheet-head">
          <h2 id="mobile-filter-sheet-title">Bộ lọc bảo hiểm hỗ trợ</h2>
          <button
            type="button"
            class="sheet-close-btn"
            aria-label="Đóng bộ lọc"
            @click="mobileFilterSheetOpen = false"
          >
            <X :size="18" :stroke-width="2.2" aria-hidden="true" />
          </button>
        </div>

        <p class="sheet-desc">Chọn đơn vị bảo hiểm để lọc nhanh các dịch vụ được áp dụng thanh toán hoặc bảo lãnh viện phí.</p>

        <div class="sheet-options">
          <button
            v-for="item in insuranceOptions"
            :key="item"
            type="button"
            class="sheet-option"
            :class="{ selected: selectedInsuranceProviders.includes(item) }"
            :aria-pressed="selectedInsuranceProviders.includes(item)"
            @click="toggleInsuranceProvider(item)"
          >
            <span class="checkmark" aria-hidden="true">
              <Check v-if="selectedInsuranceProviders.includes(item)" :size="12" :stroke-width="3" />
            </span>
            <span>{{ item }}</span>
          </button>
        </div>

        <div class="sheet-actions">
          <button
            type="button"
            class="sheet-reset-btn"
            @click="selectedInsuranceProviders = []"
          >
            Bỏ chọn
          </button>
          <button
            type="button"
            class="sheet-apply-btn"
            @click="mobileFilterSheetOpen = false"
          >
            Áp dụng ({{ visibleCards.length }} dịch vụ)
          </button>
        </div>
      </div>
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
.services-public {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

.page-hero {
  padding: 36px 0 32px;
  background:
    radial-gradient(520px circle at 10% 20%, rgba(20, 184, 166, 0.12) 0%, transparent 60%),
    linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-split {
  display: grid;
  grid-template-columns: minmax(0, 1.15fr) minmax(300px, 0.85fr);
  align-items: end;
  gap: 24px 36px;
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
  font-size: clamp(26px, 3.6vw, 38px);
  line-height: 1.25;
  font-weight: 800;
}

.hero-text p {
  margin: 0;
  color: #475569;
  font-size: 15px;
  line-height: 1.6;
}

.hero-search-wrap {
  width: 100%;
  min-width: 0;
}

.search-box {
  position: relative;
  display: flex;
  align-items: center;
  width: 100%;
  background: #FFFFFF;
  border: 1.5px solid #CBD5E1;
  border-radius: 14px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.05);
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-box:focus-within {
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.search-icon {
  position: absolute;
  left: 14px;
  color: #64748B;
  pointer-events: none;
}

.search-box input {
  width: 100%;
  min-height: 48px;
  padding: 0 42px 0 42px;
  border: 0 !important;
  border-radius: 14px;
  background: transparent !important;
  box-shadow: none !important;
  font-size: 14.5px;
  color: #0F172A;
}

.search-box input::placeholder {
  color: #94A3B8;
}

.search-clear-btn {
  position: absolute;
  right: 8px;
  width: 30px;
  height: 30px;
  border: 0;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  display: inline-grid;
  place-items: center;
  cursor: pointer;
}

.search-clear-btn:hover {
  background: #E2E8F0;
  color: #0F172A;
}

.error-banner {
  margin-top: 16px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 12px 16px;
  border-radius: 14px;
  background: #FEF2F2;
  border: 1px solid #FECACA;
  color: #991B1B;
  font-size: 13.5px;
  font-weight: 500;
}

.retry-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 36px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #FCA5A5;
  background: #FFFFFF;
  color: #B91C1C;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.services-section {
  padding: 32px 0 64px;
}

.services-layout {
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr);
  gap: 28px;
  align-items: start;
}

.filter-rail {
  position: sticky;
  top: 92px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 20px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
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
  gap: 6px;
}

.filter-group p {
  margin: 0 0 2px;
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
  border-radius: 10px;
  background: transparent;
  padding: 7px 6px;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 500;
  text-align: left;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.filter-option:hover {
  background: #F8FAFC;
}

.filter-option.selected {
  color: #0F766E;
  font-weight: 600;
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
  font-variant-numeric: tabular-nums;
}

.filter-option.selected small {
  background: #CCFBF1;
  color: #0F766E;
}

.checkmark {
  width: 18px;
  height: 18px;
  border-radius: 5px;
  border: 1.5px solid #CBD5E1;
  background: #FFFFFF;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.filter-option.selected .checkmark,
.sheet-option.selected .checkmark {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.filter-help {
  padding: 15px;
  border-radius: 14px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  display: grid;
  gap: 8px;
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

.filter-help-call {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  margin-top: 2px;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  font-variant-numeric: tabular-nums;
}

.filter-help-call:hover {
  text-decoration: underline;
}

.services-panel {
  display: grid;
  gap: 16px;
  min-width: 0;
}

/* Mobile Filter Bar (ẩn trên Desktop) */
.mobile-filter-bar {
  display: none;
}

.result-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.result-count {
  margin: 0;
  font-size: 14.5px;
  font-weight: 600;
  color: #475569;
}

.sort-control,
.sort-select-wrap {
  position: relative;
  display: inline-flex;
  align-items: center;
}

.sort-icon {
  position: absolute;
  left: 12px;
  color: #64748B;
  pointer-events: none;
}

.sort-select {
  appearance: none;
  -webkit-appearance: none;
  -moz-appearance: none;
  min-height: 42px;
  padding: 0 36px 0 34px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
}

.sort-select-chevron {
  position: absolute;
  right: 11px;
  color: #475569;
  pointer-events: none;
}

.active-filters-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.active-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 32px;
  padding: 0 12px;
  border: 1px solid #99F6E4;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.active-chip.chip-insurance {
  border-color: #BAE6FD;
  background: #F0F9FF;
  color: #0369A1;
}

.clear-all-link {
  border: 0;
  background: transparent;
  color: #64748B;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  padding: 4px 8px;
  text-decoration: underline;
}

.clear-all-link:hover {
  color: #0F766E;
}

.clear-btn {
  border: 1px solid #0D9488;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  min-height: 42px;
  padding: 0 20px;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.clear-btn:hover {
  background: #0F766E;
}

/* Skeleton Loader */
.skeleton-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 12px;
}

.skeleton-row,
.skeleton-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.skeleton-foot {
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
}

.skeleton-box {
  display: block;
  border-radius: 10px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.sk-icon { width: 44px; height: 44px; border-radius: 12px; }
.sk-pill { width: 72px; height: 24px; border-radius: 999px; }
.sk-tag { width: 104px; height: 20px; border-radius: 999px; }
.sk-title { width: 80%; height: 22px; }
.sk-line { width: 100%; height: 14px; }
.sk-line.short { width: 65%; }
.sk-price { width: 92px; height: 22px; }
.sk-btn { width: 84px; height: 34px; border-radius: 999px; }

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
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
  transition: transform 160ms ease, box-shadow 160ms ease, border-color 160ms ease;
}

.service-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 26px rgba(13, 148, 136, 0.1);
}

.card-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.service-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  background: #CCFBF1;
  color: #0F766E;
  flex-shrink: 0;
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
  white-space: nowrap;
}

.card-tags {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.cat-tag {
  display: inline-flex;
  align-items: center;
  padding: 3px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  font-size: 12px;
  font-weight: 700;
  color: #0F766E;
}

.bhyt-badge {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 3px 9px;
  border-radius: 999px;
  background: #ECFDF5;
  border: 1px solid #A7F3D0;
  color: #047857;
  font-size: 11.5px;
  font-weight: 700;
}

.service-card h2 {
  margin: 0;
  font-size: 17.5px;
  line-height: 1.4;
  font-weight: 700;
  color: #0F172A;
}

.service-card p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #475569;
  display: -webkit-box;
  -webkit-line-clamp: 3;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.card-footer {
  display: flex;
  flex-wrap: nowrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 14px;
  border-top: 1px solid #F1F5F9;
}

.service-price {
  color: #0F766E;
  font-size: 17px;
  font-weight: 800;
  white-space: nowrap;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

.card-actions {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

.detail-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  padding: 6px 8px;
}

.detail-link:hover {
  color: #0F766E;
}

.book-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 36px;
  padding: 0 14px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 140ms ease;
}

.book-pill:hover {
  background: #0F766E;
}

.empty-box {
  grid-column: 1 / -1;
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 20px;
  padding: 40px 24px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.empty-icon {
  width: 56px;
  height: 56px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D9488;
  display: grid;
  place-items: center;
}

.empty-box h3,
.empty-box p {
  margin: 0;
}

.empty-box p {
  color: #475569;
  font-size: 14px;
  max-width: 440px;
  line-height: 1.55;
}

/* Mobile Insurance Filter Sheet */
.sheet-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  background: rgba(15, 23, 42, 0.48);
  backdrop-filter: blur(4px);
  display: flex;
  align-items: flex-end;
  justify-content: center;
}

.filter-sheet {
  width: 100%;
  max-width: 520px;
  background: #FFFFFF;
  border-radius: 24px 24px 0 0;
  padding: 20px 20px 24px;
  display: grid;
  gap: 16px;
  box-shadow: 0 -16px 40px rgba(15, 23, 42, 0.18);
}

.sheet-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.sheet-head h2 {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
}

.sheet-close-btn {
  width: 38px;
  height: 38px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #F8FAFC;
  color: #334155;
  display: inline-grid;
  place-items: center;
  cursor: pointer;
}

.sheet-desc {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #475569;
}

.sheet-options {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.sheet-option {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 46px;
  padding: 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
}

.sheet-option.selected {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.sheet-actions {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 10px;
  padding-top: 6px;
}

.sheet-reset-btn {
  min-height: 46px;
  padding: 0 18px;
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
}

.sheet-apply-btn {
  min-height: 46px;
  padding: 0 20px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 14.5px;
  font-weight: 700;
  cursor: pointer;
}

@media (max-width: 960px) {
  .hero-split {
    grid-template-columns: 1fr;
    gap: 16px;
  }

  .services-layout {
    grid-template-columns: 1fr;
  }

  .filter-rail {
    display: none;
  }

  .mobile-filter-bar {
    display: flex;
    align-items: center;
    gap: 8px;
    min-width: 0;
  }

  .mobile-chips-scroll {
    flex: 1 1 auto;
    min-width: 0;
    display: flex;
    align-items: center;
    gap: 8px;
    overflow-x: auto;
    scrollbar-width: none;
    -webkit-overflow-scrolling: touch;
    padding-bottom: 2px;
  }

  .mobile-chips-scroll::-webkit-scrollbar {
    display: none;
  }

  .mobile-cat-chip {
    flex: 0 0 auto;
    min-height: 44px;
    padding: 0 15px;
    border: 1px solid #CBD5E1;
    border-radius: 999px;
    background: #FFFFFF;
    color: #334155;
    font: inherit;
    font-size: 13px;
    font-weight: 600;
    white-space: nowrap;
    cursor: pointer;
  }

  .mobile-cat-chip.active {
    border-color: #0D9488;
    background: #0D9488;
    color: #FFFFFF;
  }

  .mobile-filter-trigger {
    flex: 0 0 auto;
    display: inline-flex;
    align-items: center;
    gap: 6px;
    min-height: 44px;
    padding: 0 14px;
    border: 1px solid #CBD5E1;
    border-radius: 999px;
    background: #FFFFFF;
    color: #0F172A;
    font: inherit;
    font-size: 13px;
    font-weight: 700;
    white-space: nowrap;
    cursor: pointer;
  }

  .sort-select {
    min-height: 44px;
  }

  .mobile-filter-trigger.has-active {
    border-color: #0D9488;
    background: #F0FDFA;
    color: #0F766E;
  }

  .mobile-filter-badge {
    min-width: 18px;
    height: 18px;
    padding: 0 5px;
    border-radius: 999px;
    background: #0D9488;
    color: #FFFFFF;
    font-size: 11px;
    font-weight: 700;
    display: inline-grid;
    place-items: center;
  }
}

@media (max-width: 640px) {
  .container {
    width: calc(100% - 24px);
  }

  .page-hero {
    padding: 20px 0 18px;
  }

  .hero-text p {
    font-size: 14px;
  }

  .services-section {
    padding: 18px 0 48px;
  }

  .service-grid {
    grid-template-columns: 1fr;
  }

  .service-card {
    padding: 18px;
  }

  .result-bar {
    gap: 8px;
  }

  .sort-select {
    min-height: 44px;
    font-size: 13px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .skeleton-box {
    animation: none;
  }
}
</style>
