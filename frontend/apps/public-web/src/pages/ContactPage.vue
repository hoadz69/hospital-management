<script setup lang="ts">
import {
  ArrowRight,
  CalendarCheck,
  Car,
  Check,
  CheckCircle2,
  Clock,
  Copy,
  ExternalLink,
  HelpCircle,
  Mail,
  MapPin,
  Phone,
  Send,
  ShieldCheck,
  Zap
} from "lucide-vue-next";
import { computed, onMounted, onUnmounted, reactive, ref } from "vue";
import { RouterLink } from "vue-router";
import MedicalEditorialArtwork from "../components/MedicalEditorialArtwork.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  buildPublicContactInfo,
  getClinicOpenStatus,
  publicContactFormFields,
  publicContactHours,
  publicContactParkingNote,
  publicContactQuickTopics
} from "../components/publicContactV3Model";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, faqRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const isLoading = ref(true);
const loadError = ref("");
const formSubmitted = ref(false);
const submittedName = ref("");
const addressCopied = ref(false);
let copyTimer: ReturnType<typeof setTimeout> | null = null;

const formValues = reactive<Record<string, string>>({
  fullName: "",
  email: "",
  phone: "",
  topic: "",
  message: ""
});

const settings = computed(() => snapshot.value?.settings);
const brand = computed(() => resolveClinicBrandInfo(settings.value));
const contactInfo = computed(() => buildPublicContactInfo(settings.value));
const openStatus = computed(() => getClinicOpenStatus());

const googleMapsHref = computed(() => {
  if (contactInfo.value.mapUrl && contactInfo.value.mapUrl.trim().length > 0) {
    return contactInfo.value.mapUrl;
  }
  return `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(contactInfo.value.address)}`;
});

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.getWebsiteSnapshot();
    snapshot.value = result.data;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải thông tin liên hệ.";
  } finally {
    isLoading.value = false;
  }
});

onUnmounted(() => {
  if (copyTimer) {
    clearTimeout(copyTimer);
  }
});

async function copyClinicAddress() {
  try {
    if (typeof navigator !== "undefined" && navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(contactInfo.value.address);
    }
  } catch {
    // Vẫn phản hồi lịch sự khi môi trường chặn clipboard
  }
  addressCopied.value = true;
  if (copyTimer) {
    clearTimeout(copyTimer);
  }
  copyTimer = setTimeout(() => {
    addressCopied.value = false;
  }, 2400);
}

function selectQuickTopic(topic: string) {
  formValues.topic = topic;
}

function submitContactQuestion() {
  const fullName = formValues.fullName.trim() || "Quý khách";
  submittedName.value = fullName;
  formSubmitted.value = true;
  formValues.fullName = "";
  formValues.email = "";
  formValues.phone = "";
  formValues.topic = "";
  formValues.message = "";
}
</script>

