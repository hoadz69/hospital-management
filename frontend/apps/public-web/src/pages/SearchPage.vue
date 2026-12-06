<script setup lang="ts">
import { ArrowRight, Check, Search, SlidersHorizontal } from "lucide-vue-next";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  buildPublicSearchResults,
  buildPublicSearchSpecialties,
  filterPublicSearchResults,
  publicSearchTabs,
  type PublicSearchTab
} from "../components/publicSearchResultsModel";
import { blogListRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const router = useRouter();

const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const searchQuery = ref(resolveQuery(route.query.q));
const activeTab = ref<PublicSearchTab>(resolveTab(route.query.tab));
const selectedSpecialties = ref<string[]>([]);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const allResults = computed(() => buildPublicSearchResults(services.value, staff.value));
const specialties = computed(() => buildPublicSearchSpecialties(allResults.value));
const filteredResults = computed(() =>
  filterPublicSearchResults(allResults.value, {
    query: searchQuery.value,
    tab: activeTab.value,
    specialties: selectedSpecialties.value
  })
);

const resultLabel = computed(() => {
  const count = filteredResults.value.length;
  const total = allResults.value.length;
  if (activeTab.value === "Bài viết") {
    return "Bạn có thể xem toàn bộ bài viết chuyên môn tại Cẩm nang sức khỏe.";
  }

  return count > 0
    ? `Hiển thị ${count} trên tổng số ${total} kết quả`
    : `Không tìm thấy kết quả cho "${searchQuery.value || "từ khóa hiện tại"}".`;
});

watch(
  () => [route.query.q, route.query.tab],
  ([nextQuery, nextTab]) => {
    searchQuery.value = resolveQuery(nextQuery);
    activeTab.value = resolveTab(nextTab);
  }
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
    loadError.value = error instanceof Error ? error.message : "Không thể tải dữ liệu tìm kiếm.";
  } finally {
    isLoading.value = false;
  }
});

function resolveQuery(value: unknown) {
  return typeof value === "string" ? value : "";
}

function resolveTab(value: unknown): PublicSearchTab {
  if (typeof value !== "string") return "Tất cả";
  const normalized = value.trim().toLowerCase();
  if (normalized === "bác sĩ" || normalized === "bac si") return "Bác sĩ";
  if (normalized === "dịch vụ" || normalized === "dich vu") return "Dịch vụ";
  if (normalized === "bài viết" || normalized === "bai viet") return "Bài viết";
  return publicSearchTabs.includes(value as PublicSearchTab) ? (value as PublicSearchTab) : "Tất cả";
}

function submitSearch() {
  const query = searchQuery.value.trim();
  void router.replace({
    path: "/search",
    query: {
      q: query || undefined,
      tab: activeTab.value === "Tất cả" ? undefined : activeTab.value
    }
  });
}

function setTab(tab: PublicSearchTab) {
  activeTab.value = tab;
  submitSearch();
}

function toggleSpecialty(label: string) {
  selectedSpecialties.value = selectedSpecialties.value.includes(label)
    ? selectedSpecialties.value.filter((item) => item !== label)
    : [...selectedSpecialties.value, label];
}

function clearSearchFilters() {
  selectedSpecialties.value = [];
  searchQuery.value = "";
  submitSearch();
}
</script>

