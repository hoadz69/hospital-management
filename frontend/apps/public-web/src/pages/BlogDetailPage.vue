<script setup lang="ts">
import { ArrowRight, CheckCircle2 } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  extractDynamicBlogArticles,
  resolveClinicBrandInfo
} from "../components/publicEditorialV3Model";
import { blogListRoutePath, bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const blogPage = ref<WebsitePage | null>(null);
const staffList = ref<StaffMember[]>([]);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const allArticles = computed(() => extractDynamicBlogArticles(blogPage.value, staffList.value));

const slugParam = computed(() => String(route.params.slug ?? "").trim());

const article = computed(
  () =>
    allArticles.value.find((item) => item.slug === slugParam.value)
    ?? allArticles.value[0]
);

const relatedArticles = computed(() =>
  allArticles.value
    .filter((item) => item.slug !== article.value?.slug)
    .slice(0, 3)
);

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
    // Default editorial fallback already hydrated
  }
});
</script>

<template>
  <main class="v3-blog-detail-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="blogListRoutePath"
      back-label="Quay lại Cẩm nang sức khỏe"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Cẩm nang sức khỏe', to: blogListRoutePath },
        { label: article?.category ?? 'Bài viết chuyên môn' }
      ]"
    />

    <article v-if="article" class="article-shell">
      <div class="v3-container">
        <div class="article-top-bar">
          <span class="reviewed-pill">
            <CheckCircle2 :size="15" :stroke-width="2.2" aria-hidden="true" />
            Đã kiểm duyệt chuyên môn bởi bác sĩ
          </span>
        </div>

        <header class="article-header">
          <h1>{{ article.title }}</h1>
          <p class="article-lead">{{ article.excerpt }}</p>

          <!-- Verified Doctor Author Card -->
          <div class="author-card">
            <div class="author-avatar" aria-hidden="true">{{ article.doctorInitials }}</div>
            <div class="author-meta">
              <strong>{{ article.doctorName }} · Bác sĩ xác thực</strong>
              <span>{{ article.doctorTitle }} · Đăng ngày {{ article.publishedAt }} · {{ article.readTime }}</span>
            </div>
          </div>
        </header>

        <!-- Clinical Cover Visual with 3 Metric Cards -->
        <section class="clinical-cover-visual" aria-label="Chỉ số tham chiếu lâm sàng">
          <div class="cover-headline">
            <span>{{ article.category }}</span>
            <strong>Tóm tắt chỉ số mục tiêu theo khuyến nghị bác sĩ</strong>
          </div>
          <div class="cover-metric-grid">
            <article v-for="metric in article.coverMetrics" :key="metric.label" class="metric-card">
              <strong>{{ metric.value }}</strong>
              <span>{{ metric.label }}</span>
            </article>
          </div>
        </section>

        <!-- 2-Column Body -->
        <div class="detail-layout">
          <div class="detail-main">
            <!-- Key Takeaways Callout (#F0FDFA) -->
            <section class="key-takeaways" aria-labelledby="takeaways-title">
              <h2 id="takeaways-title">Điểm cốt lõi cần nhớ</h2>
              <ul>
                <li v-for="point in article.keyTakeaways" :key="point">{{ point }}</li>
              </ul>
            </section>

            <!-- Structured Article Sections -->
            <section
              v-for="sec in article.sections"
              :id="sec.id"
              :key="sec.id"
              class="article-section"
            >
              <h2>{{ sec.heading }}</h2>
              <p v-for="(paragraph, idx) in sec.paragraphs" :key="idx">{{ paragraph }}</p>
            </section>

            <!-- Clinical Quote (#F1F5F9) -->
            <blockquote class="clinical-quote">
              <p>“{{ article.clinicalQuote.text }}”</p>
              <footer>— {{ article.clinicalQuote.attribution }}</footer>
            </blockquote>
          </div>

          <!-- Sticky Sidebar: TOC + Booking Card -->
          <aside class="detail-sidebar">
            <div class="sticky-box">
              <nav class="toc-card" aria-label="Mục lục bài viết">
                <h3>Nội dung bài viết</h3>
                <a
                  v-for="sec in article.sections"
                  :key="sec.id"
                  :href="`#${sec.id}`"
                >
                  {{ sec.heading }}
                </a>
              </nav>

              <div class="sidebar-booking-card">
                <span class="sb-badge">Đặt lịch chuyên khoa</span>
                <h3>Khám trực tiếp cùng {{ article.doctorName }}</h3>
                <p>Nhận tư vấn phác đồ cá thể hóa và xét nghiệm chuẩn hóa ngay tại phòng khám.</p>
                <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch khám ngay</RouterLink>
              </div>
            </div>
          </aside>
        </div>

        <!-- Related Articles -->
        <section v-if="relatedArticles.length > 0" class="related-section" aria-labelledby="related-title">
          <div class="related-head">
            <h2 id="related-title">Bài viết chuyên môn liên quan</h2>
            <RouterLink :to="blogListRoutePath" class="inline-arrow">
              <span>Xem tất cả</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>

          <div class="related-grid">
            <article v-for="rel in relatedArticles" :key="rel.slug" class="related-card">
              <span class="rel-cat">{{ rel.category }}</span>
              <h3>{{ rel.title }}</h3>
              <p>{{ rel.excerpt }}</p>
              <RouterLink :to="`/blog/${encodeURIComponent(rel.slug)}`">Đọc bài viết →</RouterLink>
            </article>
          </div>
        </section>

        <!-- Bottom Booking CTA Banner -->
        <section class="bottom-cta">
          <div>
            <h2>Chủ động bảo vệ sức khỏe ngay hôm nay</h2>
            <p>Đặt lịch khám nhanh chóng không cần đăng nhập — chọn bác sĩ, chọn giờ khám và theo dõi kết quả trên Sổ khám bệnh.</p>
          </div>
          <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch khám</RouterLink>
        </section>
      </div>
    </article>

    <PublicSiteFooter
      :brand-name="brand.brandName"
      :phone="brand.phone"
      :email="brand.email"
      :address="brand.address"
    />
  </main>
</template>

<style scoped>
.v3-blog-detail-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.inline-arrow {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.v3-container {
  width: min(1160px, calc(100% - 32px));
  margin: 0 auto;
}

.article-shell {
  padding: 36px 0 72px;
}

.article-top-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 24px;
}

.breadcrumb {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  font-size: 13.5px;
  color: #64748B;
}

.breadcrumb a {
  color: #0D7A72;
  text-decoration: none;
  font-weight: 600;
}

.reviewed-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 14px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.article-header {
  max-width: 860px;
  margin-bottom: 32px;
}

.article-header h1 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(28px, 3.8vw, 42px);
  line-height: 1.2;
  margin: 0 0 14px;
}

.article-lead {
  margin: 0 0 24px;
  color: #475569;
  font-size: 17px;
  line-height: 27px;
}

.author-card {
  display: inline-flex;
  align-items: center;
  gap: 14px;
  padding: 12px 18px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
}

.author-avatar {
  width: 44px;
  height: 44px;
  border-radius: 999px;
  background: #0D7A72;
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-weight: 800;
}

.author-meta strong {
  display: block;
  font-size: 14.5px;
}

.author-meta span {
  font-size: 13px;
  color: #64748B;
}

.clinical-cover-visual {
  background: linear-gradient(135deg, #0D7A72 0%, #0F172A 100%);
  color: #FFFFFF;
  border-radius: 20px;
  padding: 32px;
  margin-bottom: 40px;
  display: grid;
  gap: 24px;
}

.cover-headline span {
  display: inline-block;
  padding: 4px 10px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  font-size: 12px;
  font-weight: 700;
  margin-bottom: 8px;
}

.cover-headline strong {
  display: block;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: 22px;
}

.cover-metric-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.metric-card {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 14px;
  padding: 18px;
}

.metric-card strong {
  display: block;
  font-size: 24px;
  color: #5EEAD4;
  margin-bottom: 4px;
}

.metric-card span {
  font-size: 13px;
  color: #E2E8F0;
}

.detail-layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 320px;
  gap: 36px;
  align-items: start;
}

.detail-main {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 32px;
  display: grid;
  gap: 28px;
}

.key-takeaways {
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  border-radius: 14px;
  padding: 22px 24px;
}

.key-takeaways h2 {
  margin: 0 0 12px;
  font-size: 17px;
  color: #0D7A72;
}

.key-takeaways ul {
  margin: 0;
  padding-left: 20px;
  display: grid;
  gap: 8px;
  color: #0F172A;
  font-size: 14.5px;
  line-height: 22px;
}

.article-section h2 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  margin: 0 0 12px;
  font-size: 22px;
}

