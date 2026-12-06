<script setup lang="ts">
import { ArrowRight, CheckCircle2 } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  blogCategories,
  extractDynamicBlogArticles,
  resolveClinicBrandInfo,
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
            <input
              id="blog-search-input"
              v-model="searchQuery"
              type="search"
              placeholder="Tìm theo triệu chứng, chuyên khoa, bác sĩ..."
            />
          </div>
        </div>

        <div class="category-pills" role="tablist" aria-label="Chuyên mục bài viết">
          <button
            v-for="cat in blogCategories"
            :key="cat"
            type="button"
            class="cat-pill"
            :class="{ active: selectedCategory === cat }"
            :aria-pressed="selectedCategory === cat"
            @click="selectedCategory = cat"
          >
            {{ cat }}
          </button>
        </div>
      </div>
    </section>

    <section class="v3-section">
      <div class="v3-container blog-body">
        <!-- Featured Hero Article Card -->
        <article v-if="featuredArticle" class="featured-card">
          <div class="featured-cover">
            <span class="cover-pill">{{ featuredArticle.category }}</span>
            <div class="cover-metrics">
              <div v-for="metric in featuredArticle.coverMetrics" :key="metric.label" class="cover-metric">
                <strong>{{ metric.value }}</strong>
                <span>{{ metric.label }}</span>
              </div>
            </div>
          </div>

          <div class="featured-content">
            <div class="doctor-badge">
              <span class="doc-avatar" aria-hidden="true">{{ featuredArticle.doctorInitials }}</span>
              <div>
                <strong class="verified-doc">
                  {{ featuredArticle.doctorName }}
                  <CheckCircle2 :size="14" :stroke-width="2.2" aria-hidden="true" />
                </strong>
                <small>{{ featuredArticle.doctorTitle }}</small>
              </div>
            </div>

            <h2>{{ featuredArticle.title }}</h2>
            <p>{{ featuredArticle.excerpt }}</p>

            <div class="featured-meta">
              <span>{{ featuredArticle.publishedAt }} · {{ featuredArticle.readTime }}</span>
              <RouterLink :to="`/blog/${encodeURIComponent(featuredArticle.slug)}`" class="read-more-btn">
                <span>Đọc bài viết</span>
                <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>
          </div>
        </article>

        <!-- Empty State -->
        <div v-if="filteredArticles.length === 0" class="empty-blog">
          <h3>Chưa có bài viết khớp bộ lọc</h3>
          <p>Thử chọn chuyên mục khác hoặc xóa từ khóa tìm kiếm.</p>
          <button type="button" class="cat-pill active" @click="() => { selectedCategory = 'Tất cả'; searchQuery = ''; }">
            Xem tất cả bài viết
          </button>
        </div>

        <!-- 3-Column Article Grid -->
        <div v-if="gridArticles.length > 0" class="articles-grid">
          <article v-for="article in gridArticles" :key="article.slug" class="article-card">
            <div class="card-cover">
              <span class="card-cat">{{ article.category }}</span>
              <span class="card-read">{{ article.readTime }}</span>
            </div>
            <div class="card-body">
              <h3>{{ article.title }}</h3>
              <p>{{ article.excerpt }}</p>
            </div>
            <div class="card-footer">
              <div class="doc-mini">
                <span aria-hidden="true">{{ article.doctorInitials }}</span>
                <div>
                  <strong>{{ article.doctorName }}</strong>
                  <small>{{ article.publishedAt }}</small>
                </div>
              </div>
              <RouterLink :to="`/blog/${encodeURIComponent(article.slug)}`" class="card-link">
                <span>Đọc tiếp</span>
                <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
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
            <p>Đặt lịch khám tại phòng khám hoặc tư vấn từ xa chỉ trong 60 giây.</p>
            <RouterLink :to="bookingRoutePath" class="btn-booking">Đặt lịch khám ngay</RouterLink>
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

.verified-doc {
  display: inline-flex !important;
  align-items: center;
  gap: 5px;
}

.verified-doc svg {
  color: #0D9488;
}

.v3-container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.v3-section {
  padding: 48px 0 72px;
}

