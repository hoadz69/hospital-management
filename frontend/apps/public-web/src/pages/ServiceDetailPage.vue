<script setup lang="ts">
import {
  ArrowRight,
  BadgeDollarSign,
  Calendar,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  FileText,
  ListChecks,
  Phone,
  RefreshCw,
  ShieldCheck,
  Stethoscope,
  Users
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  buildPublicRelatedServices,
  buildPublicServiceDetail,
  findPublicServiceBySlug,
  type PublicServiceDetail
} from "../components/publicServiceDetailModel";
import { bookingRoutePath, homeRoutePath, servicesRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const imageFailed = ref(false);
const failedDoctorAvatars = ref<Record<string, boolean>>({});
const activeAnchor = ref("overview");
const showMobileBookingBar = ref(false);

const sectionIconMap: Record<string, Component> = {
  overview: FileText,
  indications: Users,
  preparation: ClipboardCheck,
  procedure: ListChecks
};

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const phoneHref = computed(() => `tel:${brand.value.phone.replace(/\s+/g, "")}`);
const slug = computed(() => String(route.params.slug ?? ""));
const activeService = computed(() => findPublicServiceBySlug(services.value, slug.value));

const detail = computed<PublicServiceDetail | null>(() => {
  if (!activeService.value) {
    return null;
  }

  const model = buildPublicServiceDetail(activeService.value, staff.value);
  return {
    ...model,
    relatedServices: buildPublicRelatedServices(activeService.value, services.value)
  };
});

const assignedDoctors = computed(() => detail.value?.assignedDoctors ?? []);

const anchorItems = computed(() => {
  const list = [
    { id: "overview", label: "Tổng quan" },
    { id: "indications", label: "Đối tượng" },
    { id: "preparation", label: "Chuẩn bị" },
    { id: "procedure", label: "Quy trình" }
  ];
  if (assignedDoctors.value.length > 0) {
    list.push({ id: "doctors", label: "Bác sĩ" });
  }
  list.push({ id: "pricing", label: "Bảng giá" });
  return list;
});

const bookingUrl = computed(() =>
  activeService.value ? `${bookingRoutePath}?service=${encodeURIComponent(activeService.value.id)}` : bookingRoutePath
);

watch(slug, () => {
  imageFailed.value = false;
  activeAnchor.value = "overview";
});

async function loadServiceDetail() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [snapshotRes, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    services.value = serviceResult.items;
    staff.value = staffResult.items;
  } catch {
    loadError.value = "Không thể tải thông tin chi tiết dịch vụ lúc này. Vui lòng thử tải lại.";
  } finally {
    isLoading.value = false;
  }
}

function handleScroll() {
  showMobileBookingBar.value = window.scrollY > 560;
}

function jumpToSection(sectionId: string) {
  activeAnchor.value = sectionId;
  const target = document.getElementById(sectionId);
  if (target) {
    target.scrollIntoView({ behavior: "smooth", block: "start" });
  }
}

function markDoctorAvatarFailed(doctorId: string) {
  failedDoctorAvatars.value = {
    ...failedDoctorAvatars.value,
    [doctorId]: true
  };
}

onMounted(() => {
  void loadServiceDetail();
  handleScroll();
  window.addEventListener("scroll", handleScroll, { passive: true });
});

onBeforeUnmount(() => {
  window.removeEventListener("scroll", handleScroll);
});
</script>

