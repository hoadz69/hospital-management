<script setup lang="ts">
import { ArrowRight, CheckCircle2, Search, X } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import MedicalEditorialArtwork from "../components/MedicalEditorialArtwork.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  blogCategories,
  extractDynamicBlogArticles,
  resolveBlogArtworkVariant,
  resolveClinicBrandInfo,
  resolveDoctorPortraitTone,
  type BlogCategory
} from "../components/publicEditorialV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const settings = ref<WebsiteSettings | null>(null);
const blogPage = ref<WebsitePage | null>(null);
const staffList = ref<StaffMember[]>([]);
const searchQuery = ref("");
const selectedCategory = ref<BlogCategory>("Tất cả");
const newsletterEmail = ref("");
const newsletterStatus = ref("");

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const articles = computed(() => extractDynamicBlogArticles(blogPage.value, staffList.value));

const categoriesWithCounts = computed(() =>
  blogCategories.map((cat) => ({
    label: cat,
    count:
      cat === "Tất cả"
        ? articles.value.length
        : articles.value.filter((item) => item.category === cat).length
  }))
);

const filteredArticles = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return articles.value.filter((article) => {
    const matchCategory = selectedCategory.value === "Tất cả" || article.category === selectedCategory.value;
    if (!matchCategory) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return (
      article.title.toLowerCase().includes(keyword) ||
      article.excerpt.toLowerCase().includes(keyword) ||
      article.doctorName.toLowerCase().includes(keyword) ||
      article.category.toLowerCase().includes(keyword)
    );
  });
});

const featuredArticle = computed(() => {
  if (selectedCategory.value === "Tất cả" && !searchQuery.value.trim()) {
    return filteredArticles.value.find((item) => item.featured) ?? filteredArticles.value[0] ?? null;
  }
  return filteredArticles.value[0] ?? null;
});

const gridArticles = computed(() => {
  const featSlug = featuredArticle.value?.slug;
  return filteredArticles.value.filter((item) => item.slug !== featSlug);
});

function clearSearch() {
  searchQuery.value = "";
}

function submitNewsletter() {
  const email = newsletterEmail.value.trim();
  if (!email) {
    return;
  }
  newsletterStatus.value = `Đã ghi nhận đăng ký bản tin y khoa cho ${email}.`;
  newsletterEmail.value = "";
}

