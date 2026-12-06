<script setup lang="ts">
import {
  ArrowRight,
  BookHeart,
  Calendar,
  ChevronDown,
  CreditCard,
  FileText,
  ShieldCheck,
  Stethoscope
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
import { bookingRoutePath, contactRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const faqIconMap: Record<FaqCategoryIconKey, Component> = {
  calendar: Calendar,
  "credit-card": CreditCard,
  stethoscope: Stethoscope,
  "book-heart": BookHeart,
  "file-text": FileText,
  shield: ShieldCheck
};

const settings = ref<WebsiteSettings | null>(null);
const faqPage = ref<WebsitePage | null>(null);
const searchQuery = ref("");
const selectedCategory = ref<string>("all");
const openFaqId = ref<string>("");

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const allFaqEntries = computed(() => extractDynamicFaqEntries(faqPage.value));

const categoriesWithCounts = computed(() => {
  const entries = allFaqEntries.value;
  return defaultFaqCategories.map((cat) => ({
    ...cat,
    count: entries.filter((item) => item.categoryId === cat.id).length
  }));
});

const filteredFaqEntries = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return allFaqEntries.value.filter((entry) => {
    const matchCategory = selectedCategory.value === "all" || entry.categoryId === selectedCategory.value;
    if (!matchCategory) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return (
      entry.question.toLowerCase().includes(keyword) ||
      entry.answer.toLowerCase().includes(keyword)
    );
  });
});

function toggleFaq(id: string) {
  openFaqId.value = openFaqId.value === id ? "" : id;
}

function selectCategory(categoryId: string) {
  selectedCategory.value = categoryId;
  const first = filteredFaqEntries.value[0];
  openFaqId.value = first?.id ?? "";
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

    <!-- Centered Search Bar -->
    <section class="faq-hero">
      <div class="v3-container centered">
        <span class="eyebrow">HỎI ĐÁP THƯỜNG GẶP · {{ brand.brandName }}</span>
        <h1>Chúng tôi có thể hỗ trợ gì cho bạn?</h1>
        <p>Tìm nhanh câu trả lời về đặt lịch không cần tài khoản, bảng giá, bảo hiểm, xét nghiệm và Sổ khám bệnh điện tử.</p>

        <div class="search-wrap">
          <label for="faq-search-input" class="sr-only">Tìm kiếm câu hỏi</label>
          <input
            id="faq-search-input"
            v-model="searchQuery"
            type="search"
            placeholder="Nhập từ khóa (ví dụ: BHYT, nhịn ăn, đổi lịch, OTP)..."
          />
        </div>
      </div>
    </section>

    <!-- 2-Column Layout: 6-category sidebar + accordion -->
    <section class="v3-section">
      <div class="v3-container faq-layout">
        <aside class="faq-sidebar" aria-label="Danh mục câu hỏi">
          <h2>Danh mục ({{ allFaqEntries.length }})</h2>
          <button
            type="button"
            class="cat-btn"
            :class="{ active: selectedCategory === 'all' }"
            @click="selectCategory('all')"
          >
            <span>Tất cả câu hỏi</span>
            <small>{{ allFaqEntries.length }}</small>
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
            <small>{{ cat.count }}</small>
          </button>

          <div class="sidebar-help">
            <strong>Cần giải đáp trực tiếp?</strong>
            <p>Đội ngũ điều phối viên luôn sẵn sàng hỗ trợ qua hotline {{ brand.phone }}.</p>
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
            <RouterLink :to="contactRoutePath" class="btn-primary">Gửi câu hỏi ngay</RouterLink>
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
              </div>
            </article>
          </div>

          <div class="faq-cta-card">
            <div>
              <h3>Sẵn sàng đặt lịch khám với bác sĩ?</h3>
              <p>Chọn chuyên khoa và khung giờ phù hợp ngay hôm nay.</p>
            </div>
            <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch khám</RouterLink>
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
  padding: 56px 0 72px;
}

.faq-hero {
  padding: 64px 0 48px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  border-bottom: 1px solid #E2E8F0;
}

.centered {
  text-align: center;
  display: grid;
  justify-items: center;
}

.eyebrow {
  color: #0D7A72;
  font-size: 12px;
  font-weight: 800;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 10px;
}

.faq-hero h1 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(30px, 4vw, 42px);
  margin: 0 0 12px;
}

.faq-hero p {
  max-width: 580px;
  margin: 0 0 28px;
  color: #475569;
  font-size: 16px;
  line-height: 24px;
}

.search-wrap {
  width: min(640px, 100%);
}

.search-wrap input {
  width: 100%;
  box-sizing: border-box;
  min-height: 52px;
  padding: 0 20px;
  border: 1px solid #CBD5E1;
  border-radius: 14px;
  background: #FFFFFF;
  font: inherit;
  font-size: 15px;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.05);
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
  border-radius: 16px;
  padding: 20px;
  display: grid;
  gap: 8px;
}

.faq-sidebar h2 {
  margin: 0 0 8px;
  font-size: 14px;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  color: #64748B;
}

.cat-btn {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 10px 12px;
  border: 1px solid transparent;
  border-radius: 10px;
  background: transparent;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  text-align: left;
  cursor: pointer;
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
  color: #0D7A72;
}

.cat-btn.active small {
  background: #0D7A72;
  color: #FFFFFF;
}

.sidebar-help {
  margin-top: 12px;
  padding: 16px;
  border-radius: 12px;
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
  line-height: 19px;
  color: #475569;
}

.sidebar-help a {
  color: #0D7A72;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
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
  border-radius: 14px;
  overflow: hidden;
}

.accordion-item.open {
  border-color: #0D7A72;
  box-shadow: 0 8px 24px rgba(13, 122, 114, 0.08);
}

.accordion-trigger {
  width: 100%;
  padding: 20px 22px;
  border: 0;
  background: transparent;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  text-align: left;
  font: inherit;
  font-size: 16px;
  font-weight: 700;
  color: #0F172A;
  cursor: pointer;
}

.accordion-trigger strong {
  color: #0D7A72;
  font-size: 20px;
}

.accordion-body {
  padding: 0 22px 20px;
  border-top: 1px solid #F1F5F9;
}

.accordion-body p {
  margin: 14px 0 0;
  color: #475569;
  font-size: 15px;
  line-height: 24px;
}

.empty-faq,
.faq-cta-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 28px;
}

.faq-cta-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.faq-cta-card h3 {
  margin: 0 0 6px;
  font-size: 18px;
}

.faq-cta-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
}

.btn-primary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  padding: 0 20px;
  border-radius: 12px;
  background: #0D7A72;
  color: #FFFFFF;
  font-weight: 700;
  text-decoration: none;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}

@media (max-width: 860px) {
  .faq-layout {
    grid-template-columns: 1fr;
  }
}
</style>