<template>
  <main class="service-detail-public">
    <PublicSiteHeader
      :brand-name="brand.brandName"
      :logo-url="brand.logoUrl"
      :phone="brand.phone"
    />

    <PublicPageBreadcrumb
      :back-to="servicesRoutePath"
      back-label="Quay lại Danh sách Dịch vụ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Dịch vụ khám', to: servicesRoutePath },
        { label: activeService?.name ?? 'Chi tiết dịch vụ' }
      ]"
    />

    <div class="container page-wrap">
      <!-- Skeleton Loading -->
      <div v-if="isLoading" class="detail-shell" aria-busy="true" aria-label="Đang tải chi tiết dịch vụ">
        <div class="detail-main-column">
          <div class="skeleton-box sk-hero-img"></div>
          <div class="skeleton-box sk-badge"></div>
          <div class="skeleton-box sk-h1"></div>
          <div class="meta-grid">
            <div v-for="n in 3" :key="n" class="skeleton-box sk-meta"></div>
          </div>
          <div class="skeleton-box sk-block"></div>
        </div>
        <aside class="skeleton-box sk-aside"></aside>
      </div>

      <!-- Error State -->
      <section v-else-if="loadError" class="not-found-box" role="alert">
        <h1>Chưa thể tải thông tin dịch vụ</h1>
        <p>{{ loadError }}</p>
        <div class="not-found-actions">
          <button type="button" class="btn-primary" @click="loadServiceDetail">
            <RefreshCw :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
          <RouterLink :to="servicesRoutePath" class="btn-secondary">Quay lại danh sách</RouterLink>
        </div>
      </section>

      <!-- Not Found State -->
      <section v-else-if="!detail || !activeService" class="not-found-box" aria-live="polite">
        <h1>Không tìm thấy dịch vụ</h1>
        <p>Dịch vụ này hiện chưa được công khai hoặc đã cập nhật tên mới. Vui lòng xem danh sách dịch vụ đang mở.</p>
        <RouterLink :to="servicesRoutePath" class="btn-primary">Xem tất cả dịch vụ</RouterLink>
      </section>

      <!-- Main Detail View: Unified 2-Column Desktop Shell -->
      <template v-else>
        <div class="detail-shell">
          <!-- Cột trái: Toàn bộ Hero, Mục lục, Nội dung, Bác sĩ, Bảng giá -->
          <div class="detail-main-column">
            <section class="hero-main" aria-labelledby="service-detail-title">
              <div v-if="!imageFailed" class="image-wrap">
                <img :src="detail.imageUrl" :alt="activeService.name" @error="imageFailed = true" />
              </div>
              <div v-else class="image-fallback" role="img" :aria-label="activeService.name">
                <svg
                  class="fallback-svg"
                  viewBox="0 0 360 180"
                  fill="none"
                  xmlns="http://www.w3.org/2000/svg"
                  aria-hidden="true"
                >
                  <circle cx="88" cy="90" r="40" fill="rgba(204,251,241,0.2)" />
                  <path d="M88 70V110M68 90H108" stroke="#CCFBF1" stroke-width="8" stroke-linecap="round" />
                  <rect x="148" y="64" width="160" height="14" rx="7" fill="rgba(255,255,255,0.88)" />
                  <rect x="148" y="90" width="118" height="10" rx="5" fill="rgba(204,251,241,0.72)" />
                  <path
                    d="M148 126H198L212 108L228 138L244 118L256 126H312"
                    stroke="#5EEAD4"
                    stroke-width="3.5"
                    stroke-linecap="round"
                    stroke-linejoin="round"
                  />
                </svg>
                <strong>{{ activeService.name }}</strong>
              </div>

              <div class="hero-heading">
                <span class="cat-badge">{{ detail.categoryLabel }}</span>
                <h1 id="service-detail-title">{{ activeService.name }}</h1>
              </div>

              <div class="meta-grid" aria-label="Thông tin nhanh">
                <div class="meta-card">
                  <div class="meta-head">
                    <span class="meta-icon" aria-hidden="true">
                      <BadgeDollarSign :size="16" :stroke-width="2" />
                    </span>
                    <span class="meta-label">Chi phí tham khảo</span>
                  </div>
                  <strong class="meta-price">{{ detail.priceLabel }}</strong>
                </div>

                <div class="meta-card">
                  <div class="meta-head">
                    <span class="meta-icon" aria-hidden="true">
                      <Clock :size="16" :stroke-width="2" />
                    </span>
                    <span class="meta-label">Thời lượng dự kiến</span>
                  </div>
                  <strong class="meta-value">{{ detail.durationLabel }}</strong>
                </div>

                <div class="meta-card meta-card-doctors">
                  <div class="meta-head">
                    <span class="meta-icon" aria-hidden="true">
                      <Stethoscope :size="16" :stroke-width="2" />
                    </span>
                    <span class="meta-label">Bác sĩ phụ trách</span>
                  </div>
                  <strong class="meta-value">{{ detail.doctorCountLabel }}</strong>
                </div>
              </div>
            </section>

            <!-- Thanh nhảy nhanh Mục lục dạng Tabs/Pills ngang -->
            <nav class="anchor-tabs" aria-label="Mục lục chi tiết dịch vụ">
              <button
                v-for="tab in anchorItems"
                :key="tab.id"
                type="button"
                class="anchor-pill"
                :class="{ active: activeAnchor === tab.id }"
                @click="jumpToSection(tab.id)"
              >
                {{ tab.label }}
              </button>
            </nav>

            <!-- 4 Khối nội dung chuyên sâu -->
            <div class="content-stack">
              <article
                v-for="section in detail.sections"
                :id="section.id"
                :key="section.id"
                class="content-block"
              >
                <div class="block-title">
                  <span class="block-icon" aria-hidden="true">
                    <component :is="sectionIconMap[section.id] || FileText" :size="18" :stroke-width="2" />
                  </span>
                  <h2>{{ section.title }}</h2>
                </div>
                <p class="block-body">{{ section.body }}</p>

                <ul v-if="section.bullets && section.bullets.length > 0" class="bullet-list">
                  <li v-for="bullet in section.bullets" :key="bullet">
                    <CheckCircle2 :size="16" :stroke-width="2" aria-hidden="true" />
                    <span>{{ bullet }}</span>
                  </li>
                </ul>

                <ol v-if="section.steps && section.steps.length > 0" class="step-list">
                  <li v-for="(step, idx) in section.steps" :key="step">
                    <span class="step-badge">{{ String(idx + 1).padStart(2, "0") }}</span>
                    <span>{{ step }}</span>
                  </li>
                </ol>
              </article>

              <!-- Khối Đội ngũ Bác sĩ phụ trách dịch vụ này -->
              <article v-if="assignedDoctors.length > 0" id="doctors" class="content-block">
                <div class="block-title">
                  <span class="block-icon" aria-hidden="true">
                    <Stethoscope :size="18" :stroke-width="2" />
                  </span>
                  <h2>Đội ngũ bác sĩ phụ trách dịch vụ này</h2>
                </div>
                <p class="block-body">
                  Trực tiếp thăm khám, giải thích kết quả và theo dõi phác đồ điều trị cho bạn.
                </p>

                <div class="assigned-doctors-list">
                  <div v-for="doctor in assignedDoctors" :key="doctor.id" class="doctor-row-card">
                    <div class="doctor-row-identity">
                      <div class="doc-avatar-wrap">
                        <img
                          v-if="doctor.avatarUrl && !failedDoctorAvatars[doctor.id]"
                          :src="doctor.avatarUrl"
                          :alt="doctor.name"
                          class="doc-avatar-img"
                          @error="markDoctorAvatarFailed(doctor.id)"
                        />
                        <div v-else class="doc-avatar-fallback" aria-hidden="true">
                          {{ doctor.initials }}
                        </div>
                        <span class="doc-verified-dot" aria-hidden="true">
                          <ShieldCheck :size="11" :stroke-width="2.4" />
                        </span>
                      </div>

                      <div class="doc-info">
                        <strong>{{ doctor.name }}</strong>
                        <span class="doc-spec">{{ doctor.specialty }} · {{ doctor.experienceLabel }}</span>
                        <span class="doc-slot">
                          <span class="slot-dot" aria-hidden="true"></span>
                          Khám sớm nhất: {{ doctor.availability }}
                        </span>
                      </div>
                    </div>

                    <div class="doc-row-actions">
                      <RouterLink :to="doctor.profileHref" class="doc-btn-outline">Xem hồ sơ</RouterLink>
                      <RouterLink :to="doctor.bookingHref" class="doc-btn-solid">Đặt với bác sĩ này</RouterLink>
                    </div>
                  </div>
                </div>
              </article>

              <!-- Bảng chi phí tham khảo -->
              <article id="pricing" class="content-block">
                <div class="block-title">
                  <span class="block-icon" aria-hidden="true">
                    <BadgeDollarSign :size="18" :stroke-width="2" />
                  </span>
                  <h2>Bảng chi phí tham khảo</h2>
                </div>
                <p class="block-body">
                  Chi phí niêm yết minh bạch, hỗ trợ thanh toán BHYT theo quy định và bảo lãnh viện phí trực tiếp.
                </p>

                <div class="pricing-list">
                  <div
                    v-for="row in detail.pricingRows"
                    :key="row.label"
                    class="pricing-row"
                    :class="{ recommended: row.recommended }"
                  >
                    <div class="pricing-info">
                      <div class="pricing-title-line">
                        <span class="pricing-name">{{ row.label }}</span>
                        <span v-if="row.recommended" class="pricing-tag">Phổ biến</span>
                      </div>
                      <small v-if="row.subtitle" class="pricing-sub">{{ row.subtitle }}</small>
                    </div>
                    <strong class="pricing-amount">{{ row.priceLabel }}</strong>
                  </div>
                </div>
              </article>
            </div>
          </div>

          <!-- Cột phải: Sticky Booking Card xuyên suốt -->
          <aside class="booking-aside" aria-label="Đặt lịch dịch vụ">
            <div class="booking-card">
              <span class="sticky-chip">
                <ShieldCheck :size="14" :stroke-width="2" aria-hidden="true" />
                Không cần đăng nhập · Không cần đặt cọc
              </span>

              <div class="booking-price-head">
                <span>Chi phí tham khảo</span>
                <strong class="booking-card-price">{{ detail.priceLabel }}</strong>
              </div>

              <h2>Đặt lịch dịch vụ này</h2>
              <p>Chọn khung giờ khám phù hợp và nhận xác nhận lịch hẹn ngay trong 60 giây.</p>

              <RouterLink :to="bookingUrl" class="btn-primary">
                <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
                <span>Đặt lịch khám ngay</span>
              </RouterLink>

              <a :href="phoneHref" class="btn-secondary">
                <Phone :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Gọi tư vấn {{ brand.phone }}</span>
              </a>

              <ul class="booking-perks">
                <li>
                  <CheckCircle2 :size="14" :stroke-width="2.1" aria-hidden="true" />
                  <span>Miễn phí đổi giờ khám trước 2 tiếng</span>
                </li>
                <li>
                  <CheckCircle2 :size="14" :stroke-width="2.1" aria-hidden="true" />
                  <span>Ưu tiên tiếp nhận đúng khung giờ đã chọn</span>
                </li>
              </ul>

              <span class="booking-footnote">
                <Clock :size="14" :stroke-width="2" aria-hidden="true" />
                Tiếp nhận Thứ 2 – Chủ nhật (07:30 – 20:00)
              </span>
            </div>
          </aside>
        </div>

        <!-- Dịch vụ liên quan full-width -->
        <section id="related" class="related-section" aria-labelledby="related-title">
          <div class="related-head">
            <h2 id="related-title">Dịch vụ liên quan</h2>
            <RouterLink :to="servicesRoutePath" class="related-all-link">
              <span>Xem tất cả dịch vụ</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>
          <div class="related-grid">
            <RouterLink
              v-for="service in detail.relatedServices"
              :key="service.id"
              :to="`/services/${service.slug}`"
              class="related-card"
            >
              <div class="related-top">
                <span v-if="service.categoryLabel" class="related-cat">{{ service.categoryLabel }}</span>
                <span v-if="service.durationLabel" class="related-dur">{{ service.durationLabel }}</span>
              </div>
              <strong>{{ service.name }}</strong>
              <div class="related-foot">
                <span class="related-price">{{ service.priceLabel }}</span>
                <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
              </div>
            </RouterLink>
          </div>
        </section>
      </template>
    </div>

    <!-- Mobile Sticky Bottom Booking Bar (chỉ hiện ≤ 960px khi cuộn qua đầu trang) -->
    <div
      v-if="detail && activeService && showMobileBookingBar"
      class="mobile-booking-bar"
      role="region"
      aria-label="Đặt lịch nhanh dịch vụ"
    >
      <div class="mobile-bar-price">
        <span>Chi phí tham khảo</span>
        <strong>{{ detail.priceLabel }}</strong>
      </div>
      <RouterLink :to="bookingUrl" class="mobile-bar-cta">
        <Calendar :size="16" :stroke-width="2.1" aria-hidden="true" />
        <span>Đặt lịch ngay</span>
      </RouterLink>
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
.service-detail-public {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1220px, calc(100% - 32px));
  margin: 0 auto;
}

