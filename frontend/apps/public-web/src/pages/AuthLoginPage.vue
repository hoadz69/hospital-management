<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import {
  publicAuthLoginFormFields,
  publicAuthLoginTrustMetrics,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";

const formValues = ref<Record<string, string>>({
  email: "",
  password: ""
});
const authStatus = ref("");

function submitLogin() {
  authStatus.value = "Dang cho Identity Service. Chua tao phien dang nhap hay chuyen trang.";
}

function submitGoogleLogin() {
  authStatus.value = "Dang cho OAuth Identity Service. Chua tao phien dang nhap hay token.";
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
            />
          </label>

          <RouterLink to="/auth/forgot-password" class="forgot-link">Quen mat khau?</RouterLink>
          <button type="submit" class="primary-action">Dang nhap</button>
        </form>

        <div class="divider" aria-hidden="true">
          <span></span>
          <small>hoac</small>
          <span></span>
        </div>

        <button type="button" class="oauth-action" @click="submitGoogleLogin">
          Dang nhap voi Google
        </button>

        <p v-if="authStatus" class="auth-status" role="status" aria-live="polite">{{ authStatus }}</p>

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
