<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import {
  publicAuthForgotPasswordField,
  publicAuthForgotPasswordSecurityNotes,
  publicAuthForgotPasswordStatusMessage
} from "../components/publicAuthForgotPasswordModel";

type PasswordResetDraft = {
  email: string;
  backendScope: string;
};

const email = ref("");
const resetStatus = ref("");
const resetDraft = ref<PasswordResetDraft | null>(null);

function submitPasswordReset() {
  resetDraft.value = {
    email: email.value.trim() || "Chua nhap email",
    backendScope: "Identity password-reset API, setup token, email delivery va audit persistence van la backend/provider slice sau."
  };
  resetStatus.value = publicAuthForgotPasswordStatusMessage;
}
</script>

<template>
  <main class="auth-forgot-page">
    <section class="forgot-card" aria-labelledby="forgot-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="reset-badge" aria-hidden="true">RESET</div>

      <div class="heading-copy">
        <p>Khoi phuc truy cap</p>
        <h1 id="forgot-title">Quen mat khau?</h1>
        <span>Nhap email da dang ky de bat dau quy trinh dat lai mat khau.</span>
      </div>

      <form class="forgot-form" @submit.prevent="submitPasswordReset">
        <label :for="`auth-forgot-${publicAuthForgotPasswordField.id}`">
          <span>{{ publicAuthForgotPasswordField.label }}</span>
          <input
            :id="`auth-forgot-${publicAuthForgotPasswordField.id}`"
            v-model="email"
            :name="publicAuthForgotPasswordField.id"
            :type="publicAuthForgotPasswordField.type"
            :autocomplete="publicAuthForgotPasswordField.autocomplete"
            :placeholder="publicAuthForgotPasswordField.placeholder"
            required
          />
        </label>

        <button type="submit">Gui link dat lai</button>
      </form>

      <p v-if="resetStatus" class="reset-status" role="status" aria-live="polite">{{ resetStatus }}</p>

      <section v-if="resetDraft" class="reset-draft-card" aria-labelledby="reset-draft-title">
        <p>Local password reset draft</p>
        <h2 id="reset-draft-title">{{ resetDraft.email }}</h2>
        <span>{{ resetDraft.backendScope }}</span>
      </section>

      <ul class="security-list" aria-label="Bao mat dat lai mat khau">
        <li v-for="note in publicAuthForgotPasswordSecurityNotes" :key="note">{{ note }}</li>
      </ul>

      <RouterLink to="/auth/login" class="back-link">Quay lai dang nhap</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.auth-forgot-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(24px, 6vw, 72px);
  background:
    linear-gradient(180deg, color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-page)), var(--color-surface-page)),
    var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.forgot-card,
.heading-copy,
.forgot-form,
.security-list {
  display: grid;
}

.forgot-card {
  width: min(100%, 600px);
  justify-items: center;
  gap: var(--space-6);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
  padding: clamp(28px, 5vw, 56px);
  text-align: center;
}

.brand-mark,
.back-link {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: var(--space-3);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
}

.brand-mark span {
  width: 36px;
  height: 36px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
}

.reset-badge {
  width: 64px;
  height: 64px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-accent) 16%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 950;
  letter-spacing: 0;
}

.heading-copy {
  gap: var(--space-2);
  max-width: 440px;
}

.heading-copy p,
.heading-copy h1,
.heading-copy span,
.reset-status,
.security-list {
  margin: 0;
}

.heading-copy p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.heading-copy h1 {
  font-size: 28px;
  line-height: 36px;
}

.heading-copy span,
.reset-status,
.reset-draft-card span,
.security-list {
  color: var(--color-text-secondary);
  font-size: 15px;
  line-height: 24px;
}

.forgot-form {
  width: 100%;
  gap: var(--space-4);
}

.reset-draft-card {
  width: 100%;
  box-sizing: border-box;
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
  text-align: left;
}

.reset-draft-card p,
.reset-draft-card h2,
.reset-draft-card span {
  margin: 0;
}

.reset-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.reset-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.forgot-form label {
  display: grid;
  gap: var(--space-2);
  text-align: left;
}

.forgot-form label span {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 800;
}

.forgot-form input {
  width: 100%;
  box-sizing: border-box;
  min-height: 48px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  padding: 0 var(--space-4);
}

.forgot-form button {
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

.forgot-form input:focus-visible,
.forgot-form button:focus-visible,
.brand-mark:focus-visible,
.back-link:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

.reset-status {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
  text-align: left;
}

.security-list {
  justify-items: start;
  gap: var(--space-2);
  width: 100%;
  padding-left: var(--space-5);
  text-align: left;
}

.back-link {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

@media (max-width: 560px) {
  .auth-forgot-page {
    padding: 20px;
  }

  .forgot-card {
    padding: 28px 20px;
  }
}
</style>
