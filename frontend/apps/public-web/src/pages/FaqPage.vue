<script setup lang="ts">
import {
  ArrowRight,
  BookHeart,
  Calendar,
  CheckCircle2,
  ChevronDown,
  CreditCard,
  FileText,
  MessageCircle,
  Search,
  ShieldCheck,
  Stethoscope,
  ThumbsUp,
  X
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  defaultFaqCategories,
  extractDynamicFaqEntries,
  resolveClinicBrandInfo,
  type FaqCategoryIconKey
} from "../components/publicEditorialV3Model";
import {
  authLoginRoutePath,
  bookingRoutePath,
  contactRoutePath,
  homeRoutePath,
  pricingRoutePath,
  servicesRoutePath
} from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const faqIconMap: Record<FaqCategoryIconKey, Component> = {
  calendar: Calendar,
  "credit-card": CreditCard,
  stethoscope: Stethoscope,
  "book-heart": BookHeart,
  "file-text": FileText,
  shield: ShieldCheck
};

const quickKeywords = [
  "Không cần tài khoản",
  "BHYT",
  "Nhịn ăn",
  "Đổi lịch",
  "Sổ khám bệnh"
] as const;

const settings = ref<WebsiteSettings | null>(null);
const faqPage = ref<WebsitePage | null>(null);
const searchQuery = ref("");
const selectedCategory = ref<string>("all");
const openFaqId = ref<string>("");
const feedbackMap = ref<Record<string, "helpful" | "need-more">>({});

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const allFaqEntries = computed(() => extractDynamicFaqEntries(faqPage.value));

const categoriesWithCounts = computed(() => {
  const entries = allFaqEntries.value;
  return defaultFaqCategories.map((cat) => ({
    ...cat,
    count: entries.filter((item) => item.categoryId === cat.id).length
  }));
});

function normalizeText(value: string) {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/gi, "d")
    .toLowerCase();
}

const filteredFaqEntries = computed(() => {
  const keyword = normalizeText(searchQuery.value.trim());
  return allFaqEntries.value.filter((entry) => {
    const matchCategory = selectedCategory.value === "all" || entry.categoryId === selectedCategory.value;
    if (!matchCategory) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return (
      normalizeText(entry.question).includes(keyword) ||
      normalizeText(entry.answer).includes(keyword)
    );
  });
});

function resolveFaqAction(categoryId: string): { label: string; to: string } {
  switch (categoryId) {
    case "booking":
      return { label: "Đặt lịch khám ngay", to: bookingRoutePath };
    case "pricing":
      return { label: "Xem bảng giá niêm yết", to: pricingRoutePath };
    case "portal":
    case "records":
      return { label: "Mở Sổ khám bệnh", to: `${authLoginRoutePath}?tab=patient` };
    case "services":
      return { label: "Xem danh mục dịch vụ", to: servicesRoutePath };
    default:
      return { label: "Liên hệ hỗ trợ phòng khám", to: contactRoutePath };
  }
}

function toggleFaq(id: string) {
  openFaqId.value = openFaqId.value === id ? "" : id;
}

function selectCategory(categoryId: string) {
  selectedCategory.value = categoryId;
  const first = filteredFaqEntries.value[0];
  openFaqId.value = first?.id ?? "";
}

function applyQuickKeyword(keyword: string) {
  selectedCategory.value = "all";
  searchQuery.value = keyword;
  const first = filteredFaqEntries.value[0];
  openFaqId.value = first?.id ?? "";
}

function clearSearch() {
  searchQuery.value = "";
  const first = filteredFaqEntries.value[0];
  openFaqId.value = first?.id ?? "";
}

function submitFeedback(entryId: string, vote: "helpful" | "need-more") {
  feedbackMap.value = {
    ...feedbackMap.value,
    [entryId]: vote
  };
}

onMounted(async () => {
  try {
    const [snapshotRes, pageRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.getWebsitePage("faq")
    ]);
    settings.value = snapshotRes.data.settings;
    faqPage.value = pageRes.data ?? snapshotRes.data.pages.find((p) => p.pageKey === "faq") ?? null;
  } finally {
    openFaqId.value = allFaqEntries.value[0]?.id ?? "";
  }
});
</script>

