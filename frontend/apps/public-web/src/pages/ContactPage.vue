<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import {
  buildPublicContactInfo,
  publicContactFormFields,
  publicContactHours,
  publicContactParkingNote
} from "../components/publicContactV3Model";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

type PublicContactInquiryDraft = {
  fullName: string;
  email: string;
  phone: string;
  topic: string;
  messagePreview: string;
  backendScope: string;
};

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const formStatus = ref("");
const inquiryDraft = ref<PublicContactInquiryDraft | null>(null);

const settings = computed(() => snapshot.value?.settings);
const brandName = computed(() => settings.value?.seoMeta.title || "ClinicOS");
const contactInfo = computed(() => buildPublicContactInfo(settings.value));
const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.getWebsiteSnapshot();
    snapshot.value = result.data;
    source.value = result.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc thong tin lien he.";
  } finally {
    isLoading.value = false;
  }
});

function getFormValue(formData: FormData, key: string): string {
  const value = formData.get(key);
  return typeof value === "string" ? value.trim() : "";
}

function submitContactQuestion(event: Event) {
  const form = event.currentTarget instanceof HTMLFormElement ? event.currentTarget : null;
  const formData = form ? new FormData(form) : new FormData();
  const fullName = getFormValue(formData, "fullName") || "Khach truy cap";
  const email = getFormValue(formData, "email") || "Chua co email";
  const phone = getFormValue(formData, "phone") || "Chua co so dien thoai";
  const topic = getFormValue(formData, "topic") || "Cau hoi chung";
  const message = getFormValue(formData, "message");

  inquiryDraft.value = {
    fullName,
    email,
    phone,
    topic,
    messagePreview: message.length > 96 ? `${message.slice(0, 96)}...` : message || "Chua co noi dung",
    backendScope: "Contact API, captcha verification, CRM handoff và notification delivery vẫn là backend/provider slice sau."
  };
  formStatus.value = `${fullName}: da tao contact inquiry draft local; contact API va notification delivery chua duoc goi.`;
}
</script>

<template>
  <main class="contact-page">
    <nav class="contact-topbar" aria-label="Website navigation">
      <RouterLink to="/" class="brand-link">{{ brandName }} · Lien he</RouterLink>
      <div>
        <RouterLink to="/search">Tim kiem</RouterLink>
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <RouterLink to="/booking">Dat lich</RouterLink>
      </div>
    </nav>

    <section class="map-panel" aria-labelledby="contact-map-title">
      <div>
        <span aria-hidden="true">MAP</span>
        <h1 id="contact-map-title">Ban do phong kham</h1>
        <p>{{ contactInfo.address }}</p>
        <a v-if="contactInfo.mapUrl" :href="contactInfo.mapUrl" target="_blank" rel="noreferrer">Mo Google Maps</a>
      </div>
    </section>

    <p v-if="isLoading" class="load-state">Dang tai thong tin lien he...</p>
    <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>

    <section class="contact-zones" aria-label="Thong tin lien he">
      <article class="contact-card">
        <strong>Dia chi</strong>
        <p>{{ contactInfo.address }}</p>
        <a :href="`tel:${contactInfo.phone}`">Hotline {{ contactInfo.phone }} (24/7)</a>
        <a :href="`mailto:${contactInfo.email}`">{{ contactInfo.email }}</a>
        <span>{{ sourceLabel }}</span>
      </article>

      <article class="contact-card">
        <strong>Gio mo cua</strong>
        <dl>
          <div v-for="item in publicContactHours" :key="item.label">
            <dt>{{ item.label }}</dt>
            <dd>{{ item.value }}</dd>
          </div>
        </dl>
      </article>

      <article class="contact-card">
        <strong>Do xe & tiep can</strong>
        <p>{{ publicContactParkingNote }}</p>
      </article>
    </section>

    <section class="question-form" aria-labelledby="question-title">
      <h2 id="question-title">Gui cau hoi cho chung toi</h2>
      <form @submit.prevent="submitContactQuestion">
        <label v-for="field in publicContactFormFields" :key="field.id">
          <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
          <input :name="field.id" :placeholder="field.placeholder" :required="field.required" />
        </label>
        <label class="message-field">
          <span>Noi dung *</span>
          <textarea name="message" placeholder="Mo ta ngan gon cau hoi cua ban..." required />
        </label>
        <div class="form-footer">
          <span class="recaptcha-box">reCAPTCHA</span>
          <button type="submit">Gui cau hoi</button>
        </div>
        <p v-if="formStatus" role="status" aria-live="polite">{{ formStatus }}</p>

        <section v-if="inquiryDraft" class="contact-inquiry-draft-card" aria-labelledby="contact-inquiry-draft-title">
          <p>Local contact inquiry</p>
          <h3 id="contact-inquiry-draft-title">{{ inquiryDraft.topic }}</h3>
          <span>{{ inquiryDraft.fullName }} · {{ inquiryDraft.email }} · {{ inquiryDraft.phone }}</span>
          <small>{{ inquiryDraft.messagePreview }}</small>
          <strong>{{ inquiryDraft.backendScope }}</strong>
        </section>
      </form>
    </section>
  </main>