<template>
  <main class="search-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Tìm kiếm' }
      ]"
    />

    <section class="search-hero" aria-labelledby="public-search-title">
      <div class="container">
        <span class="eyebrow">TÌM KIẾM NHANH · {{ brand.brandName }}</span>
        <h1 id="public-search-title">Tìm bác sĩ, dịch vụ và chuyên khoa</h1>

        <form class="search-box" role="search" @submit.prevent="submitSearch">
          <Search :size="19" :stroke-width="2" class="search-icon" aria-hidden="true" />
          <label for="public-search-input" class="sr-only">Từ khóa tìm kiếm</label>
          <input
            id="public-search-input"
            v-model="searchQuery"
            name="q"
            placeholder="Nhập tên bác sĩ, dịch vụ hoặc chuyên khoa (ví dụ: Tim mạch, Nhi khoa)..."
          />
          <button type="submit">Tìm kiếm</button>
        </form>

        <p v-if="isLoading" class="load-note">Đang tìm kiếm dữ liệu...</p>
        <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>
      </div>
    </section>

    <section class="search-section">
      <div class="container search-layout">
        <aside class="filter-rail" aria-label="Bộ lọc tìm kiếm">
          <div class="filter-head">
            <SlidersHorizontal :size="17" :stroke-width="2" aria-hidden="true" />
            <h2>Lọc theo chuyên khoa</h2>
          </div>

          <div class="filter-group">
            <button
              v-for="specialty in specialties"
              :key="specialty"
              type="button"
              class="filter-option"
              :class="{ selected: selectedSpecialties.includes(specialty) }"
              :aria-pressed="selectedSpecialties.includes(specialty)"
              @click="toggleSpecialty(specialty)"
            >
              <span class="checkmark" aria-hidden="true">
                <Check v-if="selectedSpecialties.includes(specialty)" :size="12" :stroke-width="3" />
              </span>
              <span>{{ specialty }}</span>
            </button>
          </div>
        </aside>

        <div class="results-panel">
          <div class="tabs" role="tablist" aria-label="Phân loại kết quả">
            <button
              v-for="tab in publicSearchTabs"
              :key="tab"
              type="button"
              role="tab"
              :aria-selected="activeTab === tab"
              :class="{ active: activeTab === tab }"
              @click="setTab(tab)"
            >
              {{ tab }}
            </button>
          </div>

          <div class="result-row" aria-live="polite">
            <p>{{ resultLabel }}</p>
            <button
              v-if="selectedSpecialties.length > 0 || searchQuery.trim()"
              type="button"
              class="clear-btn"
              @click="clearSearchFilters"
            >
              Xóa bộ lọc
            </button>
          </div>

          <div v-if="activeTab === 'Bài viết'" class="article-panel">
            <h3>Khám phá Cẩm nang sức khỏe</h3>
            <p>Xem hàng loạt bài viết kiến thức y khoa được kiểm duyệt trực tiếp bởi đội ngũ bác sĩ phòng khám.</p>
            <RouterLink :to="blogListRoutePath" class="article-link">
              <span>Mở Cẩm nang sức khỏe</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>

          <div v-else class="result-grid" aria-label="Kết quả tìm kiếm">
            <article v-for="item in filteredResults" :key="item.id" class="result-card" :class="item.kind">
              <span class="kind-pill">{{ item.kind === "doctor" ? "Bác sĩ" : "Dịch vụ" }}</span>
              <h2>{{ item.title }}</h2>
              <p class="subtitle">{{ item.subtitle }}</p>
              <p class="desc">{{ item.description }}</p>
              <div class="meta-row">
                <small v-for="meta in item.meta" :key="meta">{{ meta }}</small>
              </div>
              <RouterLink :to="item.href" class="card-cta">
                <span>{{ item.actionLabel }}</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </article>

            <div v-if="!isLoading && filteredResults.length === 0" class="empty-box">
              <p>Không tìm thấy kết quả phù hợp. Vui lòng thử từ khóa khác.</p>
              <button type="button" class="clear-btn" @click="clearSearchFilters">Xem toàn bộ danh mục</button>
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
.search-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

.search-hero {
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
  margin-bottom: 8px;
}

.search-hero h1 {
  margin: 0 0 18px;
  font-size: clamp(28px, 3.6vw, 38px);
  font-weight: 800;
}

.search-box {
  max-width: 780px;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 8px 8px 8px 16px;
  border-radius: 16px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.05);
}

.search-icon {
  color: #64748B;
  flex-shrink: 0;
}

.search-box input {
  flex: 1;
  min-width: 0;
  border: 0;
  background: transparent;
  font: inherit;
  font-size: 15px;
  color: #0F172A;
  outline: 0;
}

.search-box button {
  min-height: 44px;
  padding: 0 22px;
  border: 0;
  border-radius: 12px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.load-note {
  margin: 12px 0 0;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 600;
}

.error-note {
  color: #DC2626;
}

.search-section {
  padding: 36px 0 64px;
}

.search-layout {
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
  gap: 14px;
}

.filter-head {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.filter-head h2 {
  margin: 0;
  font-size: 16px;
  color: #0F172A;
}

.filter-group {
  display: grid;
  gap: 6px;
}

.filter-option {
  display: flex;
  align-items: center;
  gap: 10px;
  border: 0;
  background: transparent;
  padding: 6px 0;
  color: #334155;
  font: inherit;
  font-size: 14px;
  text-align: left;
  cursor: pointer;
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

.results-panel {
  display: grid;
  gap: 18px;
}

.tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.tabs button {
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.tabs button.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.result-row {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
}

.result-row p {
  margin: 0;
  font-size: 14px;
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

.result-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.result-card,
.article-panel {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 10px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.kind-pill {
  width: fit-content;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.result-card h2,
.article-panel h3 {
  margin: 0;
  font-size: 18px;
}

.subtitle {
  margin: 0;
  color: #0D9488;
  font-size: 13.5px;
  font-weight: 600;
}

.desc,
.article-panel p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.6;
}

.meta-row {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.meta-row small {
  padding: 4px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.card-cta,
.article-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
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
  gap: 12px;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}

@media (max-width: 900px) {
  .search-layout,
  .result-grid {
    grid-template-columns: 1fr;
  }
}
</style>