<template>
  <main class="contact-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Liên hệ & Chỉ đường' }
      ]"
    />

    <!-- Hero 2 cột (1.15fr 0.85fr) -->
    <section class="contact-hero" aria-labelledby="contact-map-title">
      <div class="container hero-grid">
        <div class="hero-copy">
          <div class="open-status-pill" :class="{ open: openStatus.isOpen }">
            <span class="status-dot" aria-hidden="true" />
            <span class="num-inline">{{ openStatus.badgeText }}</span>
          </div>

          <h1 id="contact-map-title">Liên hệ & Chỉ đường đến {{ brand.brandName }}</h1>
          <p class="hero-address">
            <MapPin :size="17" :stroke-width="2" aria-hidden="true" />
            <span>{{ contactInfo.address }}</span>
          </p>

          <div class="hero-actions">
            <a :href="`tel:${contactInfo.phone}`" class="btn-primary">
              <Phone :size="17" :stroke-width="2" aria-hidden="true" />
              <span class="num-value">Gọi Hotline {{ contactInfo.phone }}</span>
            </a>
            <RouterLink :to="bookingRoutePath" class="btn-secondary">
              <CalendarCheck :size="17" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám ngay</span>
            </RouterLink>
          </div>
        </div>

        <!-- Bản đồ SVG chỉ đường + thanh overlay hành động -->
        <div class="hero-map-card">
          <div class="map-artwork-wrap">
            <MedicalEditorialArtwork variant="map-location" />
          </div>
          <div class="map-overlay-bar">
            <div class="map-overlay-address">
              <MapPin :size="16" :stroke-width="2" aria-hidden="true" />
              <span>{{ contactInfo.address }}</span>
            </div>
            <div class="map-overlay-actions">
              <button
                type="button"
                class="map-action-btn"
                :class="{ copied: addressCopied }"
                @click="copyClinicAddress"
              >
                <Check v-if="addressCopied" :size="14" :stroke-width="2.4" aria-hidden="true" />
                <Copy v-else :size="14" :stroke-width="2" aria-hidden="true" />
                <span>{{ addressCopied ? "Đã sao chép" : "Sao chép địa chỉ" }}</span>
              </button>
              <a
                :href="googleMapsHref"
                target="_blank"
                rel="noreferrer"
                class="map-action-btn primary"
              >
                <span>Chỉ đường Google Maps</span>
                <ExternalLink :size="14" :stroke-width="2" aria-hidden="true" />
              </a>
            </div>
          </div>
        </div>
      </div>
    </section>

    <div class="container page-body">
      <p v-if="isLoading" class="load-note">Đang đồng bộ thông tin liên hệ...</p>
      <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>

      <!-- 3 thẻ thông tin -->
      <section class="contact-zones" aria-label="Thông tin liên hệ phòng khám">
        <article class="contact-card">
          <div class="card-head">
            <span class="card-head-icon" aria-hidden="true">
              <MapPin :size="18" :stroke-width="2" />
            </span>
            <h2>Địa chỉ & Tổng đài</h2>
          </div>
          <p>{{ contactInfo.address }}</p>
          <a :href="`tel:${contactInfo.phone}`" class="contact-link">
            <Phone :size="15" :stroke-width="2" aria-hidden="true" />
            <span class="num-inline">Hotline {{ contactInfo.phone }} (Hỗ trợ 24/7)</span>
          </a>
          <a :href="`mailto:${contactInfo.email}`" class="contact-link">
            <Mail :size="15" :stroke-width="2" aria-hidden="true" />
            <span>{{ contactInfo.email }}</span>
          </a>
        </article>

        <article class="contact-card">
          <div class="card-head">
            <span class="card-head-icon" aria-hidden="true">
              <Clock :size="18" :stroke-width="2" />
            </span>
            <h2>Giờ làm việc</h2>
          </div>
          <dl class="hours-list">
            <div
              v-for="(item, idx) in publicContactHours"
              :key="item.label"
              class="hour-row"
              :class="{ 'is-today': idx === openStatus.todayRowIndex }"
            >
              <dt>
                <span>{{ item.label }}</span>
                <span v-if="idx === openStatus.todayRowIndex" class="today-tag">Hôm nay</span>
              </dt>
              <dd class="num-value">{{ item.value }}</dd>
            </div>
          </dl>
        </article>

        <article class="contact-card">
          <div class="card-head">
            <span class="card-head-icon" aria-hidden="true">
              <Car :size="18" :stroke-width="2" />
            </span>
            <h2>Bãi đỗ xe & Tiếp cận</h2>
          </div>
          <p>{{ publicContactParkingNote }}</p>
        </article>
      </section>

      <!-- Khối Form 2 cột cân đối (1.35fr 0.65fr) -->
      <section class="contact-form-grid" aria-labelledby="question-title">
        <div class="question-form">
          <h2 id="question-title">Gửi câu hỏi cho phòng khám</h2>
          <p class="form-sub">Bộ phận chăm sóc khách hàng sẽ liên hệ lại và giải đáp trong thời gian sớm nhất.</p>

          <!-- 4 chip chọn nhanh chủ đề -->
          <div class="quick-topic-bar" aria-label="Chọn nhanh chủ đề hỗ trợ">
            <span class="quick-topic-label">Chọn nhanh chủ đề:</span>
            <div class="quick-topic-chips">
              <button
                v-for="topic in publicContactQuickTopics"
                :key="topic"
                type="button"
                class="topic-chip"
                :class="{ active: formValues.topic === topic }"
                @click="selectQuickTopic(topic)"
              >
                {{ topic }}
              </button>
            </div>
          </div>

          <form @submit.prevent="submitContactQuestion">
            <label v-for="field in publicContactFormFields" :key="field.id">
              <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
              <input
                v-model="formValues[field.id]"
                :name="field.id"
                :type="field.id === 'email' ? 'email' : field.id === 'phone' ? 'tel' : 'text'"
                :placeholder="field.placeholder"
                :required="field.required"
              />
            </label>

            <label class="message-field">
              <span>Nội dung cần tư vấn *</span>
              <textarea
                v-model="formValues.message"
                name="message"
                rows="4"
                placeholder="Mô tả ngắn gọn câu hỏi hoặc yêu cầu hỗ trợ của bạn..."
                required
              />
            </label>

            <div class="form-footer">
              <button type="submit" class="btn-primary">
                <Send :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Gửi câu hỏi ngay</span>
              </button>
            </div>
          </form>

          <div v-if="formSubmitted" class="success-note" role="status" aria-live="polite">
            <CheckCircle2 :size="18" :stroke-width="2" aria-hidden="true" />
            <span>Cảm ơn {{ submittedName }}! Phòng khám đã tiếp nhận câu hỏi và sẽ liên hệ phản hồi sớm nhất.</span>
          </div>
        </div>

        <!-- Thẻ Hỗ trợ nhanh & Đặt lịch 60 giây không chờ -->
        <aside class="fast-support-card" aria-label="Hỗ trợ nhanh và đặt lịch 60 giây">
          <span class="support-badge">Đặt lịch trực tuyến 24/7</span>
          <h3>Đặt lịch 60 giây — Không cần chờ tổng đài</h3>
          <p>
            Bạn muốn chọn bác sĩ, khung giờ trống và nhận mã lịch hẹn tức thì mà không cần tạo tài khoản?
          </p>

          <ul class="support-perks">
            <li>
              <Zap :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Xác nhận khung giờ khám ngay lập tức</span>
            </li>
            <li>
              <ShieldCheck :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Không yêu cầu đăng nhập hay đặt cọc trước</span>
            </li>
            <li>
              <Clock :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Thời gian chờ tiếp đón tại quầy dưới 10 phút</span>
            </li>
          </ul>

          <RouterLink :to="bookingRoutePath" class="support-cta-primary">
            <span>Đặt lịch khám ngay</span>
            <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
          </RouterLink>

          <div class="support-secondary-links">
            <a :href="`tel:${contactInfo.phone}`" class="support-link">
              <Phone :size="15" :stroke-width="2" aria-hidden="true" />
              <span class="num-value">Gọi trực tiếp {{ contactInfo.phone }}</span>
            </a>
            <RouterLink :to="faqRoutePath" class="support-link">
              <HelpCircle :size="15" :stroke-width="2" aria-hidden="true" />
              <span>Xem câu hỏi thường gặp</span>
            </RouterLink>
          </div>
        </aside>
      </section>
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
.contact-page {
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
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

/* Hero 2 cột */
.contact-hero {
  padding: 48px 0 44px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-grid {
  display: grid;
  grid-template-columns: 1.15fr 0.85fr;
  gap: 32px;
  align-items: center;
}

.hero-copy {
  display: grid;
  gap: 16px;
  align-content: start;
}

.open-status-pill {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 6px 14px;
  border-radius: 999px;
  background: #FFFBEB;
  border: 1px solid #FDE68A;
  color: #B45309;
  font-size: 13px;
  font-weight: 700;
}

.open-status-pill.open {
  background: #ECFDF5;
  border-color: #A7F3D0;
  color: #047857;
}

.status-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: #D97706;
  flex-shrink: 0;
}

.open-status-pill.open .status-dot {
  background: #059669;
  box-shadow: 0 0 0 3px rgba(5, 150, 105, 0.2);
}

.hero-copy h1 {
  margin: 0;
  font-size: clamp(28px, 3.6vw, 40px);
  font-weight: 800;
  line-height: 1.2;
}

.hero-address {
  margin: 0;
  display: flex;
  align-items: flex-start;
  gap: 8px;
  color: #475569;
  font-size: 15.5px;
  line-height: 1.55;
}

.hero-address svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 3px;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 4px;
}

