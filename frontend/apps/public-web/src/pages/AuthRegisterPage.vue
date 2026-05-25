<script setup lang="ts">
import { computed, ref } from "vue";
import { RouterLink } from "vue-router";
import {
  publicAuthRegisterFields,
  publicAuthRegisterPlanChip,
  publicAuthRegisterTrustNotes
} from "../components/publicAuthRegisterModel";

type RegisterDraft = {
  fullName: string;
  email: string;
  phone: string;
  clinicName: string;
  acceptedTerms: boolean;
  backendScope: string;
};

const formValues = ref<Record<string, string>>({
  fullName: "",
  email: "",
  phone: "",
  password: "",
  confirmPassword: "",
  clinicName: ""
});
const acceptedTerms = ref(false);
const registerStatus = ref("");
const registerDraft = ref<RegisterDraft | null>(null);

const requiredFields = computed(() => publicAuthRegisterFields.filter((field) => field.required).length);

function submitRegister() {
  registerDraft.value = {
    fullName: formValues.value.fullName.trim() || "Chua nhap ho ten",
    email: formValues.value.email.trim() || "Chua nhap email",
    phone: formValues.value.phone.trim() || "Chua nhap so dien thoai",
    clinicName: formValues.value.clinicName.trim() || "Chua nhap ten phong kham",
    acceptedTerms: acceptedTerms.value,
    backendScope: "Identity registration, tenant provisioning, email verify va onboarding session van la backend/provider slice sau."
  };
  registerStatus.value =
    "Dang cho Identity Service. Chua tao tenant, phien dang nhap, email verify hay chuyen trang.";
}
</script>

