<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowRight,
  BookOpen,
  CalendarCheck,
  Check,
  ChevronDown,
  FlaskConical,
  HeartPulse,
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
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import type { ClinicService, StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import MedicalEditorialArtwork from "../components/MedicalEditorialArtwork.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  extractDynamicBlogArticles,
  resolveBlogArtworkVariant,
  resolveClinicBrandInfo,
  resolveDoctorPortraitTone
} from "../components/publicEditorialV3Model";
import {
  buildPublicSearchResults,
  buildPublicSearchSpecialties,
  filterPublicBlogSearchResults,
  filterPublicSearchResults,
  publicSearchQuickKeywords,
  publicSearchTabs,
  type PublicSearchTab
} from "../components/publicSearchResultsModel";
import type { PublicServiceIconKey } from "../components/publicServicesV3Model";
import { blogListRoutePath, bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const router = useRouter();

const settings = ref<WebsiteSettings | null>(null);
const blogPage = ref<WebsitePage | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const searchQuery = ref(resolveQuery(route.query.q));
const activeTab = ref<PublicSearchTab>(resolveTab(route.query.tab));
const selectedSpecialties = ref<string[]>([]);
const mobileFiltersOpen = ref(false);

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

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const allResults = computed(() => buildPublicSearchResults(services.value, staff.value));
const allBlogArticles = computed(() => extractDynamicBlogArticles(blogPage.value, staff.value));
const specialties = computed(() => buildPublicSearchSpecialties(allResults.value));

const matchedDoctors = computed(() =>
  filterPublicSearchResults(allResults.value, {
    query: searchQuery.value,
    tab: "Bác sĩ",
    specialties: selectedSpecialties.value
  })
);

const matchedServices = computed(() =>
  filterPublicSearchResults(allResults.value, {
    query: searchQuery.value,
    tab: "Dịch vụ",
    specialties: selectedSpecialties.value
  })
);

const matchedArticles = computed(() =>
  filterPublicBlogSearchResults(allBlogArticles.value, searchQuery.value, selectedSpecialties.value)
);

const filteredResults = computed(() =>
  filterPublicSearchResults(allResults.value, {
    query: searchQuery.value,
    tab: activeTab.value,
    specialties: selectedSpecialties.value
  })
);

const tabCounts = computed<Record<PublicSearchTab, number>>(() => ({
  "Tất cả": matchedDoctors.value.length + matchedServices.value.length + matchedArticles.value.length,
  "Bác sĩ": matchedDoctors.value.length,
  "Dịch vụ": matchedServices.value.length,
  "Bài viết": matchedArticles.value.length
}));

const resultLabel = computed(() => {
  if (activeTab.value === "Bài viết") {
    const count = matchedArticles.value.length;
    return count > 0
      ? `Tìm thấy ${count} bài viết y khoa phù hợp`
      : `Chưa có bài viết khớp với "${searchQuery.value || "bộ lọc hiện tại"}".`;
  }

  const count =
    activeTab.value === "Tất cả"
      ? tabCounts.value["Tất cả"]
      : filteredResults.value.length;

  return count > 0
    ? `Hiển thị ${count} kết quả phù hợp`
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
    const [snapshotRes, blogRes, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.getWebsitePage("blog").catch(() => ({ data: null })),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    blogPage.value =
      blogRes.data ?? snapshotRes.data.pages.find((p) => p.pageKey === "blog") ?? null;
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

function applyQuickKeyword(keyword: string) {
  searchQuery.value = keyword;
  submitSearch();
}

function clearSearchInput() {
  searchQuery.value = "";
  submitSearch();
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

function getServiceIcon(iconKey?: PublicServiceIconKey): Component {
  return (iconKey && serviceIconMap[iconKey]) || Stethoscope;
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
        <h1 id="public-search-title">Tìm bác sĩ, dịch vụ và cẩm nang y khoa</h1>

        <form class="search-box" role="search" @submit.prevent="submitSearch">
          <Search :size="19" :stroke-width="2" class="search-icon" aria-hidden="true" />
          <label for="public-search-input" class="sr-only">Từ khóa tìm kiếm</label>
          <input
            id="public-search-input"
            v-model="searchQuery"
            name="q"
            type="text"
            placeholder="Nhập tên bác sĩ, dịch vụ hoặc chuyên khoa (ví dụ: Tim mạch, Nhi khoa)..."
          />
          <button
            v-if="searchQuery.trim()"
            type="button"
            class="search-clear-icon-btn"
            aria-label="Xóa từ khóa"
            @click="clearSearchInput"
          >
            <X :size="16" :stroke-width="2.2" aria-hidden="true" />
          </button>
          <button type="submit" class="search-submit-btn">Tìm kiếm</button>
        </form>

        <!-- 6 chip gợi ý từ khóa 1 chạm -->
        <div class="quick-keyword-row" aria-label="Từ khóa gợi ý nhanh">
          <span class="quick-label">Gợi ý nhanh:</span>
          <button
            v-for="kw in publicSearchQuickKeywords"
            :key="kw"
            type="button"
            class="quick-keyword-chip"
            :class="{ active: searchQuery.trim().toLowerCase() === kw.toLowerCase() }"
            @click="applyQuickKeyword(kw)"
          >
            {{ kw }}
          </button>
        </div>

        <p v-if="isLoading" class="load-note">Đang tìm kiếm dữ liệu...</p>
        <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>
      </div>
    </section>

    <section class="search-section">
      <div class="container search-layout">
        <!-- Bộ lọc chuyên khoa (Desktop sidebar / Mobile collapsible drawer) -->
        <aside class="filter-rail" aria-label="Bộ lọc tìm kiếm">
          <div class="filter-head desktop-filter-head">
            <SlidersHorizontal :size="17" :stroke-width="2" aria-hidden="true" />
            <h2>Lọc theo chuyên khoa</h2>
            <span v-if="selectedSpecialties.length > 0" class="selected-count-badge num-value">
              {{ selectedSpecialties.length }}
            </span>
          </div>

          <button
            type="button"
            class="mobile-filter-toggle"
            :aria-expanded="mobileFiltersOpen"
            @click="mobileFiltersOpen = !mobileFiltersOpen"
          >
            <span class="mobile-toggle-left">
              <SlidersHorizontal :size="16" :stroke-width="2" aria-hidden="true" />
              <span class="num-inline">Lọc theo chuyên khoa ({{ selectedSpecialties.length }})</span>
            </span>
            <ChevronDown
              :size="17"
              :stroke-width="2"
              class="mobile-toggle-chevron"
              :class="{ rotated: mobileFiltersOpen }"
              aria-hidden="true"
            />
          </button>

          <!-- Hàng chip chuyên khoa đang chọn trên mobile -->
          <div v-if="selectedSpecialties.length > 0" class="active-filter-chips">
            <button
              v-for="spec in selectedSpecialties"
              :key="spec"
              type="button"
              class="active-chip"
              @click="toggleSpecialty(spec)"
            >
              <span>{{ spec }}</span>
              <X :size="13" :stroke-width="2.4" aria-hidden="true" />
            </button>
          </div>

          <div class="filter-group" :class="{ 'mobile-open': mobileFiltersOpen }">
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
          <!-- Tabs có bộ đếm tabular-nums -->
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
              <span>{{ tab }}</span>
              <small class="tab-count num-value">{{ tabCounts[tab] }}</small>
            </button>
          </div>

          <div class="result-row" aria-live="polite">
            <p class="num-inline">{{ resultLabel }}</p>
            <button
              v-if="selectedSpecialties.length > 0 || searchQuery.trim()"
              type="button"
              class="clear-btn"
              @click="clearSearchFilters"
            >
              Xóa bộ lọc
            </button>
          </div>

          <!-- Tab Bài viết (Trả về bài viết khớp thật) -->
          <template v-if="activeTab === 'Bài viết'">
            <div v-if="matchedArticles.length > 0" class="blog-results-grid" aria-label="Bài viết y khoa khớp từ khóa">
              <article v-for="art in matchedArticles" :key="art.slug" class="blog-result-card">
                <div class="blog-result-thumb">
                  <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(art.category)" compact />
                  <span class="blog-cat-pill">{{ art.category }}</span>
                </div>
                <div class="blog-result-body">
                  <h3>{{ art.title }}</h3>
                  <p>{{ art.excerpt }}</p>
                  <div class="blog-result-foot">
                    <span class="blog-author-meta">{{ art.doctorName }} · <span class="num-value">{{ art.readTime }}</span></span>
                    <RouterLink :to="`/blog/${encodeURIComponent(art.slug)}`" class="card-cta">
                      <span>Đọc bài viết</span>
                      <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
                    </RouterLink>
                  </div>
                </div>
              </article>
            </div>

            <div v-else class="empty-box">
              <p>Chưa tìm thấy bài viết y khoa khớp từ khóa hiện tại.</p>
              <div class="empty-actions">
                <button type="button" class="clear-btn" @click="clearSearchFilters">Xóa bộ lọc</button>
                <RouterLink :to="blogListRoutePath" class="article-link">
                  <span>Mở Cẩm nang sức khỏe</span>
                  <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
                </RouterLink>
              </div>
            </div>
          </template>

          <!-- Tab Tất cả / Bác sĩ / Dịch vụ -->
          <template v-else>
            <div v-if="filteredResults.length > 0" class="result-grid" aria-label="Kết quả tìm kiếm">
              <article v-for="item in filteredResults" :key="item.id" class="result-card" :class="item.kind">
                <!-- Doctor Card -->
                <template v-if="item.kind === 'doctor'">
                  <div class="result-top-row">
                    <DoctorAvatarPortrait
                      :name="item.title"
                      :avatar-url="item.avatarUrl"
                      :tone="resolveDoctorPortraitTone(item.subtitle)"
                      size="sm"
                      verified
                    />
                    <div class="result-title-col">
                      <span class="kind-pill">Bác sĩ</span>
                      <h2>{{ item.title }}</h2>
                      <p class="subtitle">{{ item.subtitle }}</p>
                    </div>
                  </div>

                  <p class="desc">{{ item.description }}</p>

                  <div class="meta-row">
                    <small v-for="meta in item.meta" :key="meta" class="num-inline">{{ meta }}</small>
                  </div>

                  <div class="card-actions-row">
                    <RouterLink :to="item.href" class="card-cta">
                      <span>{{ item.actionLabel }}</span>
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </RouterLink>
                    <RouterLink
                      :to="`${bookingRoutePath}?doctorId=${encodeURIComponent(item.id.replace('doctor:', ''))}`"
                      class="card-book-btn"
                    >
                      <CalendarCheck :size="14" :stroke-width="2" aria-hidden="true" />
                      <span>Đặt lịch</span>
                    </RouterLink>
                  </div>
                </template>

                <!-- Service Card -->
                <template v-else>
                  <div class="service-top-row">
                    <span class="service-icon-badge" aria-hidden="true">
                      <component :is="getServiceIcon(item.serviceIcon)" :size="19" :stroke-width="2" />
                    </span>
                    <div class="service-head-meta">
                      <span class="kind-pill">Dịch vụ</span>
                      <span class="service-spec-label">{{ item.subtitle }}</span>
                    </div>
                  </div>

                  <h2>{{ item.title }}</h2>
                  <p class="desc">{{ item.description }}</p>

                  <div class="service-price-strip">
                    <strong class="service-price-value num-value">{{ item.priceLabel }}</strong>
                    <span v-if="item.durationLabel" class="service-duration num-value">{{ item.durationLabel }}</span>
                  </div>

                  <div class="card-actions-row">
                    <RouterLink :to="item.href" class="card-cta">
                      <span>{{ item.actionLabel }}</span>
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </RouterLink>
                    <RouterLink
                      :to="item.serviceId ? `${bookingRoutePath}?serviceId=${encodeURIComponent(item.serviceId)}` : bookingRoutePath"
                      class="card-book-btn"
                    >
                      <CalendarCheck :size="14" :stroke-width="2" aria-hidden="true" />
                      <span>Đặt lịch</span>
                    </RouterLink>
                  </div>
                </template>
              </article>
            </div>

            <!-- Khối Bài viết y khoa liên quan trong Tab Tất cả -->
            <section
              v-if="activeTab === 'Tất cả' && matchedArticles.length > 0"
              class="related-blog-block"
              aria-labelledby="search-related-blog-title"
            >
              <div class="related-blog-head">
                <div class="related-blog-title-wrap">
                  <BookOpen :size="18" :stroke-width="2" aria-hidden="true" />
                  <h3 id="search-related-blog-title">
                    Bài viết y khoa liên quan (<span class="num-value">{{ matchedArticles.length }}</span>)
                  </h3>
                </div>
                <button type="button" class="view-all-blog-btn" @click="setTab('Bài viết')">
                  <span>Xem tất cả bài viết</span>
                  <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                </button>
              </div>

              <div class="blog-results-grid">
                <article v-for="art in matchedArticles.slice(0, 2)" :key="art.slug" class="blog-result-card">
                  <div class="blog-result-thumb">
                    <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(art.category)" compact />
                    <span class="blog-cat-pill">{{ art.category }}</span>
                  </div>
                  <div class="blog-result-body">
                    <h4>{{ art.title }}</h4>
                    <p>{{ art.excerpt }}</p>
                    <div class="blog-result-foot">
                      <span class="blog-author-meta">{{ art.doctorName }} · <span class="num-value">{{ art.readTime }}</span></span>
                      <RouterLink :to="`/blog/${encodeURIComponent(art.slug)}`" class="card-cta">
                        <span>Đọc bài viết</span>
                        <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
                      </RouterLink>
                    </div>
                  </div>
                </article>
              </div>
            </section>

            <div
              v-if="!isLoading && filteredResults.length === 0 && (activeTab !== 'Tất cả' || matchedArticles.length === 0)"
              class="empty-box"
            >
              <p>Không tìm thấy kết quả phù hợp. Vui lòng thử từ khóa hoặc chuyên khoa khác.</p>
              <button type="button" class="clear-btn" @click="clearSearchFilters">Xem toàn bộ danh mục</button>
            </div>
          </template>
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

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.num-inline {
  font-variant-numeric: tabular-nums;
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

.search-hero {
  padding: 44px 0 34px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.eyebrow {
  display: inline-block;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.search-hero h1 {
  margin: 0 0 18px;
  font-size: clamp(26px, 3.6vw, 38px);
  font-weight: 800;
  line-height: 1.2;
}

.search-box {
  max-width: 780px;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 7px 7px 7px 16px;
  border-radius: 14px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.05);
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-box:focus-within {
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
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

.search-clear-icon-btn {
  width: 30px;
  height: 30px;
  border: 0;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  display: grid;
  place-items: center;
  cursor: pointer;
  flex-shrink: 0;
}

.search-clear-icon-btn:hover {
  background: #E2E8F0;
  color: #0F172A;
}

.search-submit-btn {
  min-height: 44px;
  padding: 0 22px;
  border: 0;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.quick-keyword-row {
  margin-top: 14px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.quick-label {
  font-size: 13px;
  font-weight: 600;
  color: #64748B;
}

.quick-keyword-chip {
  min-height: 34px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.quick-keyword-chip:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.quick-keyword-chip.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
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
  padding: 36px 0 68px;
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
  padding: 20px;
  display: grid;
  gap: 14px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
}

.filter-head {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.filter-head h2 {
  margin: 0;
  font-size: 15.5px;
  font-weight: 700;
  color: #0F172A;
}

.selected-count-badge {
  margin-left: auto;
  padding: 2px 8px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11.5px;
  font-weight: 700;
}

.mobile-filter-toggle {
  display: none;
  width: 100%;
  min-height: 44px;
  padding: 0 14px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #F8FAFC;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  align-items: center;
  justify-content: space-between;
  cursor: pointer;
}

.mobile-toggle-left {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.mobile-toggle-chevron {
  color: #64748B;
  transition: transform 180ms ease;
}

.mobile-toggle-chevron.rotated {
  transform: rotate(180deg);
}

.active-filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.active-chip {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 30px;
  padding: 0 10px;
  border-radius: 999px;
  border: 1px solid #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.filter-group {
  display: grid;
  gap: 4px;
}

.filter-option {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 38px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  padding: 6px 8px;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 500;
  text-align: left;
  cursor: pointer;
  transition: background-color 130ms ease, color 130ms ease;
}

.filter-option:hover {
  background: #F8FAFC;
  color: #0F766E;
}

.filter-option.selected {
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 600;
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

.filter-option.selected .checkmark {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.results-panel {
  display: grid;
  gap: 20px;
  min-width: 0;
}

.tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.tabs button {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.tabs button:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.tab-count {
  padding: 2px 7px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
}

.tabs button.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.tabs button.active .tab-count {
  background: rgba(255, 255, 255, 0.24);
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
  min-height: 36px;
  padding: 0 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.clear-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

.result-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
}

.result-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  align-content: space-between;
  gap: 12px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  transition: transform 160ms ease, border-color 160ms ease, box-shadow 160ms ease;
}

.result-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 26px rgba(13, 148, 136, 0.08);
}

.result-top-row {
  display: flex;
  align-items: center;
  gap: 14px;
}

.result-title-col {
  display: grid;
  gap: 3px;
  min-width: 0;
}

.service-top-row {
  display: flex;
  align-items: center;
  gap: 12px;
}

.service-icon-badge {
  width: 40px;
  height: 40px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.service-head-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.service-spec-label {
  font-size: 12.5px;
  font-weight: 600;
  color: #475569;
}

.kind-pill {
  width: fit-content;
  padding: 3px 9px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.result-card h2 {
  margin: 0;
  font-size: 17.5px;
  font-weight: 700;
  line-height: 1.35;
}

.subtitle {
  margin: 0;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 600;
}

.desc {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.55;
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

.service-price-strip {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 10px;
  padding: 10px 14px;
  border-radius: 12px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.service-price-value {
  color: #0F766E;
  font-size: 18px;
  font-weight: 800;
}

.service-duration {
  font-size: 12.5px;
  font-weight: 600;
  color: #64748B;
}

.card-actions-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.card-cta,
.article-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
}

.card-cta:hover,
.article-link:hover {
  color: #0D9488;
}

.card-book-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  min-height: 38px;
  padding: 0 13px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

/* Blog results */
.related-blog-block {
  margin-top: 10px;
  display: grid;
  gap: 14px;
}

.related-blog-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.related-blog-title-wrap {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.related-blog-title-wrap h3 {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
  color: #0F172A;
}

.view-all-blog-btn {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 0;
  background: transparent;
  color: #0F766E;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.blog-results-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 18px;
}

.blog-result-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  overflow: hidden;
  display: grid;
  grid-template-rows: auto 1fr;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
}

.blog-result-thumb {
  position: relative;
  height: 126px;
  border-bottom: 1px solid #E2E8F0;
}

.blog-cat-pill {
  position: absolute;
  top: 10px;
  left: 12px;
  padding: 4px 10px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.94);
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.blog-result-body {
  padding: 18px 20px 20px;
  display: grid;
  gap: 10px;
  align-content: space-between;
}

.blog-result-body h3,
.blog-result-body h4 {
  margin: 0;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.4;
}

.blog-result-body p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.55;
}

.blog-result-foot {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.blog-author-meta {
  font-size: 12px;
  color: #64748B;
  font-weight: 600;
}

.empty-box {
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 18px;
  padding: 36px 24px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.empty-box p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
}

.empty-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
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
  .search-hero {
    padding: 32px 0 26px;
  }

  .search-section {
    padding: 24px 0 56px;
  }

  .search-layout,
  .result-grid,
  .blog-results-grid {
    grid-template-columns: 1fr;
  }

  .filter-rail {
    padding: 14px;
    gap: 10px;
  }

  .desktop-filter-head {
    display: none;
  }

  .mobile-filter-toggle {
    display: flex;
  }

  .filter-group {
    display: none;
  }

  .filter-group.mobile-open {
    display: grid;
    padding-top: 6px;
    border-top: 1px solid #F1F5F9;
  }

  .card-book-btn {
    min-height: 44px;
    padding: 0 16px;
  }
}

@media (max-width: 520px) {
  .search-box {
    flex-wrap: wrap;
    padding: 10px;
  }

  .search-submit-btn {
    width: 100%;
  }
}
</style>
