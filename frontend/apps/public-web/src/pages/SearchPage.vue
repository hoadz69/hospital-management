<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { StatusPill } from "@clinic-saas/ui";
import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import {
  buildPublicSearchResults,
  buildPublicSearchSpecialties,
  filterPublicSearchResults,
  publicSearchTabs,
  type PublicSearchResultCard,
  type PublicSearchTab
} from "../components/publicSearchResultsModel";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

const route = useRoute();
const router = useRouter();

type SearchActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const searchQuery = ref(resolveQuery(route.query.q));
const activeTab = ref<PublicSearchTab>(resolveTab(route.query.tab));
const selectedSpecialties = ref<string[]>([]);
const searchActionStatus = ref("");
const searchActionDraft = ref<SearchActionDraft | null>(null);

const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));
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
  if (activeTab.value === "Bai viet") {
    return "Bai viet se hien thi trong dot cap nhat noi dung tiep theo.";
  }

  return count > 0
    ? `Hien thi 1-${count} trong ${total} ket qua`
    : `Khong tim thay ket qua cho "${searchQuery.value || "tu khoa hien tai"}". Thu tu khoa khac.`;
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
    const [serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);
    services.value = serviceResult.items;
    staff.value = staffResult.items;
    source.value = serviceResult.source === "api" && staffResult.source === "api" ? "api" : "mock";
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc ket qua tim kiem.";
  } finally {
    isLoading.value = false;
  }
});

function resolveQuery(value: unknown) {
  return typeof value === "string" ? value : "";
}

function resolveTab(value: unknown): PublicSearchTab {
  return publicSearchTabs.includes(value as PublicSearchTab) ? value as PublicSearchTab : "Tat ca";
}

function recordSearchAction(
  title: string,
  detail: string,
  backendScope = "Public search index, ranking, article search va server-side facets van la backend/CMS slice sau."
) {
  searchActionDraft.value = {
    title,
    detail,
    backendScope
  };
  searchActionStatus.value = `${title}: ${detail}`;
}

function recordSearchBookingIntent() {
  recordSearchAction(
    "Search booking intent draft",
    `${filteredResults.value.length} ket qua dang hien thi voi tab ${activeTab.value}; giu nguyen dieu huong /booking.`,
    "Booking intent attribution tu public search, campaign source va abandoned-booking recovery van la backend/provider slice sau."
  );
}

function recordSearchResultIntent(item: PublicSearchResultCard) {
  recordSearchAction(
    item.kind === "doctor" ? "Doctor result click draft" : "Service result click draft",
    `${item.title}: da ghi nhan click local tu search result truoc khi dieu huong ${item.href}.`,
    "Search click analytics, ranking feedback, result attribution va conversion audit persistence van la backend/CMS slice sau."
  );
}

function submitSearch() {
  const query = searchQuery.value.trim();
  void router.replace({
    path: "/search",
    query: {
      q: query || undefined,
      tab: activeTab.value === "Tat ca" ? undefined : activeTab.value
    }
  });
  recordSearchAction(
    query ? "Search query draft" : "Search reset draft",
    query
      ? `${query}: da cap nhat query local va URL; public search index/ranking API chua duoc goi.`
      : "Da reset query search local; public search index/ranking API chua duoc goi."
  );
}

function setTab(tab: PublicSearchTab) {
  activeTab.value = tab;
  submitSearch();
  recordSearchAction(
    "Search tab draft",
    `${tab}: da chon tab search local; content index va article search API chua duoc goi.`
  );
}

function toggleSpecialty(label: string) {
  selectedSpecialties.value = selectedSpecialties.value.includes(label)
    ? selectedSpecialties.value.filter((item) => item !== label)
    : [...selectedSpecialties.value, label];
  recordSearchAction(
    "Specialty facet draft",
    `${label}: da cap nhat specialty filter local; server-side search facets chua duoc goi.`
  );
}

function clearSearchFilters() {
  selectedSpecialties.value = [];
  recordSearchAction(
    "Clear facet draft",
    "Da xoa specialty filters local; server-side search facets chua duoc goi."
  );
}
</script>

