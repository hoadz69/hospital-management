<script setup lang="ts">
import { Car, CheckCircle2, Clock, Mail, MapPin, Phone, Send } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  buildPublicContactInfo,
  publicContactFormFields,
  publicContactHours,
  publicContactParkingNote
} from "../components/publicContactV3Model";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const isLoading = ref(true);
const loadError = ref("");
const formSubmitted = ref(false);
const submittedName = ref("");

const settings = computed(() => snapshot.value?.settings);
const brand = computed(() => resolveClinicBrandInfo(settings.value));
const contactInfo = computed(() => buildPublicContactInfo(settings.value));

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

function submitContactQuestion(event: Event) {
  const form = event.currentTarget instanceof HTMLFormElement ? event.currentTarget : null;
  const formData = form ? new FormData(form) : new FormData();
  const fullName = String(formData.get("fullName") ?? "").trim() || "Quý khách";
  submittedName.value = fullName;
  formSubmitted.value = true;
  form?.reset();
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

    <section class="contact-hero" aria-labelledby="contact-map-title">
      <div class="container hero-card">
        <div class="map-icon" aria-hidden="true">
          <MapPin :size="28" :stroke-width="2" />
        </div>
        <h1 id="contact-map-title">Liên hệ & Chỉ đường đến {{ brand.brandName }}</h1>
        <p>{{ contactInfo.address }}</p>
        <div class="hero-actions">
          <a :href="`tel:${contactInfo.phone}`" class="btn-primary">
            <Phone :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Gọi Hotline {{ contactInfo.phone }}</span>
          </a>
          <a
            v-if="contactInfo.mapUrl"
            :href="contactInfo.mapUrl"
            target="_blank"
            rel="noreferrer"
            class="btn-secondary"
          >
            Mở Google Maps
          </a>
        </div>
      </div>
    </section>

    <div class="container page-body">
      <p v-if="isLoading" class="load-note">Đang đồng bộ thông tin liên hệ...</p>
      <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>

      <section class="contact-zones" aria-label="Thông tin liên hệ phòng khám">
        <article class="contact-card">
          <div class="card-head">
            <MapPin :size="18" :stroke-width="2" aria-hidden="true" />
            <h2>Địa chỉ & Tổng đài</h2>
          </div>
          <p>{{ contactInfo.address }}</p>
          <a :href="`tel:${contactInfo.phone}`" class="contact-link">
            <Phone :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Hotline {{ contactInfo.phone }} (Hỗ trợ 24/7)</span>
          </a>
          <a :href="`mailto:${contactInfo.email}`" class="contact-link">
            <Mail :size="15" :stroke-width="2" aria-hidden="true" />
            <span>{{ contactInfo.email }}</span>
          </a>
        </article>

        <article class="contact-card">
          <div class="card-head">
            <Clock :size="18" :stroke-width="2" aria-hidden="true" />
            <h2>Giờ làm việc</h2>
          </div>
          <dl>
            <div v-for="item in publicContactHours" :key="item.label">
              <dt>{{ item.label }}</dt>
              <dd>{{ item.value }}</dd>
            </div>
          </dl>
        </article>

        <article class="contact-card">
          <div class="card-head">
            <Car :size="18" :stroke-width="2" aria-hidden="true" />
            <h2>Bãi đỗ xe & Tiếp cận</h2>
          </div>
          <p>{{ publicContactParkingNote }}</p>
        </article>
      </section>

      <section class="question-form" aria-labelledby="question-title">
        <h2 id="question-title">Gửi câu hỏi cho phòng khám</h2>
        <p class="form-sub">Bộ phận chăm sóc khách hàng sẽ liên hệ lại và giải đáp trong thời gian sớm nhất.</p>

        <form @submit.prevent="submitContactQuestion">
          <label v-for="field in publicContactFormFields" :key="field.id">
            <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
            <input :name="field.id" :placeholder="field.placeholder" :required="field.required" />
          </label>

          <label class="message-field">
            <span>Nội dung cần tư vấn *</span>
            <textarea name="message" rows="4" placeholder="Mô tả ngắn gọn câu hỏi hoặc yêu cầu hỗ trợ của bạn..." required />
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

.container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.contact-hero {
  padding: 44px 0;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-card {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

.map-icon {
  width: 60px;
  height: 60px;
  border-radius: 18px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
}

.hero-card h1 {
  margin: 0;
  font-size: clamp(26px, 3.6vw, 38px);
  font-weight: 800;
}

.hero-card p {
  margin: 0;
  color: #475569;
  font-size: 16px;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 6px;
}

.page-body {
  padding: 36px 0 64px;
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
  color: #0D9488;
}

.card-head h2 {
  margin: 0;
  font-size: 17px;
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

.contact-card dl {
  margin: 0;
  display: grid;
  gap: 8px;
}

.contact-card dl div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  font-size: 13.5px;
}

.contact-card dt {
  color: #64748B;
}

.contact-card dd {
  margin: 0;
  font-weight: 700;
  color: #0F172A;
}

.question-form h2 {
  margin: 0 0 6px;
  font-size: 22px;
}

.form-sub {
  margin: 0 0 20px;
  color: #475569;
  font-size: 14.5px;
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
}

.question-form input:focus,
.question-form textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 999px;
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

@media (max-width: 900px) {
  .contact-zones,
  .question-form form {
    grid-template-columns: 1fr;
  }
}
</style>