<template>
  <main class="auth-register-page">
    <section class="brand-panel" aria-labelledby="register-brand-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="brand-copy">
        <p>Clinic onboarding</p>
        <h1 id="register-brand-title">Tao tai khoan moi trong 2 phut</h1>
        <span>{{ publicAuthRegisterPlanChip }} cho phong kham moi, khong can cau hinh thanh toan truoc.</span>
      </div>

      <div class="trust-list" aria-label="Dieu kien kich hoat">
        <article v-for="note in publicAuthRegisterTrustNotes" :key="note">
          <span aria-hidden="true"></span>
          <p>{{ note }}</p>
        </article>
      </div>
    </section>

    <section class="form-panel" aria-labelledby="register-title">
      <div class="form-shell">
        <RouterLink to="/" class="back-link">Quay lai website</RouterLink>
        <div class="form-heading">
          <p>{{ publicAuthRegisterPlanChip }}</p>
          <h2 id="register-title">Dang ky tai khoan</h2>
        </div>

        <form class="register-form" @submit.prevent="submitRegister">
          <div class="field-grid">
            <label v-for="field in publicAuthRegisterFields" :key="field.id" :for="`auth-register-${field.id}`">
              <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
              <input
                :id="`auth-register-${field.id}`"
                v-model="formValues[field.id]"
                :name="field.id"
                :type="field.type"
                :autocomplete="field.autocomplete"
                :placeholder="field.placeholder"
                :required="field.required"
              />
            </label>
          </div>

          <label class="terms-row">
            <input v-model="acceptedTerms" type="checkbox" required />
            <span>Dong y Dieu khoan va Chinh sach bao mat</span>
          </label>

          <button type="submit" class="primary-action">Tao tai khoan</button>
        </form>

        <p class="form-note">{{ requiredFields }} truong bat buoc duoc chuan bi cho Identity Service.</p>
        <p v-if="registerStatus" class="register-status" role="status" aria-live="polite">{{ registerStatus }}</p>

        <section v-if="registerDraft" class="register-draft-card" aria-labelledby="register-draft-title">
          <p>Local registration draft</p>
          <h3 id="register-draft-title">{{ registerDraft.clinicName }}</h3>
          <span>{{ registerDraft.fullName }} · {{ registerDraft.email }} · {{ registerDraft.phone }}</span>
          <small>Terms: {{ registerDraft.acceptedTerms ? "accepted" : "not accepted" }}</small>
          <strong>{{ registerDraft.backendScope }}</strong>
        </section>

        <p class="login-link">
          Da co tai khoan?
          <RouterLink to="/auth/login">Dang nhap</RouterLink>
        </p>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-register-page {
  display: grid;
  grid-template-columns: minmax(420px, 640px) minmax(0, 1fr);
  min-height: 100vh;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.brand-panel,
.form-panel,
.brand-copy,
.form-shell,
.form-heading,
.register-form,
.trust-list,
.trust-list article,
.field-grid label {
  display: grid;
}

.brand-panel {
  align-content: space-between;
  gap: var(--space-10);
  padding: clamp(32px, 6vw, 72px);
  background:
    linear-gradient(145deg, var(--color-brand-primary), color-mix(in srgb, var(--color-brand-primary) 82%, var(--color-admin-sidebar))),
    var(--color-brand-primary);
  color: var(--color-on-brand);
}

.brand-mark,
.back-link,
.login-link a {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: var(--space-3);
  width: fit-content;
  color: var(--color-on-brand);
  font-size: 18px;
  font-weight: 900;
}

.brand-mark > span {
  width: 36px;
  height: 36px;
  border: 1px solid color-mix(in srgb, var(--color-on-brand) 42%, transparent);
  border-radius: var(--radius-button);
  background: color-mix(in srgb, var(--color-on-brand) 18%, transparent);
}

.brand-copy {
  gap: var(--space-4);
  max-width: 520px;
}

.brand-copy p,
.brand-copy h1,
.brand-copy span,
.trust-list p,
.form-heading p,
.form-heading h2,
.form-note,
.register-status,
.register-draft-card p,
.register-draft-card h3,
.register-draft-card span,
.register-draft-card small,
.register-draft-card strong,
.login-link {
  margin: 0;
}

.brand-copy p {
  font-size: 14px;
  font-weight: 850;
  text-transform: uppercase;
}

.brand-copy h1 {
  font-size: clamp(34px, 4vw, var(--text-display-size));
  line-height: 1.12;
  font-weight: var(--text-display-weight);
}

.brand-copy span,
.trust-list p {
  color: color-mix(in srgb, var(--color-on-brand) 78%, transparent);
  font-size: 15px;
  line-height: 24px;
}

.trust-list {
  gap: var(--space-4);
}

.trust-list article {
  grid-template-columns: auto minmax(0, 1fr);
  align-items: start;
  gap: var(--space-3);
  border: 1px solid color-mix(in srgb, var(--color-on-brand) 24%, transparent);
  border-radius: var(--radius-card);
  background: color-mix(in srgb, var(--color-on-brand) 12%, transparent);
  padding: var(--space-5);
}

.trust-list article > span {
  width: 12px;
  height: 12px;
  margin-top: 6px;
  border-radius: var(--radius-pill);
  background: var(--color-brand-accent);
}

.form-panel {
  align-items: center;
  justify-items: center;
  padding: clamp(24px, 6vw, 72px);
}

.form-shell {
  width: min(100%, 560px);
  gap: var(--space-6);
}

.back-link,
.login-link a {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

.form-heading {
  gap: var(--space-2);
}

.form-heading p,
.form-note,
.register-status,
.register-draft-card span,
.register-draft-card small,
.register-draft-card strong,
.login-link {
  color: var(--color-text-secondary);
  font-size: 15px;
  line-height: 24px;
}

.form-heading h2 {
  font-size: var(--text-headline-size);
  line-height: var(--text-headline-line-height);
}

.register-form {
  gap: var(--space-4);
}

.field-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.field-grid label {
  gap: var(--space-2);
}

.field-grid label:last-child {
  grid-column: 1 / -1;
}

.field-grid span,
.terms-row span {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 800;
}

.field-grid input {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  min-height: 48px;
  padding: 0 var(--space-4);
}

.terms-row {
  display: flex;
  align-items: center;
  gap: var(--space-3);
}

.terms-row input {
  width: 18px;
  height: 18px;
  accent-color: var(--color-brand-primary);
}

.field-grid input:focus-visible,
.terms-row input:focus-visible,
.primary-action:focus-visible,
.back-link:focus-visible,
.login-link a:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

.primary-action {
  min-height: 48px;
  border: 0;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  font: inherit;
  font-weight: 900;
  cursor: pointer;
}

.register-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
}

.register-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.register-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.register-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.register-draft-card span,
.register-draft-card small,
.register-draft-card strong {
  font-size: 12px;
  line-height: 18px;
}

.register-draft-card strong {
  color: var(--color-text-primary);
}

.login-link {
  text-align: center;
}

@media (max-width: 860px) {
  .auth-register-page {
    grid-template-columns: 1fr;
  }

  .brand-panel {
    padding: 28px 20px;
  }

  .brand-copy h1 {
    font-size: 30px;
  }

  .form-panel {
    padding: 28px 20px 44px;
  }

  .field-grid {
    grid-template-columns: 1fr;
  }
}
</style>