onMounted(async () => {
  try {
    const [snapshotRes, pageRes, staffRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.getWebsitePage("blog"),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    blogPage.value = pageRes.data ?? snapshotRes.data.pages.find((p) => p.pageKey === "blog") ?? null;
    staffList.value = staffRes.items;
  } catch {
    // Fallback to default editorial clinical content
  }
});
</script>

<template>
  <main class="v3-blog-list-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Cẩm nang sức khỏe' }
      ]"
    />

    <!-- Eyebrow + H1 + Search + 7 Category Pills -->
    <section class="blog-hero">
      <div class="v3-container">
        <div class="hero-top">
          <div>
            <span class="eyebrow">CẨM NANG Y KHOA · {{ brand.brandName }}</span>
            <h1>Kiến thức sức khỏe chuẩn y khoa từ đội ngũ bác sĩ</h1>
            <p>
              Bài viết chuyên môn được kiểm duyệt trực tiếp bởi bác sĩ điều trị — giúp bạn chủ động tầm soát và chăm sóc gia đình.
            </p>
          </div>

          <div class="blog-search">
            <label for="blog-search-input" class="sr-only">Tìm bài viết</label>
            <div class="search-field">
              <Search :size="18" :stroke-width="2" class="search-leading-icon" aria-hidden="true" />
              <input
                id="blog-search-input"
                v-model="searchQuery"
                type="text"
                placeholder="Tìm theo triệu chứng, chuyên khoa, bác sĩ..."
              />
              <button
                v-if="searchQuery.trim()"
                type="button"
                class="search-clear-btn"
                aria-label="Xóa từ khóa tìm kiếm"
                @click="clearSearch"
              >
                <X :size="15" :stroke-width="2.2" aria-hidden="true" />
              </button>
            </div>
          </div>
        </div>

        <div class="category-pills" role="tablist" aria-label="Chuyên mục bài viết">
          <button
            v-for="cat in categoriesWithCounts"
            :key="cat.label"
            type="button"
            class="cat-pill"
            :class="{ active: selectedCategory === cat.label }"
            :aria-pressed="selectedCategory === cat.label"
            @click="selectedCategory = cat.label"
          >
            <span>{{ cat.label }}</span>
            <small class="pill-count num-value">{{ cat.count }}</small>
          </button>
        </div>
      </div>
    </section>

    <section class="v3-section">
      <div class="v3-container blog-body">
        <!-- Featured Hero Article Card -->
        <article v-if="featuredArticle" class="featured-card">
          <div class="featured-cover">
            <div class="featured-cover-head">
              <span class="cover-pill">{{ featuredArticle.category }}</span>
              <span class="cover-read-pill num-value">{{ featuredArticle.readTime }}</span>
            </div>

            <div class="featured-artwork-wrap">
              <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(featuredArticle.category)" />
            </div>

            <div class="cover-metrics">
              <div v-for="metric in featuredArticle.coverMetrics" :key="metric.label" class="cover-metric">
                <strong class="num-value">{{ metric.value }}</strong>
                <span>{{ metric.label }}</span>
              </div>
            </div>
          </div>

          <div class="featured-content">
            <div class="doctor-badge">
              <DoctorAvatarPortrait
                :name="featuredArticle.doctorName"
                :tone="resolveDoctorPortraitTone(featuredArticle.category)"
                size="sm"
                verified
              />
              <div class="doctor-badge-text">
                <strong class="verified-doc">
                  <span>{{ featuredArticle.doctorName }}</span>
                  <CheckCircle2 :size="14" :stroke-width="2.2" aria-hidden="true" />
                </strong>
                <small>{{ featuredArticle.doctorTitle }}</small>
              </div>
            </div>

            <h2>{{ featuredArticle.title }}</h2>
            <p>{{ featuredArticle.excerpt }}</p>

            <div class="featured-meta">
              <span class="meta-date num-value">{{ featuredArticle.publishedAt }} · {{ featuredArticle.readTime }}</span>
              <RouterLink :to="`/blog/${encodeURIComponent(featuredArticle.slug)}`" class="read-more-btn">
                <span>Đọc bài viết</span>
                <ArrowRight :size="15" :stroke-width="2.1" aria-hidden="true" />
              </RouterLink>
            </div>
          </div>
        </article>

        <!-- Empty State -->
        <div v-if="filteredArticles.length === 0" class="empty-blog">
          <h3>Chưa có bài viết khớp bộ lọc</h3>
          <p>Thử chọn chuyên mục khác hoặc xóa từ khóa tìm kiếm để xem toàn bộ cẩm nang.</p>
          <button
            type="button"
            class="cat-pill active"
            @click="() => { selectedCategory = 'Tất cả'; searchQuery = ''; }"
          >
            Xem tất cả bài viết
          </button>
        </div>

        <!-- 3-Column Article Grid -->
        <div v-if="gridArticles.length > 0" class="articles-grid">
          <article v-for="article in gridArticles" :key="article.slug" class="article-card">
            <div class="card-thumb">
              <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(article.category)" compact />
              <div class="card-thumb-overlay">
                <span class="card-cat">{{ article.category }}</span>
                <span class="card-read num-value">{{ article.readTime }}</span>
              </div>
            </div>

            <div class="card-body">
              <h3>{{ article.title }}</h3>
              <p>{{ article.excerpt }}</p>
            </div>

            <div class="card-footer">
              <div class="doc-mini">
                <DoctorAvatarPortrait
                  :name="article.doctorName"
                  :tone="resolveDoctorPortraitTone(article.category)"
                  size="sm"
                />
                <div class="doc-mini-text">
                  <strong>{{ article.doctorName }}</strong>
                  <small class="num-value">{{ article.publishedAt }}</small>
                </div>
              </div>
              <RouterLink :to="`/blog/${encodeURIComponent(article.slug)}`" class="card-link">
                <span>Đọc tiếp</span>
                <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
              </RouterLink>
            </div>
          </article>
        </div>

        <!-- Newsletter & Booking CTA -->
        <section class="newsletter-cta">
          <div class="newsletter-copy">
            <span class="eyebrow-mint">BẢN TIN Y KHOA ĐỊNH KỲ</span>
            <h2>Nhận hướng dẫn tầm soát & lịch tư vấn bác sĩ mỗi tuần</h2>
            <p>Không spam — chỉ gồm bài viết kiểm duyệt lâm sàng và lịch mở khám chuyên khoa mới nhất.</p>
            <form class="newsletter-form" @submit.prevent="submitNewsletter">
              <input
                v-model="newsletterEmail"
                type="email"
                placeholder="Nhập email của bạn..."
                required
              />
              <button type="submit">Đăng ký nhận tin</button>
            </form>
            <p v-if="newsletterStatus" class="newsletter-status" role="status">{{ newsletterStatus }}</p>
          </div>

          <div class="booking-box">
            <h3>Cần bác sĩ tư vấn trực tiếp?</h3>
            <p>Đặt lịch khám tại phòng khám hoặc tư vấn từ xa chỉ trong 60 giây không cần tài khoản.</p>
            <RouterLink :to="bookingRoutePath" class="btn-booking">
              <span>Đặt lịch khám ngay</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>
        </section>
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
.v3-blog-list-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.v3-container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.v3-section {
  padding: 48px 0 72px;
}