<template>
  <main class="search-page">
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
        <RouterLink to="/booking">Dat lich</RouterLink>
      </div>
      <RouterLink to="/booking" class="topbar-cta" @click="recordSearchBookingIntent">Dat lich ngay</RouterLink>
    </nav>

    <section class="search-hero" aria-labelledby="public-search-title">
      <div class="heading-kicker">
        <p>Tim kiem phong kham</p>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>
      <h1 id="public-search-title">Tim bac si, dich vu, chuyen khoa</h1>
      <form class="search-box" role="search" @submit.prevent="submitSearch">
        <label for="public-search-input">Tu khoa</label>
        <input
          id="public-search-input"
          v-model="searchQuery"
          name="q"
          placeholder="Tim bac si, dich vu, chuyen khoa..."
        />
        <button type="submit">Tim kiem</button>
      </form>
      <p v-if="isLoading" class="load-state">Dang tai ket qua...</p>
      <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
    </section>

    <section class="search-body">
      <aside class="filter-rail" aria-label="Bo loc tim kiem">
        <h2>Bo loc</h2>
        <div class="filter-group">
          <p>Chuyen khoa</p>
          <button
            v-for="specialty in specialties"
            :key="specialty"
            type="button"
            class="filter-option"
            :class="{ selected: selectedSpecialties.includes(specialty) }"
            :aria-pressed="selectedSpecialties.includes(specialty)"
            @click="toggleSpecialty(specialty)"
          >
            <span class="checkmark" aria-hidden="true"></span>
            <span>{{ specialty }}</span>
          </button>
        </div>
        <div class="filter-group">
          <p>Ngon ngu</p>
          <span class="filter-note">Tieng Viet</span>
          <span class="filter-note">Tieng Anh</span>
        </div>
        <div class="filter-group">
          <p>BHYT</p>
          <span class="filter-note">Co ho tro tai phong kham</span>
        </div>
        <div class="filter-group">
          <p>Gio trong</p>
          <span class="filter-note">Hom nay</span>
        </div>
      </aside>

      <div class="results-panel">
        <div class="tabs" role="tablist" aria-label="Loai ket qua">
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
            v-if="selectedSpecialties.length > 0"
            type="button"
            @click="clearSearchFilters"
          >
            Xoa bo loc
          </button>
        </div>
        <p v-if="searchActionStatus" class="search-action-status" role="status" aria-live="polite">
          {{ searchActionStatus }}
        </p>
        <section
          v-if="searchActionDraft"
          class="search-action-draft-card"
          aria-labelledby="search-action-draft-title"
        >
          <p>Local search draft</p>
          <h2 id="search-action-draft-title">{{ searchActionDraft.title }}</h2>
          <span>{{ searchActionDraft.detail }}</span>
          <small>{{ searchActionDraft.backendScope }}</small>
        </section>

        <div v-if="activeTab === 'Bai viet'" class="article-panel">
          <strong>Bai viet sap duoc cap nhat</strong>
          <p>Hien tai ban co the tim theo bac si, dich vu va chuyen khoa de dat lich nhanh hon.</p>
        </div>

        <div v-else class="result-grid" aria-label="Ket qua tim kiem">
          <article v-for="item in filteredResults" :key="item.id" class="result-card" :class="item.kind">
            <span>{{ item.kind === "doctor" ? "Bac si" : "Dich vu" }}</span>
            <h2>{{ item.title }}</h2>
            <p>{{ item.subtitle }}</p>
            <p>{{ item.description }}</p>
            <div class="meta-row">
              <small v-for="meta in item.meta" :key="meta">{{ meta }}</small>
            </div>
            <RouterLink :to="item.href" @click="recordSearchResultIntent(item)">{{ item.actionLabel }} &gt;</RouterLink>
          </article>

          <p v-if="!isLoading && filteredResults.length === 0" class="empty-state">
            Khong tim thay ket qua cho "{{ searchQuery || "tu khoa hien tai" }}". Thu tu khoa khac.
          </p>
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.search-page {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.site-nav,
.brand-mark,
.nav-links,
.heading-kicker,
.search-box,
.search-body,
.filter-option,
.tabs,
.result-row,
.meta-row {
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
.result-card a {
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

.search-hero {
  display: grid;
  gap: 16px;
  padding: 56px clamp(16px, 7vw, 64px) 28px;
}

.heading-kicker {
  gap: 10px;
  flex-wrap: wrap;
}

.heading-kicker p,
.search-hero h1,
.load-state,
.filter-rail h2,
.filter-group p,
.result-row p,
.result-card h2,
.result-card p,
.article-panel p,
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

.search-hero h1 {
  max-width: 760px;
  font-size: 40px;
  line-height: 48px;
}

.search-box {
  max-width: 860px;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 10px;
}

.search-box label {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0 0 0 0);
}

.search-box input {
  min-width: 0;
  flex: 1;
  border: 0;
  background: transparent;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 15px;
  outline: none;
  padding: 0 8px;
}

.search-box button,
.result-row button {
  border: 0;
  border-radius: 8px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font: inherit;
  font-size: 13px;
  font-weight: 850;
  cursor: pointer;
}

.search-box button {
  min-height: 42px;
  padding: 0 22px;
}

.load-state {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.error-state {
  color: var(--color-status-danger);
}

.search-body {
  align-items: flex-start;
  gap: 28px;
  padding: 0 clamp(16px, 7vw, 64px) 56px;
}

.filter-rail,
.result-card,
.article-panel {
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
  gap: 10px;
  border: 0;
  background: transparent;
  padding: 4px 0;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  font-weight: 650;
  text-align: left;
  cursor: pointer;
}

.checkmark {
  width: 18px;
  height: 18px;
  display: inline-grid;
  flex: 0 0 18px;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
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

.filter-note {
  border-radius: 999px;
  background: var(--color-surface-muted);
  padding: 7px 10px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.results-panel {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 16px;
}

.tabs {
  flex-wrap: wrap;
  gap: 8px;
}

.tabs button {
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  padding: 0 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 800;
  cursor: pointer;
}

.tabs button.active {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.result-row {
  justify-content: space-between;
  gap: 16px;
}

.result-row p,
.result-card p,
.article-panel p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.result-row button {
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  border: 1px solid var(--color-border-subtle);
  padding: 8px 12px;
}

.search-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 10px 12px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 750;
  line-height: 18px;
}

.search-action-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 28%, var(--color-border-subtle));
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
  padding: 14px 16px;
}

.search-action-draft-card p,
.search-action-draft-card h2,
.search-action-draft-card span,
.search-action-draft-card small {
  margin: 0;
}

.search-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  letter-spacing: 0;
  line-height: 15px;
  text-transform: uppercase;
}

.search-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.search-action-draft-card span,
.search-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 750;
  line-height: 18px;
}

.result-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.result-card {
  display: grid;
  gap: 10px;
  padding: 22px;
}

.result-card > span {
  width: fit-content;
  border-radius: 999px;
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  padding: 5px 9px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 850;
}

.result-card.doctor > span {
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.result-card h2 {
  font-size: 18px;
  line-height: 24px;
}

.meta-row {
  flex-wrap: wrap;
  gap: 8px;
}

.meta-row small {
  border-radius: 999px;
  background: var(--color-surface-muted);
  padding: 5px 8px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 750;
}

.result-card a {
  width: fit-content;
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 850;
}

.article-panel,
.empty-state {
  padding: 22px;
}

.article-panel {
  display: grid;
  gap: 8px;
}

.article-panel strong {
  font-size: 16px;
}

.empty-state {
  grid-column: 1 / -1;
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 750;
}

@media (max-width: 900px) {
  .nav-links,
  .topbar-cta {
    display: none;
  }

  .search-body {
    display: grid;
    grid-template-columns: 1fr;
  }

  .filter-rail {
    width: auto;
    max-width: none;
  }
}

@media (max-width: 640px) {
  .search-hero h1 {
    font-size: 32px;
    line-height: 40px;
  }

  .search-box {
    align-items: stretch;
    flex-direction: column;
  }

  .result-row {
    align-items: flex-start;
    flex-direction: column;
  }

  .result-grid {
    grid-template-columns: 1fr;
  }
}
</style>
