<script setup lang="ts">
import { computed, reactive, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import { publicIdentityClient } from "../services/publicIdentityClient";

const route = useRoute();
const form = reactive({
  newPassword: "",
  confirmPassword: ""
});
const isSubmitting = ref(false);
const statusMessage = ref("");
const errorMessage = ref("");
const activatedTenantId = ref("");
const passwordSetupDraft = ref<{
  title: string;
  detail: string;
  tenantId: string;
  loginTarget: string;
  backendScope: string;
} | null>(null);

const tokenId = computed(() => readQueryValue(route.query.tokenId));
const token = computed(() => readQueryValue(route.query.token));
const hasToken = computed(() => Boolean(tokenId.value && token.value));

async function submitPasswordSetup() {
  statusMessage.value = "";
  errorMessage.value = "";
  passwordSetupDraft.value = null;

  if (!hasToken.value) {
    errorMessage.value = "Link dat mat khau thieu token hoac da bi cat ngan.";
    passwordSetupDraft.value = {
      title: "Missing setup token",
      detail: "Public password setup route can tokenId va token tu invite email moi nhat.",
      tenantId: "Chua xac dinh",
      loginTarget: "/auth/login",
      backendScope:
        "Identity invite email delivery, token TTL/rotation audit va expired-token recovery van la backend/provider scope sau."
    };
    return;
  }

  if (form.newPassword.length < 8) {
    errorMessage.value = "Mat khau moi can toi thieu 8 ky tu.";
    passwordSetupDraft.value = {
      title: "Password validation draft",
      detail: "Mat khau moi bi chan tai UI vi ngan hon 8 ky tu.",
      tenantId: "Chua kich hoat",
      loginTarget: "/auth/login",
      backendScope:
        "Identity Service van validate password policy that khi submit; advanced password policy/provider audit la scope sau."
    };
    return;
  }

  if (form.newPassword !== form.confirmPassword) {
    errorMessage.value = "Nhap lai mat khau chua khop.";
    passwordSetupDraft.value = {
      title: "Password confirmation draft",
      detail: "Nhap lai mat khau khong khop nen UI khong goi Identity API.",
      tenantId: "Chua kich hoat",
      loginTarget: "/auth/login",
      backendScope:
        "Identity Service password setup API van la source of truth; retry telemetry/audit la scope sau."
    };
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.completePasswordSetup({
      tokenId: tokenId.value!,
      token: token.value!,
      newPassword: form.newPassword
    });
    statusMessage.value = response.status === "active"
      ? "Tai khoan Clinic Admin da duoc kich hoat. Ban co the quay lai man hinh dang nhap."
      : `Identity Service da ghi nhan trang thai ${response.status}.`;
    activatedTenantId.value = response.tenantId;
    passwordSetupDraft.value = {
      title: response.status === "active" ? "Clinic Admin activated" : `Identity status ${response.status}`,
      detail: "Identity Service da redeem token va tra ve tenant de quay lai login.",
      tenantId: response.tenantId,
      loginTarget: `/auth/login?tenantId=${encodeURIComponent(response.tenantId)}`,
      backendScope:
        "OIDC provider handoff, refresh-token issuance, invite completion audit va post-activation notification van la backend/provider scope sau."
    };
    form.newPassword = "";
    form.confirmPassword = "";
  } catch (error) {
    errorMessage.value = error instanceof Error
      ? error.message
      : "Khong the hoan tat dat mat khau luc nay.";
    passwordSetupDraft.value = {
      title: "Password setup failed",
      detail: errorMessage.value,
      tenantId: "Chua kich hoat",
      loginTarget: "/auth/login",
      backendScope:
        "Expired-token recovery, resend invite va provider notification handoff van la Identity backend/provider scope sau."
    };
  } finally {
    isSubmitting.value = false;
  }
}

function readQueryValue(value: unknown): string | null {
  if (typeof value === "string" && value.trim() !== "") {
    return value.trim();
  }

  return null;
}

const loginRoute = computed(() => ({
  path: "/auth/login",
  query: activatedTenantId.value ? { tenantId: activatedTenantId.value } : {}
}));
</script>

<template>
  <main class="password-setup-page">
    <section class="setup-card" aria-labelledby="password-setup-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="heading-copy">
        <p>Clinic Admin invite</p>
        <h1 id="password-setup-title">Dat mat khau dau tien</h1>
        <span>Hoan tat kich hoat tai khoan quan tri phong kham tu link moi.</span>
      </div>

      <p v-if="!hasToken" class="setup-status error" role="alert">
        Link dat mat khau thieu token. Hay mo lai dung link trong email moi nhat.
      </p>

      <form class="setup-form" @submit.prevent="submitPasswordSetup">
        <label for="password-setup-new">
          <span>Mat khau moi</span>
          <input
            id="password-setup-new"
            v-model="form.newPassword"
            type="password"
            name="newPassword"
            autocomplete="new-password"
            minlength="8"
            required
            :disabled="isSubmitting"
          />
        </label>

        <label for="password-setup-confirm">
          <span>Nhap lai mat khau</span>
          <input
            id="password-setup-confirm"
            v-model="form.confirmPassword"
            type="password"
            name="confirmPassword"
            autocomplete="new-password"
            minlength="8"
            required
            :disabled="isSubmitting"
          />
        </label>

        <button type="submit" :disabled="isSubmitting || !hasToken">
          {{ isSubmitting ? "Dang kich hoat..." : "Kich hoat tai khoan" }}
        </button>
      </form>

      <p v-if="statusMessage" class="setup-status success" role="status" aria-live="polite">
        {{ statusMessage }}
      </p>
      <p v-if="errorMessage" class="setup-status error" role="alert">{{ errorMessage }}</p>

      <section
        v-if="passwordSetupDraft"
        class="setup-draft-card"
        aria-labelledby="password-setup-draft-title"
      >
        <p>Local password setup draft</p>
        <h2 id="password-setup-draft-title">{{ passwordSetupDraft.title }}</h2>
        <span>{{ passwordSetupDraft.detail }}</span>
        <small>Tenant: {{ passwordSetupDraft.tenantId }} · Login: {{ passwordSetupDraft.loginTarget }}</small>
        <strong>{{ passwordSetupDraft.backendScope }}</strong>
      </section>

      <RouterLink :to="loginRoute" class="back-link">Quay lai dang nhap</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.password-setup-page {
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

.setup-card,
.heading-copy,
.setup-form {
  display: grid;
}

.setup-card {
  width: min(100%, 560px);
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

.heading-copy {
  gap: var(--space-2);
  max-width: 440px;
}

.heading-copy p,
.heading-copy h1,
.heading-copy span,
.setup-status {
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
.setup-status {
  color: var(--color-text-secondary);
  font-size: 15px;
  line-height: 24px;
}

.setup-form {
  width: 100%;
  gap: var(--space-4);
}

.setup-form label {
  display: grid;
  gap: var(--space-2);
  text-align: left;
}

.setup-form label span {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 800;
}

.setup-form input {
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

.setup-form button {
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

.setup-form button:disabled,
.setup-form input:disabled {
  cursor: not-allowed;
  opacity: 0.68;
}

.setup-form input:focus-visible,
.setup-form button:focus-visible,
.brand-mark:focus-visible,
.back-link:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

.setup-status {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
  text-align: left;
}

.setup-status.success {
  border-color: color-mix(in srgb, var(--color-status-success) 42%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
}

.setup-status.error {
  border-color: color-mix(in srgb, var(--color-status-danger) 42%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-danger) 10%, var(--color-surface-elevated));
}

.setup-draft-card {
  width: 100%;
  box-sizing: border-box;
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
  text-align: left;
}

.setup-draft-card p,
.setup-draft-card h2,
.setup-draft-card span,
.setup-draft-card small,
.setup-draft-card strong {
  margin: 0;
}

.setup-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.setup-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
}

.setup-draft-card span,
.setup-draft-card small,
.setup-draft-card strong {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.setup-draft-card strong {
  color: var(--color-text-primary);
}

.back-link {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

@media (max-width: 560px) {
  .password-setup-page {
    padding: 20px;
  }

  .setup-card {
    padding: 28px 20px;
  }
}
</style>