.page-wrap {
  padding: 28px 0 64px;
  display: grid;
  gap: 40px;
}

/* Unified 2-Column Layout */
.detail-shell {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 360px;
  gap: 28px;
  align-items: start;
}

.detail-main-column {
  display: grid;
  gap: 22px;
  min-width: 0;
}

.booking-aside {
  position: sticky;
  top: 96px;
}

/* Skeleton Loader */
.skeleton-box {
  border-radius: 16px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.sk-hero-img { height: 320px; width: 100%; }
.sk-badge { height: 26px; width: 120px; border-radius: 999px; }
.sk-h1 { height: 40px; width: 78%; }
.sk-meta { height: 84px; }
.sk-block { height: 220px; }
.sk-aside { height: 360px; border-radius: 20px; }

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

.not-found-box {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 40px 24px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.not-found-box h1,
.not-found-box p {
  margin: 0;
}

.not-found-box p {
  color: #475569;
  max-width: 480px;
  line-height: 1.6;
}

.not-found-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 12px;
  margin-top: 6px;
}

/* Hero Main */
.hero-main {
  display: grid;
  gap: 18px;
}

.image-wrap {
  border-radius: 20px;
  overflow: hidden;
  border: 1px solid #E2E8F0;
  background: #E2E8F0;
  box-shadow: 0 10px 28px rgba(15, 23, 42, 0.06);
}

.image-wrap img {
  width: 100%;
  height: 320px;
  object-fit: cover;
  display: block;
}

.image-fallback {
  height: 280px;
  border-radius: 20px;
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 60%, #115E59 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  align-content: center;
  gap: 10px;
  padding: 20px;
  text-align: center;
}

.fallback-svg {
  width: min(300px, 88%);
  height: auto;
}

.image-fallback strong {
  font-size: 19px;
  font-weight: 700;
}

.hero-heading {
  display: grid;
  gap: 10px;
}

.cat-badge {
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.hero-main h1 {
  margin: 0;
  font-size: clamp(24px, 3.3vw, 36px);
  line-height: 1.25;
  font-weight: 800;
  color: #0F172A;
}

.meta-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.meta-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 14px 16px;
  display: grid;
  gap: 6px;
  box-shadow: 0 2px 10px rgba(15, 23, 42, 0.03);
}

.meta-head {
  display: inline-flex;
  align-items: center;
  gap: 7px;
}

.meta-icon {
  width: 26px;
  height: 26px;
  border-radius: 8px;
  background: #F0FDFA;
  color: #0D9488;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
}

.meta-label {
  font-size: 12px;
  color: #64748B;
  font-weight: 600;
}

.meta-price,
.meta-value {
  font-size: 16px;
  font-weight: 800;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.meta-price {
  white-space: nowrap;
  flex-shrink: 0;
}

/* Anchor Tabs Bar */
.anchor-tabs {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px;
  border-radius: 14px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  overflow-x: auto;
  scrollbar-width: none;
  -webkit-overflow-scrolling: touch;
}

.anchor-tabs::-webkit-scrollbar {
  display: none;
}

.anchor-pill {
  flex: 0 0 auto;
  min-height: 36px;
  padding: 0 14px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.anchor-pill:hover {
  background: #F8FAFC;
  color: #0F172A;
}

.anchor-pill.active {
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

/* Content Blocks */
.content-stack {
  display: grid;
  gap: 18px;
}

.content-block {
  scroll-margin-top: 96px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 24px 26px;
  display: grid;
  gap: 14px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
}

.block-title {
  display: flex;
  align-items: center;
  gap: 12px;
}

.block-icon {
  width: 38px;
  height: 38px;
  border-radius: 11px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
}

.content-block h2,
.related-section h2 {
  margin: 0;
  font-size: 19.5px;
  line-height: 1.35;
  font-weight: 800;
  color: #0F172A;
}

.block-body {
  margin: 0;
  color: #334155;
  font-size: 15px;
  line-height: 1.65;
}

.bullet-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 10px;
}

.bullet-list li {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  font-size: 14.5px;
  line-height: 1.6;
  color: #334155;
}

.bullet-list svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 3px;
}

.step-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 12px;
}

.step-list li {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 12px 14px;
  border-radius: 12px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  font-size: 14.5px;
  line-height: 1.55;
  color: #334155;
}

.step-badge {
  min-width: 30px;
  height: 30px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 800;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

/* Assigned Doctors Block */
.assigned-doctors-list {
  display: grid;
  gap: 12px;
}

.doctor-row-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  padding: 16px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.doctor-row-card:hover {
  border-color: #99F6E4;
  background: #FFFFFF;
}

.doctor-row-identity {
  display: flex;
  align-items: center;
  gap: 14px;
  min-width: 0;
  flex: 1 1 260px;
}

.doc-avatar-wrap {
  position: relative;
  width: 54px;
  height: 54px;
  flex-shrink: 0;
}

.doc-avatar-img,
.doc-avatar-fallback {
  width: 54px;
  height: 54px;
  border-radius: 15px;
  overflow: hidden;
  border: 2px solid #FFFFFF;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.16);
}

.doc-avatar-img {
  object-fit: cover;
  display: block;
}

.doc-avatar-fallback {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-size: 16px;
  font-weight: 800;
}

.doc-verified-dot {
  position: absolute;
  right: -3px;
  bottom: -3px;
  width: 20px;
  height: 20px;
  border-radius: 999px;
  background: #059669;
  color: #FFFFFF;
  border: 2px solid #FFFFFF;
  display: grid;
  place-items: center;
}

.doc-info {
  display: grid;
  gap: 3px;
  min-width: 0;
}

.doc-info strong {
  font-size: 15.5px;
  color: #0F172A;
}

.doc-spec {
  font-size: 13px;
  font-weight: 600;
  color: #0F766E;
}

.doc-slot {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: #475569;
  font-weight: 500;
}

.slot-dot {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  background: #10B981;
  flex-shrink: 0;
}

.doc-row-actions {
  display: inline-flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

.doc-btn-outline,
.doc-btn-solid {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  padding: 0 14px;
  border-radius: 999px;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.doc-btn-outline {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.doc-btn-outline:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.doc-btn-solid {
  background: #0D9488;
  color: #FFFFFF;
}

.doc-btn-solid:hover {
  background: #0F766E;
}

/* Pricing List — chống rớt ₫ tuyệt đối */
.pricing-list {
  display: grid;
  gap: 10px;
}

.pricing-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 15px 18px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.pricing-row.recommended {
  background: #F0FDFA;
  border-color: #99F6E4;
}

.pricing-info {
  display: grid;
  gap: 3px;
  min-width: 0;
  flex: 1 1 auto;
}

.pricing-title-line {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.pricing-name {
  font-size: 14.5px;
  font-weight: 700;
  color: #0F172A;
}

.pricing-tag {
  padding: 2px 8px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 700;
}

.pricing-sub {
  font-size: 12.5px;
  color: #64748B;
  line-height: 1.45;
}

.pricing-amount {
  color: #0F766E;
  font-size: 16.5px;
  font-weight: 800;
  white-space: nowrap;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

/* Sticky Booking Card */
.booking-card {
  background: #FFFFFF;
  border: 1.5px solid #99F6E4;
  border-radius: 22px;
  padding: 24px;
  display: grid;
  gap: 14px;
  box-shadow: 0 14px 32px rgba(13, 148, 136, 0.1);
}

.sticky-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 5px 11px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.booking-price-head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 12px;
  border-bottom: 1px solid #F1F5F9;
}

.booking-price-head span {
  font-size: 13px;
  font-weight: 600;
  color: #64748B;
}

.booking-card-price {
  font-size: 22px;
  font-weight: 800;
  color: #0F766E;
  white-space: nowrap;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

.booking-card h2 {
  margin: 0;
  font-size: 20px;
  font-weight: 800;
  color: #0F172A;
}

.booking-card p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #475569;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 999px;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  cursor: pointer;
  border: 0;
  font-family: inherit;
  transition: transform 140ms ease, box-shadow 140ms ease, background-color 140ms ease, border-color 140ms ease;
}

.btn-primary {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.25);
}

.btn-primary:hover {
  transform: translateY(-1px);
  box-shadow: 0 10px 22px rgba(13, 148, 136, 0.32);
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font-variant-numeric: tabular-nums;
}

.btn-secondary:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.booking-perks {
  list-style: none;
  margin: 0;
  padding: 10px 0 0;
  border-top: 1px solid #F1F5F9;
  display: grid;
  gap: 7px;
}

.booking-perks li {
  display: flex;
  align-items: center;
  gap: 7px;
  font-size: 12.5px;
  color: #475569;
  font-weight: 500;
}

.booking-perks svg {
  color: #0D9488;
  flex-shrink: 0;
}

.booking-footnote {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: #64748B;
}

/* Related Services Full-Width */
.related-section {
  display: grid;
  gap: 18px;
  padding-top: 8px;
}

.related-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.related-all-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
}

.related-all-link:hover {
  text-decoration: underline;
}

.related-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

.related-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 20px;
  display: grid;
  gap: 10px;
  text-decoration: none;
  color: #0F172A;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
  transition: transform 150ms ease, border-color 150ms ease, box-shadow 150ms ease;
}

.related-card:hover {
  transform: translateY(-2px);
  border-color: #0D9488;
  box-shadow: 0 12px 24px rgba(13, 148, 136, 0.1);
}

.related-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.related-cat {
  padding: 3px 9px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.related-dur {
  font-size: 12px;
  color: #64748B;
  font-weight: 600;
}

.related-card strong {
  font-size: 16px;
  line-height: 1.4;
}

.related-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  color: #0F766E;
  font-weight: 800;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
}

.related-price {
  white-space: nowrap;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

/* Mobile Sticky Bottom Booking Bar */
.mobile-booking-bar {
  display: none;
}

@media (max-width: 960px) {
  .detail-shell {
    grid-template-columns: 1fr;
  }

  .booking-aside {
    position: static;
  }

  .related-grid {
    grid-template-columns: 1fr;
  }

  .mobile-booking-bar {
    position: fixed;
    left: 0;
    right: 0;
    bottom: 0;
    z-index: 36;
    min-height: 64px;
    padding: 8px 14px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    background: rgba(255, 255, 255, 0.96);
    backdrop-filter: blur(14px);
    -webkit-backdrop-filter: blur(14px);
    border-top: 1px solid #E2E8F0;
    box-shadow: 0 -8px 24px rgba(15, 23, 42, 0.08);
  }

  .mobile-bar-price {
    display: grid;
    gap: 1px;
  }

  .mobile-bar-price span {
    font-size: 11.5px;
    color: #64748B;
    font-weight: 600;
  }

  .mobile-bar-price strong {
    font-size: 17px;
    font-weight: 800;
    color: #0F766E;
    white-space: nowrap;
    flex-shrink: 0;
    font-variant-numeric: tabular-nums;
  }

  .mobile-bar-cta {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 7px;
    min-height: 44px;
    padding: 0 20px;
    border-radius: 999px;
    background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
    color: #FFFFFF;
    font-size: 14px;
    font-weight: 700;
    text-decoration: none;
    white-space: nowrap;
    flex-shrink: 0;
    box-shadow: 0 6px 16px rgba(13, 148, 136, 0.25);
  }
}

@media (max-width: 640px) {
  .container {
    width: calc(100% - 24px);
  }

  .page-wrap {
    padding: 20px 0 52px;
    gap: 28px;
  }

  .image-wrap img {
    height: 220px;
  }

  .image-fallback {
    height: 220px;
  }

  .meta-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 10px;
  }

  .meta-card-doctors {
    grid-column: 1 / -1;
  }

  .meta-card {
    padding: 12px 14px;
  }

  .content-block {
    padding: 18px;
  }

  .pricing-row {
    padding: 13px 14px;
    gap: 12px;
  }

  .pricing-amount {
    font-size: 15.5px;
  }

  .doc-row-actions {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr 1fr;
  }
}

@media (prefers-reduced-motion: reduce) {
  .skeleton-box {
    animation: none;
  }
}
</style>
