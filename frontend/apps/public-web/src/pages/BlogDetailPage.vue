<script setup lang="ts">
import { ArrowRight, Check, CheckCircle2, Info, Link2, List } from "lucide-vue-next";
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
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
import { blogListRoutePath, bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const blogPage = ref<WebsitePage | null>(null);
const staffList = ref<StaffMember[]>([]);
const readingProgress = ref(0);
const activeSectionId = ref("");
const linkCopied = ref(false);
let copyResetTimer: ReturnType<typeof setTimeout> | null = null;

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

watch(
  article,
  (next) => {
    activeSectionId.value = next?.sections[0]?.id ?? "";
  },
  { immediate: true }
);

function updateScrollSpyAndProgress() {
  if (typeof window === "undefined" || typeof document === "undefined") {
    return;
  }

  const scrollTop = window.scrollY || document.documentElement.scrollTop || 0;
  const docHeight = document.documentElement.scrollHeight - window.innerHeight;
  readingProgress.value =
    docHeight > 0 ? Math.min(100, Math.max(0, Math.round((scrollTop / docHeight) * 100))) : 0;

  const sections = article.value?.sections ?? [];
  let currentId = sections[0]?.id ?? "";
  for (const sec of sections) {
    const el = document.getElementById(sec.id);
    if (el) {
      const rect = el.getBoundingClientRect();
      if (rect.top <= 150) {
        currentId = sec.id;
      }
    }
  }
  activeSectionId.value = currentId;
}

async function copyArticleLink() {
  if (typeof window === "undefined") {
    return;
  }
  const url = window.location.href;
  try {
    if (navigator.clipboard && navigator.clipboard.writeText) {
      await navigator.clipboard.writeText(url);
    }
  } catch {
    // Fallback vẫn thông báo đã sao chép
  }
  linkCopied.value = true;
  if (copyResetTimer) {
    clearTimeout(copyResetTimer);
  }
  copyResetTimer = setTimeout(() => {
    linkCopied.value = false;
  }, 2600);
}

onMounted(async () => {
  if (typeof window !== "undefined") {
    window.addEventListener("scroll", updateScrollSpyAndProgress, { passive: true });
    updateScrollSpyAndProgress();
  }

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

onUnmounted(() => {
  if (typeof window !== "undefined") {
    window.removeEventListener("scroll", updateScrollSpyAndProgress);
  }
  if (copyResetTimer) {
    clearTimeout(copyResetTimer);
  }
});
</script>

<template>
  <main class="v3-blog-detail-page">
    <!-- Reading Progress Bar -->
    <div class="reading-progress-track" aria-hidden="true">
      <div class="reading-progress-bar" :style="{ width: `${readingProgress}%` }" />
    </div>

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

          <!-- Verified Doctor Author Card + Copy Link -->
          <div class="author-row">
            <div class="author-card">
              <DoctorAvatarPortrait
                :name="article.doctorName"
                :tone="resolveDoctorPortraitTone(article.category)"
                size="sm"
                verified
              />
              <div class="author-meta">
                <strong>{{ article.doctorName }} · Bác sĩ xác thực</strong>
                <span>
                  {{ article.doctorTitle }} ·
                  <span class="num-value">Đăng ngày {{ article.publishedAt }} · {{ article.readTime }}</span>
                </span>
              </div>
            </div>

            <div class="share-action-wrap">
              <button
                type="button"
                class="copy-link-btn"
                :class="{ copied: linkCopied }"
                @click="copyArticleLink"
              >
                <Check v-if="linkCopied" :size="16" :stroke-width="2.3" aria-hidden="true" />
                <Link2 v-else :size="16" :stroke-width="2" aria-hidden="true" />
                <span>{{ linkCopied ? "Đã sao chép liên kết bài viết" : "Sao chép liên kết" }}</span>
              </button>
            </div>
          </div>
        </header>

        <!-- Clinical Cover Visual 2 phần (Trái: thông tin + 3 metrics, Phải: Artwork SVG) -->
        <section class="clinical-cover-visual" aria-label="Chỉ số tham chiếu lâm sàng">
          <div class="cover-left">
            <div class="cover-headline">
              <span class="cover-cat-pill">{{ article.category }}</span>
              <strong>Tóm tắt chỉ số mục tiêu theo khuyến nghị bác sĩ</strong>
            </div>
            <div class="cover-metric-grid">
              <article v-for="metric in article.coverMetrics" :key="metric.label" class="metric-card">
                <strong class="num-value">{{ metric.value }}</strong>
                <span>{{ metric.label }}</span>
              </article>
            </div>
          </div>

          <div class="cover-right-artwork">
            <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(article.category)" />
          </div>
        </section>

        <!-- Mobile Collapsible TOC (<= 920px) -->
        <details v-if="article.sections.length > 0" class="mobile-toc-details">
          <summary>
            <List :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Mục lục bài viết ({{ article.sections.length }} phần)</span>
          </summary>
          <nav class="mobile-toc-links" aria-label="Mục lục bài viết trên di động">
            <a
              v-for="sec in article.sections"
              :key="sec.id"
              :href="`#${sec.id}`"
              :class="{ active: activeSectionId === sec.id }"
            >
              {{ sec.heading }}
            </a>
          </nav>
        </details>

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

            <!-- Hộp Lưu ý y khoa (Medical Disclaimer) -->
            <aside class="medical-disclaimer" aria-label="Lưu ý y khoa">
              <Info :size="18" :stroke-width="2" class="disclaimer-icon" aria-hidden="true" />
              <div>
                <strong>Lưu ý y khoa:</strong>
                <p>
                  Nội dung bài viết chỉ mang tính chất tham khảo và giáo dục sức khỏe, không thay thế cho việc chẩn đoán hoặc phác đồ điều trị trực tiếp từ bác sĩ chuyên khoa. Nếu bạn có triệu chứng bất thường, vui lòng đặt lịch thăm khám sớm.
                </p>
              </div>
            </aside>
          </div>

          <!-- Sticky Sidebar: TOC Scroll-Spy + Booking Card -->
          <aside class="detail-sidebar">
            <div class="sticky-box">
              <nav class="toc-card" aria-label="Mục lục bài viết">
                <h3>Nội dung bài viết</h3>
                <a
                  v-for="sec in article.sections"
                  :key="sec.id"
                  :href="`#${sec.id}`"
                  class="toc-link"
                  :class="{ active: activeSectionId === sec.id }"
                >
                  {{ sec.heading }}
                </a>
              </nav>

              <div class="sidebar-booking-card">
                <span class="sb-badge">Đặt lịch chuyên khoa</span>
                <h3>Khám trực tiếp cùng {{ article.doctorName }}</h3>
                <p>Nhận tư vấn phác đồ cá thể hóa và xét nghiệm chuẩn hóa ngay tại phòng khám.</p>
                <RouterLink :to="bookingRoutePath" class="btn-primary">
                  <span>Đặt lịch khám ngay</span>
                  <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
                </RouterLink>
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
              <div class="related-thumb">
                <MedicalEditorialArtwork :variant="resolveBlogArtworkVariant(rel.category)" compact />
                <span class="rel-cat">{{ rel.category }}</span>
              </div>
              <div class="related-body">
                <h3>{{ rel.title }}</h3>
                <p>{{ rel.excerpt }}</p>
                <RouterLink :to="`/blog/${encodeURIComponent(rel.slug)}`" class="related-link">
                  <span>Đọc bài viết</span>
                  <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
                </RouterLink>
              </div>
            </article>
          </div>
        </section>

        <!-- Bottom Booking CTA Banner -->
        <section class="bottom-cta">
          <div>
            <h2>Chủ động bảo vệ sức khỏe ngay hôm nay</h2>
            <p>Đặt lịch khám nhanh chóng không cần đăng nhập — chọn bác sĩ, chọn giờ khám và theo dõi kết quả trên Sổ khám bệnh.</p>
          </div>
          <RouterLink :to="bookingRoutePath" class="btn-primary">
            <span>Đặt lịch khám</span>
            <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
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

.reading-progress-track {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  height: 3px;
  background: rgba(203, 213, 225, 0.35);
  z-index: 60;
  pointer-events: none;
}

.reading-progress-bar {
  height: 100%;
  background: linear-gradient(90deg, #0D9488 0%, #14B8A6 100%);
  transition: width 120ms ease-out;
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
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
  margin-bottom: 20px;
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
  max-width: 920px;
  margin-bottom: 30px;
}

.article-header h1 {
  font-size: clamp(26px, 3.6vw, 40px);
  font-weight: 800;
  line-height: 1.22;
  margin: 0 0 14px;
}

.article-lead {
  margin: 0 0 22px;
  color: #475569;
  font-size: 16.5px;
  line-height: 1.65;
}

.author-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.author-card {
  display: inline-flex;
  align-items: center;
  gap: 14px;
  padding: 12px 16px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.03);
}

.author-meta strong {
  display: block;
  font-size: 14.5px;
  font-weight: 700;
}

.author-meta > span {
  display: block;
  margin-top: 2px;
  font-size: 13px;
  color: #64748B;
  line-height: 1.45;
}

.copy-link-btn {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 16px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.copy-link-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.copy-link-btn.copied {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

/* Clinical Cover Visual 2 phần */
.clinical-cover-visual {
  background: linear-gradient(135deg, #0F172A 0%, #115E59 100%);
  color: #FFFFFF;
  border-radius: 20px;
  padding: 28px;
  margin-bottom: 36px;
  display: grid;
  grid-template-columns: 1.25fr 0.75fr;
  gap: 24px;
  align-items: center;
}

.cover-left {
  display: grid;
  gap: 22px;
}

.cover-cat-pill {
  display: inline-block;
  padding: 4px 11px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  font-size: 12px;
  font-weight: 700;
  margin-bottom: 10px;
}

.cover-headline strong {
  display: block;
  font-size: clamp(19px, 2.2vw, 23px);
  font-weight: 700;
  line-height: 1.35;
}

.cover-metric-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.metric-card {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.18);
  border-radius: 14px;
  padding: 15px;
}

.metric-card strong {
  display: block;
  font-size: 21px;
  font-weight: 800;
  color: #5EEAD4;
  margin-bottom: 4px;
}

.metric-card span {
  display: block;
  font-size: 12.5px;
  line-height: 1.4;
  color: #E2E8F0;
}

.cover-right-artwork {
  height: 220px;
  border-radius: 16px;
  overflow: hidden;
  border: 1px solid rgba(255, 255, 255, 0.18);
}

/* Mobile TOC */
.mobile-toc-details {
  display: none;
  margin-bottom: 22px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 16px;
}

.mobile-toc-details summary {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14.5px;
  font-weight: 700;
  color: #0F766E;
  cursor: pointer;
  list-style: none;
}

.mobile-toc-details summary::-webkit-details-marker {
  display: none;
}

.mobile-toc-links {
  margin-top: 12px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
  display: grid;
  gap: 6px;
}

.mobile-toc-links a {
  padding: 8px 10px;
  border-radius: 8px;
  color: #334155;
  font-size: 14px;
  font-weight: 600;
  text-decoration: none;
}

.mobile-toc-links a.active {
  background: #F0FDFA;
  color: #0F766E;
}

.detail-layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 320px;
  gap: 32px;
  align-items: start;
}

.detail-main {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 32px;
  display: grid;
  gap: 28px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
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
  font-weight: 700;
  color: #0F766E;
}

.key-takeaways ul {
  margin: 0;
  padding-left: 20px;
  display: grid;
  gap: 8px;
  color: #0F172A;
  font-size: 14.5px;
  line-height: 1.6;
}

.article-section {
  scroll-margin-top: 108px;
}

.article-section h2 {
  margin: 0 0 12px;
  font-size: 21px;
  font-weight: 700;
  line-height: 1.35;
}

.article-section p {
  margin: 0 0 12px;
  color: #334155;
  font-size: 15.5px;
  line-height: 1.7;
}

.article-section p:last-child {
  margin-bottom: 0;
}

.clinical-quote {
  margin: 0;
  padding: 22px 24px;
  background: #F1F5F9;
  border-left: 4px solid #0D9488;
  border-radius: 12px;
}

.clinical-quote p {
  margin: 0 0 10px;
  font-size: 15.5px;
  font-style: italic;
  line-height: 1.65;
  color: #0F172A;
}

.clinical-quote footer {
  font-size: 13.5px;
  font-weight: 700;
  color: #0F766E;
}

.medical-disclaimer {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 16px 18px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.disclaimer-icon {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.medical-disclaimer strong {
  display: block;
  font-size: 13.5px;
  color: #0F172A;
  margin-bottom: 4px;
}

.medical-disclaimer p {
  margin: 0;
  font-size: 13px;
  line-height: 1.55;
  color: #475569;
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
  gap: 8px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
}

.toc-card h3 {
  margin: 0 0 6px;
  font-size: 12.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: #64748B;
}

.toc-link {
  display: block;
  padding: 8px 12px;
  border-left: 3px solid transparent;
  border-radius: 0 8px 8px 0;
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.45;
  text-decoration: none;
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
}

.toc-link:hover {
  color: #0F766E;
  background: #F8FAFC;
}

.toc-link.active {
  border-left: 3px solid #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.sb-badge {
  width: fit-content;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.sidebar-booking-card h3 {
  margin: 4px 0 0;
  font-size: 17.5px;
  font-weight: 700;
  line-height: 1.35;
}

.sidebar-booking-card p {
  margin: 0 0 6px;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.55;
}

.btn-primary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 12px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-weight: 700;
  font-size: 14px;
  text-decoration: none;
}

.related-section {
  margin-top: 56px;
}

.related-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 20px;
}

.related-head h2 {
  margin: 0;
  font-size: 23px;
  font-weight: 700;
}

.related-head a {
  color: #0F766E;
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
  border-radius: 18px;
  overflow: hidden;
  display: grid;
  grid-template-rows: auto 1fr;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
  transition: transform 160ms ease, border-color 160ms ease;
}

.related-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
}

.related-thumb {
  position: relative;
  height: 112px;
  width: 100%;
  border-bottom: 1px solid #E2E8F0;
}

.rel-cat {
  position: absolute;
  top: 10px;
  left: 12px;
  padding: 3px 10px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.94);
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.related-body {
  padding: 18px 20px 20px;
  display: grid;
  gap: 10px;
  align-content: space-between;
}

.related-card h3 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  line-height: 1.4;
}

.related-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.55;
}

.related-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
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
  font-size: 22px;
  font-weight: 700;
}

.bottom-cta p {
  margin: 0;
  color: #CBD5E1;
  font-size: 14.5px;
  line-height: 1.6;
}

@media (max-width: 920px) {
  .clinical-cover-visual,
  .detail-layout,
  .related-grid {
    grid-template-columns: 1fr;
  }

  .mobile-toc-details {
    display: block;
  }

  .toc-card {
    display: none;
  }

  .detail-main {
    padding: 22px;
  }

  .cover-right-artwork {
    height: 180px;
  }
}

@media (max-width: 640px) {
  .cover-metric-grid {
    grid-template-columns: 1fr;
  }

  .metric-card {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
  }

  .metric-card strong {
    margin-bottom: 0;
  }

  .bottom-cta {
    padding: 24px;
  }
}
</style>