.blog-hero {
  padding: 52px 0 32px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-top {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: flex-end;
  gap: 24px;
  margin-bottom: 26px;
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

.eyebrow-mint {
  display: inline-block;
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.hero-top h1 {
  font-size: clamp(28px, 3.8vw, 42px);
  font-weight: 800;
  line-height: 1.2;
  margin: 0 0 10px;
  max-width: 720px;
}

.hero-top p {
  margin: 0;
  color: #475569;
  max-width: 620px;
  font-size: 15.5px;
  line-height: 1.6;
}

.blog-search {
  width: min(380px, 100%);
}

.search-field {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 48px;
  padding: 0 12px 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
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
  font-size: 14px;
  outline: 0;
}

.search-clear-btn {
  width: 28px;
  height: 28px;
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

.category-pills {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.cat-pill {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 40px;
  padding: 0 15px;
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.cat-pill:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.cat-pill.active {
  background: #0D9488;
  border-color: #0D9488;
  color: #FFFFFF;
}

.pill-count {
  padding: 2px 7px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
}

.cat-pill.active .pill-count {
  background: rgba(255, 255, 255, 0.22);
  color: #FFFFFF;
}

.blog-body {
  display: grid;
  gap: 36px;
}

/* Featured Card */
.featured-card {
  display: grid;
  grid-template-columns: 1.02fr 1.13fr;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  overflow: hidden;
  box-shadow: 0 14px 34px rgba(15, 23, 42, 0.06);
}

.featured-cover {
  background: linear-gradient(145deg, #0F172A 0%, #115E59 100%);
  color: #FFFFFF;
  padding: 24px;
  display: grid;
  gap: 18px;
  align-content: space-between;
}

.featured-cover-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.cover-pill {
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  color: #FFFFFF;
  font-size: 12px;
  font-weight: 700;
}

.cover-read-pill {
  font-size: 12px;
  font-weight: 600;
  color: #CCFBF1;
}

.featured-artwork-wrap {
  height: 184px;
  border-radius: 14px;
  overflow: hidden;
  border: 1px solid rgba(255, 255, 255, 0.14);
}

.cover-metrics {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

.cover-metric {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.16);
  border-radius: 12px;
  padding: 12px;
  min-width: 0;
}

.cover-metric strong {
  display: block;
  font-size: 17px;
  font-weight: 800;
  color: #5EEAD4;
}

.cover-metric span {
  display: block;
  margin-top: 3px;
  font-size: 11.5px;
  line-height: 1.4;
  color: #E2E8F0;
}

.featured-content {
  padding: 32px;
  display: grid;
  align-content: center;
  gap: 16px;
}

.doctor-badge {
  display: flex;
  align-items: center;
  gap: 14px;
}

.doctor-badge-text {
  display: grid;
  gap: 3px;
  min-width: 0;
}

.verified-doc {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-size: 14.5px;
  font-weight: 700;
  color: #0F172A;
}

.verified-doc svg {
  color: #0D9488;
  flex-shrink: 0;
}

.doctor-badge small {
  color: #64748B;
  font-size: 12.5px;
  line-height: 1.4;
}

.featured-content h2 {
  margin: 0;
  font-size: clamp(22px, 2.4vw, 28px);
  font-weight: 800;
  line-height: 1.3;
}

.featured-content p {
  margin: 0;
  color: #475569;
  font-size: 15px;
  line-height: 1.65;
}

.featured-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

/* Scope riêng cho meta date để tuyệt đối không đè màu nút CTA */
.featured-meta > span {
  font-size: 13px;
  color: #64748B;
  font-weight: 600;
}

.read-more-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 44px;
  padding: 0 20px;
  border-radius: 12px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.25);
  transition: transform 150ms ease, box-shadow 150ms ease;
}

.read-more-btn,
.read-more-btn span,
.read-more-btn svg {
  color: #FFFFFF;
}

.read-more-btn:hover {
  transform: translateY(-1px);
  box-shadow: 0 10px 22px rgba(15, 118, 110, 0.32);
}

/* 3-Column Article Grid */
.articles-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 22px;
}

.article-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  overflow: hidden;
  display: grid;
  grid-template-rows: auto 1fr auto;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
  transition: transform 180ms ease, border-color 180ms ease, box-shadow 180ms ease;
}

.article-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 14px 28px rgba(13, 148, 136, 0.09);
}

.card-thumb {
  position: relative;
  height: 148px;
  width: 100%;
  border-bottom: 1px solid #E2E8F0;
  overflow: hidden;
}

.card-thumb-overlay {
  position: absolute;
  inset: 12px 14px auto 14px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.card-cat {
  padding: 4px 10px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.94);
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.1);
}

.card-read {
  padding: 4px 9px;
  border-radius: 999px;
  background: rgba(15, 23, 42, 0.72);
  color: #FFFFFF;
  font-size: 11.5px;
  font-weight: 600;
}

.card-body {
  padding: 20px;
  display: grid;
  align-content: start;
  gap: 10px;
}

.card-body h3 {
  margin: 0;
  font-size: 17px;
  font-weight: 700;
  line-height: 1.4;
}

.card-body p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.55;
}