<template>
  <main class="v3-faq-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Câu hỏi thường gặp' }
      ]"
    />

    <!-- Centered Search Bar + 5 Quick Chips -->
    <section class="faq-hero">
      <div class="v3-container centered">
        <span class="eyebrow">HỎI ĐÁP THƯỜNG GẶP · {{ brand.brandName }}</span>
        <h1>Chúng tôi có thể hỗ trợ gì cho bạn?</h1>
        <p>
          Tìm nhanh câu trả lời về đặt lịch không cần tài khoản, bảng giá, bảo hiểm, xét nghiệm và Sổ khám bệnh điện tử.
        </p>

        <div class="search-wrap">
          <label for="faq-search-input" class="sr-only">Tìm kiếm câu hỏi</label>
          <div class="search-field">
            <Search :size="19" :stroke-width="2" class="search-leading-icon" aria-hidden="true" />
            <input
              id="faq-search-input"
              v-model="searchQuery"
              type="text"
              placeholder="Nhập từ khóa (ví dụ: BHYT, nhịn ăn, đổi lịch, OTP)..."
            />
            <button
              v-if="searchQuery.trim()"
              type="button"
              class="search-clear-btn"
              aria-label="Xóa từ khóa tìm kiếm"
              @click="clearSearch"
            >
              <X :size="16" :stroke-width="2.2" aria-hidden="true" />
            </button>
          </div>
        </div>

        <div class="quick-chip-row" aria-label="Từ khóa gợi ý nhanh">
          <span class="quick-label">Gợi ý nhanh:</span>
          <button
            v-for="keyword in quickKeywords"
            :key="keyword"
            type="button"
            class="quick-chip"
            :class="{ active: searchQuery.trim().toLowerCase() === keyword.toLowerCase() }"
            @click="applyQuickKeyword(keyword)"
          >
            {{ keyword }}
          </button>
        </div>
      </div>
    </section>

    <!-- Mobile 1-row Horizontal Category Strip (<= 860px) -->
    <section class="mobile-cat-strip-wrap" aria-label="Danh mục câu hỏi di động">
      <div class="v3-container">
        <div class="mobile-cat-strip" role="tablist">
          <button
            type="button"
            class="mobile-cat-pill"
            :class="{ active: selectedCategory === 'all' }"
            @click="selectCategory('all')"
          >
            <span>Tất cả</span>
            <small class="num-value">{{ allFaqEntries.length }}</small>
          </button>
          <button
            v-for="cat in categoriesWithCounts"
            :key="cat.id"
            type="button"
            class="mobile-cat-pill"
            :class="{ active: selectedCategory === cat.id }"
            @click="selectCategory(cat.id)"
          >
            <span>{{ cat.label }}</span>
            <small class="num-value">{{ cat.count }}</small>
          </button>
        </div>
      </div>
    </section>

    <!-- 2-Column Layout: 6-category sidebar + accordion -->
    <section class="v3-section">
      <div class="v3-container faq-layout">
        <aside class="faq-sidebar" aria-label="Danh mục câu hỏi">
          <h2 class="num-value">Danh mục ({{ allFaqEntries.length }})</h2>
          <button
            type="button"
            class="cat-btn"
            :class="{ active: selectedCategory === 'all' }"
            @click="selectCategory('all')"
          >
            <span>Tất cả câu hỏi</span>
            <small class="num-value">{{ allFaqEntries.length }}</small>
          </button>
          <button
            v-for="cat in categoriesWithCounts"
            :key="cat.id"
            type="button"
            class="cat-btn"
            :class="{ active: selectedCategory === cat.id }"
            @click="selectCategory(cat.id)"
          >
            <span class="cat-label-wrap">
              <component :is="faqIconMap[cat.icon]" :size="16" :stroke-width="2" aria-hidden="true" />
              <span>{{ cat.label }}</span>
            </span>
            <small class="num-value">{{ cat.count }}</small>
          </button>

          <div class="sidebar-help desktop-only-help">
            <strong>Cần giải đáp trực tiếp?</strong>
            <p>Đội ngũ điều phối viên luôn sẵn sàng hỗ trợ qua hotline <span class="num-value">{{ brand.phone }}</span>.</p>
            <RouterLink :to="contactRoutePath" class="help-link">
              <span>Liên hệ phòng khám</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>
        </aside>

        <div class="faq-content">
          <div v-if="filteredFaqEntries.length === 0" class="empty-faq">
            <h3>Không tìm thấy câu hỏi phù hợp</h3>
            <p>Thử từ khóa khác hoặc gửi câu hỏi trực tiếp cho bộ phận chăm sóc khách hàng.</p>
            <div class="empty-actions">
              <button type="button" class="btn-secondary" @click="clearSearch">Xem tất cả câu hỏi</button>
              <RouterLink :to="contactRoutePath" class="btn-primary">Gửi câu hỏi ngay</RouterLink>
            </div>
          </div>

          <div v-else class="accordion-list">
            <article
              v-for="entry in filteredFaqEntries"
              :key="entry.id"
              class="accordion-item"
              :class="{ open: openFaqId === entry.id }"
            >
              <button
                type="button"
                class="accordion-trigger"
                :aria-expanded="openFaqId === entry.id"
                @click="toggleFaq(entry.id)"
              >
                <span>{{ entry.question }}</span>
                <ChevronDown :size="18" :stroke-width="2" class="faq-chevron" aria-hidden="true" />
              </button>

              <div v-if="openFaqId === entry.id" class="accordion-body">
                <p>{{ entry.answer }}</p>

                <div class="accordion-extras">
                  <RouterLink :to="resolveFaqAction(entry.categoryId).to" class="faq-related-cta">
                    <span>{{ resolveFaqAction(entry.categoryId).label }}</span>
                    <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
                  </RouterLink>

                  <div class="faq-feedback">
                    <template v-if="!feedbackMap[entry.id]">
                      <span>Câu trả lời này có hữu ích không?</span>
                      <div class="feedback-btns">
                        <button
                          type="button"
                          class="fb-btn"
                          @click="submitFeedback(entry.id, 'helpful')"
                        >
                          <ThumbsUp :size="13" :stroke-width="2" aria-hidden="true" />
                          <span>Có</span>
                        </button>
                        <button
                          type="button"
                          class="fb-btn"
                          @click="submitFeedback(entry.id, 'need-more')"
                        >
                          <MessageCircle :size="13" :stroke-width="2" aria-hidden="true" />
                          <span>Cần tư vấn thêm</span>
                        </button>
                      </div>
                    </template>
                    <p
                      v-else-if="feedbackMap[entry.id] === 'helpful'"
                      class="feedback-thanks"
                      role="status"
                    >
                      <CheckCircle2 :size="15" :stroke-width="2" aria-hidden="true" />
                      <span>Cảm ơn phản hồi của bạn!</span>
                    </p>
                    <p v-else class="feedback-more" role="status">
                      <span>Điều phối viên sẵn sàng hỗ trợ thêm tại </span>
                      <RouterLink :to="contactRoutePath">trang Liên hệ</RouterLink>.
                    </p>
                  </div>
                </div>
              </div>
            </article>
          </div>

          <!-- Mobile Help Block (placed below accordion on mobile) -->
          <div class="sidebar-help mobile-only-help">
            <strong>Cần giải đáp trực tiếp?</strong>
            <p>Đội ngũ điều phối viên luôn sẵn sàng hỗ trợ qua hotline <span class="num-value">{{ brand.phone }}</span>.</p>
            <RouterLink :to="contactRoutePath" class="help-link">
              <span>Liên hệ phòng khám</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>

          <div class="faq-cta-card">
            <div>
              <h3>Sẵn sàng đặt lịch khám với bác sĩ?</h3>
              <p>Chọn chuyên khoa và khung giờ phù hợp trong 60 giây — không cần đăng nhập.</p>
            </div>
            <RouterLink :to="bookingRoutePath" class="btn-primary">
              <span>Đặt lịch khám ngay</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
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
.v3-faq-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.cat-label-wrap,
.help-link {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.faq-chevron {
  color: #0D9488;
  flex-shrink: 0;
  transition: transform 180ms ease;
}

.accordion-item.open .faq-chevron {
  transform: rotate(180deg);
}

.v3-container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.v3-section {
  padding: 48px 0 72px;
}

.faq-hero {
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
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 10px;
}

.faq-hero h1 {
  font-size: clamp(28px, 4vw, 42px);
  font-weight: 800;
  line-height: 1.2;
  margin: 0 0 12px;
}

.faq-hero p {
  max-width: 600px;
  margin: 0 0 26px;
  color: #475569;
  font-size: 16px;
  line-height: 1.6;
}

.search-wrap {
  width: min(660px, 100%);
}

.search-field {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 54px;
  padding: 0 14px 0 18px;
  border: 1px solid #CBD5E1;
  border-radius: 14px;
  background: #FFFFFF;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.05);
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-field:focus-within {
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.search-leading-icon {
  color: #64748B;
  flex-shrink: 0;
}

.search-field input {
  flex: 1;
  min-width: 0;
  border: 0;
  background: transparent;
  color: #0F172A;
  font: inherit;
  font-size: 15px;
  outline: 0;
}

.search-clear-btn {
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

.search-clear-btn:hover {
  background: #E2E8F0;
  color: #0F172A;
}

.quick-chip-row {
  margin-top: 16px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: 8px;
}

.quick-label {
  font-size: 13px;
  font-weight: 600;
  color: #64748B;
}

.quick-chip {
  min-height: 36px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.quick-chip:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.quick-chip.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

/* Mobile horizontal category strip */
.mobile-cat-strip-wrap {
  display: none;
  background: #FFFFFF;
  border-bottom: 1px solid #E2E8F0;
  padding: 12px 0;
}

.mobile-cat-strip {
  display: flex;
  align-items: center;
  gap: 8px;
  overflow-x: auto;
  padding-bottom: 2px;
  -webkit-overflow-scrolling: touch;
}

.mobile-cat-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 40px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
}

.mobile-cat-pill small {
  padding: 1px 6px;
  border-radius: 999px;
  background: #E2E8F0;
  color: #334155;
  font-size: 11px;
  font-weight: 700;
}

.mobile-cat-pill.active {
  background: #0D9488;
  border-color: #0D9488;
  color: #FFFFFF;
}

.mobile-cat-pill.active small {
  background: rgba(255, 255, 255, 0.24);
  color: #FFFFFF;
}

.faq-layout {
  display: grid;
  grid-template-columns: 300px minmax(0, 1fr);
  gap: 32px;
  align-items: start;
}

.faq-sidebar {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 20px;
  display: grid;
  gap: 8px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
}

.faq-sidebar h2 {
  margin: 0 0 8px;
  font-size: 13px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: #64748B;
}

.cat-btn {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-height: 42px;
  padding: 8px 12px;
  border: 1px solid transparent;
  border-radius: 10px;
  background: transparent;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  text-align: left;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
}

.cat-btn:hover {
  background: #F8FAFC;
  color: #0F766E;
}

.cat-btn small {
  padding: 2px 8px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
}

.cat-btn.active {
  background: #F0FDFA;
  border-color: #99F6E4;
  color: #0F766E;
}

.cat-btn.active small {
  background: #0D9488;
  color: #FFFFFF;
}

.sidebar-help {
  margin-top: 12px;
  padding: 16px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  display: grid;
  gap: 8px;
}

.sidebar-help strong {
  font-size: 14px;
}

.sidebar-help p {
  margin: 0;
  font-size: 13px;
  line-height: 1.5;
  color: #475569;
}

.sidebar-help a {
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
}

.mobile-only-help {
  display: none;
  margin-top: 0;
  background: #FFFFFF;
}

.faq-content {
  display: grid;
  gap: 24px;
}

.accordion-list {
  display: grid;
  gap: 12px;
}

.accordion-item {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  overflow: hidden;
  transition: border-color 160ms ease, box-shadow 160ms ease;
}

.accordion-item.open {
  border-color: #0D9488;
  box-shadow: 0 10px 24px rgba(13, 148, 136, 0.08);
}

.accordion-trigger {
  width: 100%;
  padding: 19px 22px;
  border: 0;
  background: transparent;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  text-align: left;
  font: inherit;
  font-size: 15.5px;
  font-weight: 700;
  line-height: 1.45;
  color: #0F172A;
  cursor: pointer;
}

.accordion-body {
  padding: 0 22px 20px;
  border-top: 1px solid #F1F5F9;
}

.accordion-body > p {
  margin: 14px 0 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.65;
}

.accordion-extras {
  margin-top: 16px;
  padding-top: 14px;
  border-top: 1px dashed #E2E8F0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.faq-related-cta {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 36px;
  padding: 0 14px;
  border-radius: 10px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.faq-related-cta:hover {
  background: #CCFBF1;
}

.faq-feedback {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  font-size: 12.5px;
  color: #64748B;
}

.feedback-btns {
  display: inline-flex;
  gap: 6px;
}

.fb-btn {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 32px;
  padding: 0 10px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.fb-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.feedback-thanks {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #059669;
  font-weight: 600;
}

.feedback-more {
  margin: 0;
  color: #475569;
}

.feedback-more a {
  color: #0F766E;
  font-weight: 700;
  text-decoration: none;
}

.empty-faq,
.faq-cta-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 28px;
}

.empty-faq {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.empty-faq h3 {
  margin: 0;
  font-size: 18px;
}

.empty-faq p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
}

.empty-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}

.faq-cta-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  box-shadow: 0 6px 18px rgba(15, 23, 42, 0.04);
}

.faq-cta-card h3 {
  margin: 0 0 6px;
  font-size: 18px;
  font-weight: 700;
}

.faq-cta-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 12px;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.btn-primary {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}

@media (max-width: 860px) {
  .faq-hero {
    padding: 36px 0 30px;
  }

  .v3-section {
    padding: 28px 0 56px;
  }

  .mobile-cat-strip-wrap {
    display: block;
  }

  .faq-sidebar {
    display: none;
  }

  .mobile-only-help {
    display: grid;
  }

  .faq-layout {
    grid-template-columns: 1fr;
  }

  .accordion-trigger {
    padding: 16px 18px;
  }

  .accordion-body {
    padding: 0 18px 18px;
  }
}
</style>