.blog-hero {
  padding: 56px 0 32px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-top {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: flex-end;
  gap: 24px;
  margin-bottom: 28px;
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

.eyebrow-mint {
  display: inline-block;
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 800;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.hero-top h1 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(30px, 3.8vw, 42px);
  margin: 0 0 10px;
  max-width: 720px;
}

.hero-top p {
  margin: 0;
  color: #475569;
  max-width: 620px;
  font-size: 16px;
  line-height: 24px;
}

.blog-search {
  width: min(360px, 100%);
}

.blog-search input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  padding: 0 16px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  font: inherit;
  font-size: 14px;
}

.category-pills {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.cat-pill {
  padding: 9px 16px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
}

.cat-pill.active {
  background: #0D7A72;
  border-color: #0D7A72;
  color: #FFFFFF;
}

.blog-body {
  display: grid;
  gap: 36px;
}

.featured-card {
  display: grid;
  grid-template-columns: 1fr 1.15fr;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  overflow: hidden;
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.06);
}

.featured-cover {
  background: linear-gradient(135deg, #0D7A72 0%, #0F172A 100%);
  color: #FFFFFF;
  padding: 32px;
  display: grid;
  align-content: space-between;
  gap: 24px;
}

.cover-pill {
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  color: #FFFFFF;
  font-size: 12.5px;
  font-weight: 700;
}

.cover-metrics {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.cover-metric {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.18);
  border-radius: 12px;
  padding: 12px;
}

.cover-metric strong {
  display: block;
  font-size: 18px;
  color: #5EEAD4;
}

.cover-metric span {
  font-size: 11.5px;
  color: #E2E8F0;
}

.featured-content {
  padding: 32px;
  display: grid;
  align-content: center;
  gap: 16px;
}

.doctor-badge {
  display: inline-flex;
  align-items: center;
  gap: 12px;
}

.doc-avatar {
  width: 40px;
  height: 40px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0D7A72;
  display: grid;
  place-items: center;
  font-weight: 800;
  font-size: 13px;
}

.doctor-badge strong {
  display: block;
  font-size: 14px;
  color: #0F172A;
}

.doctor-badge small {
  color: #64748B;
  font-size: 12.5px;
}

.featured-content h2 {
  margin: 0;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(22px, 2.5vw, 28px);
  line-height: 1.3;
}

.featured-content p {
  margin: 0;
  color: #475569;
  font-size: 15px;
  line-height: 23px;
}

.featured-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-top: 8px;
}

.featured-meta span {
  font-size: 13px;
  color: #64748B;
}

.read-more-btn {
  display: inline-flex;
  align-items: center;
  padding: 10px 18px;
  border-radius: 10px;
  background: #0D7A72;
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
}

.articles-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 22px;
}

.article-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  overflow: hidden;
  display: grid;
  grid-template-rows: auto 1fr auto;
}

.card-cover {
  background: linear-gradient(120deg, #F0FDFA 0%, #E0F2FE 100%);
  padding: 16px 20px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  border-bottom: 1px solid #E2E8F0;
}

.card-cat {
  padding: 4px 10px;
  border-radius: 999px;
  background: #FFFFFF;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 700;
}

.card-read {
  font-size: 12.5px;
  color: #64748B;
  font-weight: 600;
}

.card-body {
  padding: 20px;
  display: grid;
  gap: 10px;
}

.card-body h3 {
  margin: 0;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: 17.5px;
  line-height: 24px;
}

.card-body p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 21px;
}

.card-footer {
  padding: 14px 20px;
  border-top: 1px solid #F1F5F9;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.doc-mini {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.doc-mini > span {
  width: 30px;
  height: 30px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #0F172A;
  font-size: 11px;
  font-weight: 800;
  display: grid;
  place-items: center;
}

.doc-mini strong {
  display: block;
  font-size: 12.5px;
}

.doc-mini small {
  font-size: 11.5px;
  color: #64748B;
}

.card-link {
  color: #0D7A72;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.empty-blog {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 36px;
  text-align: center;
}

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
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  margin: 0 0 10px;
  font-size: 24px;
}

.newsletter-copy p {
  margin: 0 0 18px;
  color: #CBD5E1;
  font-size: 14.5px;
}

.newsletter-form {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.newsletter-form input {
  flex: 1;
  min-width: 220px;
  min-height: 44px;
  padding: 0 14px;
  border-radius: 10px;
  border: 1px solid #334155;
  background: #1E293B;
  color: #FFFFFF;
  font: inherit;
}

.newsletter-form button {
  min-height: 44px;
  padding: 0 20px;
  border: 0;
  border-radius: 10px;
  background: #14B8A6;
  color: #0F172A;
  font: inherit;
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
}

.booking-box p {
  margin: 0;
  font-size: 13.5px;
  color: #CBD5E1;
}

.btn-booking {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  border-radius: 10px;
  background: #0D7A72;
  color: #FFFFFF;
  font-weight: 700;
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
}
</style>
