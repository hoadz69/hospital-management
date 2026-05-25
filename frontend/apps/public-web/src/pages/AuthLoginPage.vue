<script setup lang="ts">
import { computed, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import {
  publicAuthLoginFormFields,
  publicAuthLoginTrustMetrics,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";
import { storeClinicAdminSession } from "../services/clinicAdminSession";
import { publicIdentityClient } from "../services/publicIdentityClient";

const route = useRoute();
const formValues = ref<Record<string, string>>({
  email: "",
  password: ""
});
const authStatus = ref("");
const authError = ref("");
const isSubmitting = ref(false);
const oauthDraft = ref<{
  provider: string;
  detail: string;
  backendScope: string;
} | null>(null);

const tenantId = computed(() => {
  const fromQuery = readQueryValue(route.query.tenantId);
  return fromQuery ?? import.meta.env.VITE_CLINIC_TENANT_ID ?? "";
});

async function submitLogin() {
  authStatus.value = "";
  authError.value = "";

  if (!tenantId.value) {
    authError.value = "Thieu tenantId cho Clinic Admin login.";
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.clinicAdminLogin({
      tenantId: tenantId.value,
      email: formValues.value.email,
      password: formValues.value.password
    });
    const session = storeClinicAdminSession(response);
    authStatus.value = session
      ? `Dang nhap hop le cho ${response.email}. Phien JWT noi bo da duoc luu tam thoi den ${formatExpiry(session.expiresAtUtc)}.`
      : `Dang nhap hop le cho ${response.email}. Identity Service dang tra ${response.authMode}, chua tao phien JWT production.`;
    formValues.value.password = "";
  } catch (error) {
    authError.value = error instanceof Error
      ? error.message
      : "Khong the dang nhap luc nay.";
  } finally {
    isSubmitting.value = false;
  }
}

function submitGoogleLogin() {
  authStatus.value = "Dang cho OAuth Identity Service. Chua tao phien dang nhap hay token.";
  authError.value = "";
  oauthDraft.value = {
    provider: "Google OAuth",
    detail: "Da ghi nhan login intent local cho provider Google; chua redirect OIDC hay cap token.",
    backendScope:
      "Production OIDC provider selection, callback exchange, refresh token va tenant-scoped audit van la backend/auth slice sau."
  };
}

function readQueryValue(value: unknown): string | null {
  if (typeof value === "string" && value.trim() !== "") {
    return value.trim();
  }

  return null;
}

function formatExpiry(expiresAtUtc: string): string {
  return new Intl.DateTimeFormat("vi-VN", {
    dateStyle: "short",
    timeStyle: "short"
  }).format(new Date(expiresAtUtc));
}
</script>

<template>
  <main class="auth-login-page">
    <section class="brand-panel" aria-labelledby="login-brand-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="brand-copy">
        <p>Clinic SaaS</p>
        <h1 id="login-brand-title">He thong quan ly phong kham thong minh</h1>
        <span>{{ publicAuthRoleRedirectNote }}</span>
      </div>

      <div class="trust-grid" aria-label="Chi so tin cay">
        <article v-for="metric in publicAuthLoginTrustMetrics" :key="metric.label">
          <strong>{{ metric.value }}</strong>
          <span>{{ metric.label }}</span>
        </article>
      </div>
    </section>

    <section class="form-panel" aria-labelledby="login-title">
      <div class="form-shell">
        <RouterLink to="/" class="back-link">Quay lai website</RouterLink>
        <div class="form-heading">
          <p>Chao mung tro lai</p>
          <h2 id="login-title">Dang nhap</h2>
        </div>

        <p v-if="!tenantId" class="auth-status error" role="alert">
          Thieu tenant context. Hay mo lai link dang nhap co tenantId hoac cau hinh tenant local.
        </p>

        <form class="login-form" @submit.prevent="submitLogin">
          <label v-for="field in publicAuthLoginFormFields" :key="field.id" :for="`auth-${field.id}`">
            <span>{{ field.label }}</span>
            <input
              :id="`auth-${field.id}`"
              v-model="formValues[field.id]"
              :name="field.id"
              :type="field.type"
              :autocomplete="field.autocomplete"
              :placeholder="field.placeholder"
              required
              :disabled="isSubmitting"
            />
          </label>

          <RouterLink to="/auth/forgot-password" class="forgot-link">Quen mat khau?</RouterLink>
          <button type="submit" class="primary-action" :disabled="isSubmitting || !tenantId">
            {{ isSubmitting ? "Dang xac thuc..." : "Dang nhap" }}
          </button>
        </form>

        <div class="divider" aria-hidden="true">
          <span></span>
          <small>hoac</small>
          <span></span>
        </div>

        <button type="button" class="oauth-action" @click="submitGoogleLogin">
          Dang nhap voi Google
        </button>

        <p v-if="authStatus" class="auth-status success" role="status" aria-live="polite">{{ authStatus }}</p>
        <p v-if="authError" class="auth-status error" role="alert">{{ authError }}</p>

        <section v-if="oauthDraft" class="oauth-draft-card" aria-labelledby="oauth-draft-title">
          <p>Local OAuth draft</p>
          <h3 id="oauth-draft-title">{{ oauthDraft.provider }}</h3>
          <span>{{ oauthDraft.detail }}</span>
          <small>{{ oauthDraft.backendScope }}</small>
        </section>

        <p class="register-link">
          Chua co tai khoan?
          <RouterLink to="/auth/register">Dang ky ngay</RouterLink>
        </p>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-login-page {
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
.login-form,
.trust-grid article {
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
.forgot-link,
.register-link a {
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

.brand-mark span {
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
.form-heading p,
.form-heading h2,
.auth-status,
.register-link {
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

.brand-copy span {
  max-width: 440px;
  color: color-mix(in srgb, var(--color-on-brand) 78%, transparent);
  font-size: 15px;
  line-height: 24px;
}

.trust-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.trust-grid article {
  gap: var(--space-1);
  border: 1px solid color-mix(in srgb, var(--color-on-brand) 24%, transparent);
  border-radius: var(--radius-card);
  background: color-mix(in srgb, var(--color-on-brand) 12%, transparent);
  padding: var(--space-5);
}

.trust-grid strong {
  font-size: 24px;
}

.trust-grid span {
  color: color-mix(in srgb, var(--color-on-brand) 72%, transparent);
  font-size: 13px;
  font-weight: 750;
}

.form-panel {
  align-items: center;
  justify-items: center;
  padding: clamp(24px, 6vw, 72px);
}

.form-shell {
  width: min(100%, 480px);
  gap: var(--space-6);
}

.back-link,
.forgot-link,
.register-link a {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

.form-heading {
  gap: var(--space-2);
}

.form-heading p,
.register-link,
.auth-status {
  color: var(--color-text-secondary);
  font-size: 15px;
  line-height: 24px;
}

.form-heading h2 {
  font-size: var(--text-headline-size);
  line-height: var(--text-headline-line-height);
}

.login-form {
  gap: var(--space-4);
}

.login-form label {
  display: grid;
  gap: var(--space-2);
}

.login-form label span {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 800;
}

.login-form input {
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

.login-form input:focus-visible,
.primary-action:focus-visible,
.oauth-action:focus-visible,
.back-link:focus-visible,
.forgot-link:focus-visible,
.register-link a:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

.forgot-link {
  justify-self: end;
}

.primary-action,
.oauth-action {
  min-height: 48px;
  border-radius: var(--radius-button);
  font: inherit;
  font-weight: 900;
  cursor: pointer;
}

.primary-action {
  border: 0;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
}

.divider {
  display: grid;
  grid-template-columns: 1fr auto 1fr;
  align-items: center;
  gap: var(--space-3);
  color: var(--color-text-muted);
  font-size: 13px;
}

.divider span {
  height: 1px;
  background: var(--color-border-subtle);
}

.oauth-action {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.auth-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
}

.auth-status.success {
  border-color: color-mix(in srgb, var(--color-status-success) 34%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-success) 10%, var(--color-surface-muted));
  color: var(--color-status-success);
}

.auth-status.error {
  border-color: color-mix(in srgb, var(--color-status-danger) 34%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-danger) 10%, var(--color-surface-muted));
  color: var(--color-status-danger);
}

.oauth-draft-card {
  display: grid;
  gap: var(--space-2);
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-muted));
}

.oauth-draft-card p,
.oauth-draft-card h3,
.oauth-draft-card span,
.oauth-draft-card small {
  margin: 0;
}

.oauth-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 900;
  letter-spacing: 0;
  text-transform: uppercase;
}

.oauth-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.oauth-draft-card span,
.oauth-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.register-link {
  text-align: center;
}

@media (max-width: 860px) {
  .auth-login-page {
    grid-template-columns: 1fr;
  }

  .brand-panel {
    min-height: auto;
    padding: 28px 20px;
  }

  .brand-copy h1 {
    font-size: 30px;
  }

  .trust-grid {
    grid-template-columns: 1fr;
  }

  .form-panel {
    padding: 28px 20px 44px;
  }
}
</style>