/* Map Card */
.hero-map-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  overflow: hidden;
  box-shadow: 0 16px 36px rgba(15, 23, 42, 0.08);
}

.map-artwork-wrap {
  height: 240px;
  width: 100%;
  border-bottom: 1px solid #E2E8F0;
}

.map-overlay-bar {
  padding: 14px 16px;
  background: #FFFFFF;
  display: grid;
  gap: 10px;
}

.map-overlay-address {
  display: flex;
  align-items: flex-start;
  gap: 7px;
  font-size: 13px;
  font-weight: 600;
  color: #334155;
  line-height: 1.45;
}

.map-overlay-address svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.map-overlay-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.map-action-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 13px;
  border-radius: 10px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.map-action-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.map-action-btn.copied {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.map-action-btn.primary {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.map-action-btn.primary:hover {
  background: #0F766E;
  color: #FFFFFF;
}

.page-body {
  padding: 36px 0 68px;
  display: grid;
  gap: 28px;
}

.load-note {
  margin: 0;
  color: #0F766E;
  font-weight: 600;
}

.error-note {
  color: #DC2626;
}

.contact-zones {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.contact-card,
.question-form {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 26px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.contact-card {
  display: grid;
  align-content: start;
  gap: 12px;
}

.card-head {
  display: flex;
  align-items: center;
  gap: 10px;
}

.card-head-icon {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.card-head h2 {
  margin: 0;
  font-size: 17px;
  font-weight: 700;
  color: #0F172A;
}

.contact-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.6;
}

.contact-link {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
}

.hours-list {
  margin: 0;
  display: grid;
  gap: 6px;
}

.hour-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 6px 10px;
  border-radius: 10px;
  font-size: 13.5px;
}

.hour-row.is-today {
  background: #F0FDFA;
  border: 1px solid #99F6E4;
}

.hour-row dt {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-weight: 500;
}

.hour-row.is-today dt {
  color: #0F766E;
  font-weight: 700;
}

.today-tag {
  padding: 2px 7px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 10.5px;
  font-weight: 700;
  white-space: nowrap;
}

.hour-row dd {
  margin: 0;
  font-weight: 700;
  color: #0F172A;
}

.hour-row.is-today dd {
  color: #0F766E;
}

/* Form 2 cột cân đối (1.35fr 0.65fr) */
.contact-form-grid {
  display: grid;
  grid-template-columns: 1.35fr 0.65fr;
  gap: 24px;
  align-items: start;
}

.question-form h2 {
  margin: 0 0 6px;
  font-size: 22px;
  font-weight: 700;
}

.form-sub {
  margin: 0 0 18px;
  color: #475569;
  font-size: 14.5px;
}

.quick-topic-bar {
  margin-bottom: 18px;
  display: grid;
  gap: 8px;
}

.quick-topic-label {
  font-size: 12.5px;
  font-weight: 700;
  color: #64748B;
}

.quick-topic-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.topic-chip {
  min-height: 36px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.topic-chip:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.topic-chip.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.question-form form {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.message-field,
.form-footer {
  grid-column: 1 / -1;
}

.question-form label {
  display: grid;
  gap: 6px;
}

.question-form label span {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.question-form input,
.question-form textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  padding: 11px 14px;
  font: inherit;
  font-size: 14.5px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.question-form input:focus,
.question-form textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

/* Thẻ Hỗ trợ nhanh bên phải */
.fast-support-card {
  background: linear-gradient(160deg, #0F172A 0%, #115E59 100%);
  color: #FFFFFF;
  border-radius: 20px;
  padding: 28px 24px;
  display: grid;
  gap: 16px;
  box-shadow: 0 16px 36px rgba(15, 23, 42, 0.14);
}

.support-badge {
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(20, 184, 166, 0.22);
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 700;
}

.fast-support-card h3 {
  margin: 0;
  font-size: 20px;
  font-weight: 700;
  line-height: 1.35;
}

.fast-support-card > p {
  margin: 0;
  color: #CBD5E1;
  font-size: 14px;
  line-height: 1.6;
}

.support-perks {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 10px;
}

.support-perks li {
  display: flex;
  align-items: flex-start;
  gap: 9px;
  font-size: 13.5px;
  line-height: 1.5;
  color: #E2E8F0;
}

.support-perks svg {
  color: #5EEAD4;
  flex-shrink: 0;
  margin-top: 2px;
}

.support-cta-primary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  border-radius: 12px;
  background: #14B8A6;
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 800;
  text-decoration: none;
}

.support-cta-primary:hover {
  background: #2DD4BF;
}

.support-secondary-links {
  display: grid;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid rgba(255, 255, 255, 0.14);
}

.support-link {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #CCFBF1;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.support-link:hover {
  color: #FFFFFF;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font: inherit;
  font-size: 14.5px;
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

.btn-secondary:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.success-note {
  margin-top: 16px;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 14px 16px;
  border-radius: 12px;
  background: #F0FDF4;
  border: 1px solid #86EFAC;
  color: #166534;
  font-size: 14px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .hero-grid,
  .contact-zones,
  .contact-form-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .contact-hero {
    padding: 34px 0 32px;
  }

  .question-form form {
    grid-template-columns: 1fr;
  }

  .question-form,
  .contact-card {
    padding: 20px;
  }

  .map-action-btn {
    min-height: 44px;
    flex: 1;
  }
}

@media (max-width: 480px) {
  .map-overlay-actions {
    flex-direction: column;
    width: 100%;
  }

  .map-action-btn {
    width: 100%;
    white-space: nowrap;
    box-sizing: border-box;
  }
}
</style>
