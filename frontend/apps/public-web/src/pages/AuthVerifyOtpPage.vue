<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import {
  publicAuthVerifyOtpActions,
  publicAuthVerifyOtpDigits,
  publicAuthVerifyOtpRecipient,
  publicAuthVerifyOtpStatusMessages
} from "../components/publicAuthVerifyOtpModel";

type OtpActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const otpDigits = ref<string[]>([...publicAuthVerifyOtpDigits]);
const otpStatus = ref("");
const otpActionDraft = ref<OtpActionDraft | null>(null);

function updateDigit(index: number, value: string) {
  otpDigits.value[index] = value.replace(/\D/g, "").slice(0, 1);
}

function submitOtp() {
  otpActionDraft.value = {
    label: "Local OTP confirmation",
    title: otpDigits.value.join(""),
    detail: `Recipient ${publicAuthVerifyOtpRecipient}.`,
    backendScope: "Identity OTP verify API, session issue va audit persistence van la backend slice sau."
  };
  otpStatus.value = publicAuthVerifyOtpStatusMessages.confirm;
}

function handleSecondaryAction(actionId: "resend" | "email") {
  otpActionDraft.value = {
    label: actionId === "resend" ? "Local OTP resend" : "Local email fallback",
    title: publicAuthVerifyOtpStatusMessages[actionId],
    detail: `Recipient ${publicAuthVerifyOtpRecipient}.`,
    backendScope: "OTP resend/email fallback provider delivery van la Identity/provider slice sau."
  };
  otpStatus.value = publicAuthVerifyOtpStatusMessages[actionId];
}
</script>

<template>
  <main class="auth-otp-page">
    <section class="otp-card" aria-labelledby="otp-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="otp-badge" aria-hidden="true">OTP</div>

      <div class="heading-copy">
        <p>Bao mat tai khoan</p>
        <h1 id="otp-title">Xac thuc OTP</h1>
        <span>Ma da gui den {{ publicAuthVerifyOtpRecipient }}</span>
      </div>

      <form class="otp-form" @submit.prevent="submitOtp">
        <fieldset>
          <legend>Nhap ma xac thuc gom 6 chu so</legend>
          <div class="otp-grid">
            <input
              v-for="(_, index) in otpDigits"
              :key="index"
              :value="otpDigits[index]"
              :aria-label="`Chu so OTP ${index + 1}`"
              inputmode="numeric"
              autocomplete="one-time-code"
              maxlength="1"
              @input="updateDigit(index, ($event.target as HTMLInputElement).value)"
            />
          </div>
        </fieldset>

        <button type="submit">Xac nhan</button>
      </form>

      <div class="secondary-actions" aria-label="Tuy chon xac thuc OTP">
        <button
          v-for="action in publicAuthVerifyOtpActions"
          :key="action.id"
          type="button"
          @click="handleSecondaryAction(action.id)"
        >
          <span>{{ action.label }}</span>
          <small>{{ action.helper }}</small>
        </button>
      </div>

      <p v-if="otpStatus" class="otp-status" role="status" aria-live="polite">{{ otpStatus }}</p>

      <section v-if="otpActionDraft" class="otp-draft-card" aria-labelledby="otp-draft-title">
        <p>{{ otpActionDraft.label }}</p>
        <h2 id="otp-draft-title">{{ otpActionDraft.title }}</h2>
        <span>{{ otpActionDraft.detail }}</span>
        <small>{{ otpActionDraft.backendScope }}</small>
      </section>

      <RouterLink to="/auth/login" class="back-link">Quay lai dang nhap</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.auth-otp-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(24px, 6vw, 72px);
  background:
    linear-gradient(180deg, color-mix(in srgb, var(--color-brand-accent) 10%, var(--color-surface-page)), var(--color-surface-page)),
    var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.otp-card,
.heading-copy,
.otp-form,
.secondary-actions {
  display: grid;
}

.otp-card {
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

.otp-badge {
  width: 64px;
  height: 64px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 14%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-size: 14px;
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
.otp-status,
.otp-form fieldset,
.otp-form legend,
.secondary-actions small {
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
.otp-status,
.otp-draft-card span,
.otp-draft-card small,
.otp-form legend,
.secondary-actions small {
  color: var(--color-text-secondary);
  font-size: 15px;
  line-height: 24px;
}

.otp-form {
  width: 100%;
  gap: var(--space-4);
}

.otp-form fieldset {
  display: grid;
  gap: var(--space-4);
  width: 100%;
  min-inline-size: 0;
  border: 0;
  padding: 0;
}

.otp-grid {
  display: grid;
  grid-template-columns: repeat(6, 44px);
  justify-content: center;
  gap: var(--space-3);
}

.otp-grid input {
  width: 44px;
  height: 56px;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 22px;
  font-weight: 900;
  text-align: center;
}

.otp-form button,
.secondary-actions button {
  font: inherit;
  cursor: pointer;
}

.otp-form button {
  min-height: 48px;
  border: 0;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  font-weight: 900;
}

.secondary-actions {
  width: 100%;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.secondary-actions button {
  display: grid;
  gap: var(--space-1);
  min-height: 72px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  padding: var(--space-3);
  text-align: left;
}

.secondary-actions span {
  color: var(--color-brand-primary);
  font-weight: 900;
}

.otp-status {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
  text-align: left;
}

.otp-draft-card {
  width: 100%;
  box-sizing: border-box;
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
  text-align: left;
}

.otp-draft-card p,
.otp-draft-card h2,
.otp-draft-card span,
.otp-draft-card small {
  margin: 0;
}

.otp-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.otp-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.back-link {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

.otp-grid input:focus-visible,
.otp-form button:focus-visible,
.secondary-actions button:focus-visible,
.brand-mark:focus-visible,
.back-link:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 560px) {
  .auth-otp-page {
    padding: 20px;
  }

  .otp-card {
    padding: 28px 20px;
  }

  .otp-grid {
    gap: var(--space-2);
  }

  .secondary-actions {
    grid-template-columns: 1fr;
  }
}
</style>