.article-section p {
  margin: 0 0 12px;
  color: #334155;
  font-size: 15.5px;
  line-height: 26px;
}

.clinical-quote {
  margin: 0;
  padding: 22px 24px;
  background: #F1F5F9;
  border-left: 4px solid #0D7A72;
  border-radius: 12px;
}

.clinical-quote p {
  margin: 0 0 10px;
  font-size: 16px;
  font-style: italic;
  line-height: 26px;
  color: #0F172A;
}

.clinical-quote footer {
  font-size: 13.5px;
  font-weight: 700;
  color: #0D7A72;
}

.sticky-box {
  position: sticky;
  top: 96px;
  display: grid;
  gap: 20px;
}

.toc-card,
.sidebar-booking-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px;
  display: grid;
  gap: 10px;
}

.toc-card h3 {
  margin: 0 0 4px;
  font-size: 14px;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  color: #64748B;
}

.toc-card a {
  color: #334155;
  font-size: 14px;
  font-weight: 600;
  text-decoration: none;
}

.toc-card a:hover {
  color: #0D7A72;
}

.sb-badge {
  width: fit-content;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D7A72;
  font-size: 11.5px;
  font-weight: 700;
}

.sidebar-booking-card h3 {
  margin: 0;
  font-size: 18px;
}

.sidebar-booking-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 20px;
}

.btn-primary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  padding: 0 18px;
  border-radius: 12px;
  background: #0D7A72;
  color: #FFFFFF;
  font-weight: 700;
  text-decoration: none;
}

.related-section {
  margin-top: 56px;
}

.related-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}

.related-head h2 {
  margin: 0;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: 24px;
}

.related-head a {
  color: #0D7A72;
  font-weight: 700;
  text-decoration: none;
}

.related-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.related-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 22px;
  display: grid;
  gap: 10px;
  align-content: start;
}

.rel-cat {
  width: fit-content;
  padding: 3px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 700;
}

.related-card h3 {
  margin: 0;
  font-size: 16.5px;
  line-height: 23px;
}

.related-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 20px;
}

.related-card a {
  color: #0D7A72;
  font-weight: 700;
  font-size: 13.5px;
  text-decoration: none;
}

.bottom-cta {
  margin-top: 48px;
  background: #0F172A;
  color: #FFFFFF;
  border-radius: 20px;
  padding: 32px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
}

.bottom-cta h2 {
  margin: 0 0 6px;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.bottom-cta p {
  margin: 0;
  color: #CBD5E1;
}

@media (max-width: 920px) {
  .detail-layout,
  .cover-metric-grid,
  .related-grid {
    grid-template-columns: 1fr;
  }
}
</style>