</template>

<style scoped>
.contact-page {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.contact-topbar,
.contact-topbar div,
.form-footer {
  display: flex;
  align-items: center;
}

.contact-topbar {
  justify-content: space-between;
  gap: 24px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 6vw, 64px);
}

.brand-link,
.contact-topbar a,
.contact-card a {
  text-decoration: none;
}

.brand-link {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
}

.contact-topbar div {
  gap: 22px;
}

.contact-topbar a {
  color: var(--color-text-secondary);
  font-size: 14px;
  font-weight: 750;
}

.map-panel {
  min-height: 540px;
  display: grid;
  place-items: center;
  background:
    radial-gradient(circle at 50% 42%, color-mix(in srgb, var(--color-brand-accent) 18%, transparent), transparent 30%),
    color-mix(in srgb, var(--color-brand-accent) 10%, var(--color-surface-muted));
  text-align: center;
}

.map-panel div {
  display: grid;
  justify-items: center;
  gap: 12px;
  padding: 24px;
}

.map-panel span {
  width: 58px;
  height: 58px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-weight: 900;
}

.map-panel h1,
.map-panel p,
.question-form h2,
.question-form p,
.contact-card p,
.contact-card dl,
.load-state {
  margin: 0;
}

.map-panel h1 {
  font-size: 28px;
  line-height: 36px;
}

.map-panel p,
.contact-card p,
.contact-card dt,
.contact-card span,
.question-form p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.map-panel a,
.contact-card a {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 850;
}

.load-state {
  padding: 14px clamp(16px, 6vw, 64px) 0;
  font-size: 13px;
  font-weight: 800;
}

.error-state {
  color: var(--color-status-danger);
}

.contact-zones {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 24px;
  padding: 40px clamp(16px, 6vw, 64px) 28px;
}

.contact-card,
.question-form {
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
}

.contact-card {
  display: grid;
  align-content: start;
  gap: 12px;
  min-height: 154px;
  padding: 24px;
}

.contact-card strong,
.question-form h2 {
  font-size: 18px;
}

.contact-card dl {
  display: grid;
  gap: 8px;
}

.contact-card dl div {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 16px;
}

.contact-card dd {
  margin: 0;
  font-size: 13px;
  font-weight: 850;
}

.question-form {
  margin: 0 clamp(16px, 6vw, 64px) 48px;
  padding: 32px;
}

.question-form form {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.question-form h2,
.message-field,
.form-footer,
.question-form p,
.contact-inquiry-draft-card {
  grid-column: 1 / -1;
}

.question-form label {
  display: grid;
  gap: 6px;
}

.question-form label span {
  font-size: 12px;
  font-weight: 850;
}

.question-form input,
.question-form textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  padding: 12px 14px;
  font: inherit;
  font-size: 13px;
}

.question-form textarea {
  min-height: 100px;
  resize: vertical;
}

.form-footer {
  justify-content: space-between;
  gap: 16px;
}

.recaptcha-box {
  width: 220px;
  min-height: 56px;
  display: inline-grid;
  place-items: center;
  border-radius: 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
}

.question-form button {
  min-height: 46px;
  border: 0;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  padding: 0 28px;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.contact-inquiry-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.contact-inquiry-draft-card p,
.contact-inquiry-draft-card h3,
.contact-inquiry-draft-card span,
.contact-inquiry-draft-card small,
.contact-inquiry-draft-card strong {
  margin: 0;
}

.contact-inquiry-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.contact-inquiry-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.contact-inquiry-draft-card span,
.contact-inquiry-draft-card small,
.contact-inquiry-draft-card strong {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.contact-inquiry-draft-card strong {
  color: var(--color-text-primary);
}

@media (max-width: 900px) {
  .contact-topbar {
    align-items: flex-start;
    flex-direction: column;
  }

  .contact-zones,
  .question-form form {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 620px) {
  .contact-topbar div {
    flex-wrap: wrap;
  }

  .map-panel {
    min-height: 420px;
  }

  .form-footer {
    align-items: stretch;
    flex-direction: column;
  }

  .recaptcha-box,
  .question-form button {
    width: 100%;
  }
}
</style>