.card-footer {
  padding: 14px 20px;
  border-top: 1px solid #F1F5F9;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.doc-mini {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.doc-mini-text {
  min-width: 0;
}

.doc-mini strong {
  display: block;
  font-size: 12.5px;
  font-weight: 700;
  color: #0F172A;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.doc-mini small {
  display: block;
  font-size: 11.5px;
  color: #64748B;
}

.card-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  flex-shrink: 0;
}

.card-link:hover {
  color: #0D9488;
}

.empty-blog {
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 18px;
  padding: 40px 24px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.empty-blog h3 {
  margin: 0;
  font-size: 18px;
}

.empty-blog p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
}

/* Newsletter & Booking CTA */
.newsletter-cta {
  background: #0F172A;
  color: #FFFFFF;
  border-radius: 20px;
  padding: 36px;
  display: grid;
  grid-template-columns: 1.3fr 0.7fr;
  gap: 32px;
  align-items: center;
}

.newsletter-copy h2 {
  margin: 0 0 10px;
  font-size: 24px;
  font-weight: 700;
  line-height: 1.3;
}

.newsletter-copy p {
  margin: 0 0 18px;
  color: #CBD5E1;
  font-size: 14.5px;
  line-height: 1.6;
}

.newsletter-form {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.newsletter-form input {
  flex: 1;
  min-width: 220px;
  min-height: 46px;
  padding: 0 14px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14.5px;
}

.newsletter-form input:focus {
  outline: 0;
  border-color: #14B8A6;
  box-shadow: 0 0 0 3px rgba(20, 184, 166, 0.28);
}

.newsletter-form button {
  min-height: 46px;
  padding: 0 20px;
  border: 0;
  border-radius: 12px;
  background: #14B8A6;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
  font-weight: 800;
  cursor: pointer;
}

.newsletter-status {
  margin-top: 10px !important;
  color: #5EEAD4 !important;
  font-weight: 600;
}

.booking-box {
  background: #1E293B;
  border: 1px solid #334155;
  border-radius: 16px;
  padding: 24px;
  display: grid;
  gap: 10px;
}

.booking-box h3 {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
}

.booking-box p {
  margin: 0;
  font-size: 13.5px;
  color: #CBD5E1;
  line-height: 1.55;
}

.btn-booking {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 46px;
  border-radius: 12px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-weight: 700;
  font-size: 14px;
  text-decoration: none;
  margin-top: 6px;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}

@media (max-width: 960px) {
  .featured-card,
  .articles-grid,
  .newsletter-cta {
    grid-template-columns: 1fr;
  }

  .featured-content,
  .newsletter-cta {
    padding: 24px;
  }
}

@media (max-width: 640px) {
  .blog-hero {
    padding: 34px 0 26px;
  }

  .v3-section {
    padding: 36px 0 56px;
  }

  .cover-metrics {
    grid-template-columns: 1fr;
  }

  .cover-metric {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
  }

  .cover-metric span {
    margin-top: 0;
    text-align: right;
  }

  .newsletter-form input,
  .newsletter-form button {
    width: 100%;
    min-width: 0;
  }
}
</style>
