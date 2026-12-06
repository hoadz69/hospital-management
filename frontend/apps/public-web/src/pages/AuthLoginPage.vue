<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import {
  publicAuthLoginFormFields,
  publicAuthLoginTrustMetrics,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";
import { patientDashboardRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { storeClinicAdminSession } from "../services/clinicAdminSession";
import { storePatientSession } from "../services/patientSession";
import { publicIdentityClient } from "../services/publicIdentityClient";

type LoginTab = "patient" | "clinic-admin";

const route = useRoute();
const router = useRouter();

const activeTab = ref<LoginTab>(resolveInitialTab());
const formValues = ref<Record<string, string>>({
  email: "",
  password: ""
});
const resolvedTenantId = ref<string>(
  readQueryValue(route.query.tenantId)
    ?? import.meta.env.VITE_PUBLIC_TENANT_ID
    ?? import.meta.env.VITE_CLINIC_TENANT_ID
    ?? ""
);
const authStatus = ref("");
const authError = ref("");
const isSubmitting = ref(false);

const tenantId = computed(() => readQueryValue(route.query.tenantId) ?? resolvedTenantId.value);
const redirectTarget = computed(() => {
  const raw = readQueryValue(route.query.redirect);
  return raw && raw.startsWith("/") ? raw : patientDashboardRoutePath;
});

function resolveInitialTab(): LoginTab {
  const tabQuery = readQueryValue(route.query.tab);
  if (tabQuery === "clinic-admin" || tabQuery === "admin") {
    return "clinic-admin";
  }
  return "patient";
}

watch(
  () => route.query.tab,
  () => {
    activeTab.value = resolveInitialTab();
  }
);

function selectTab(tab: LoginTab) {
  activeTab.value = tab;
  authStatus.value = "";
  authError.value = "";
}

async function submitLogin() {
  authStatus.value = "";
  authError.value = "";

  const activeTenantId = tenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = activeTenantId;

  if (!activeTenantId) {
    authError.value = "Thiếu tenantId cho đăng nhập.";
    return;
  }

  isSubmitting.value = true;
  try {
    if (activeTab.value === "patient") {
      const response = await publicIdentityClient.patientLogin(activeTenantId, {
        email: formValues.value.email.trim(),
        password: formValues.value.password
      });
      const session = storePatientSession(response);
      formValues.value.password = "";
      if (session) {
        authStatus.value = `Đăng nhập thành công cho ${session.fullName}. Đang chuyển tới Cổng bệnh nhân...`;
        await router.push(redirectTarget.value);
        return;
      }
      authError.value = "Không nhận được token hợp lệ cho tài khoản bệnh nhân.";
      return;
    }

    const response = await publicIdentityClient.clinicAdminLogin({
      tenantId: activeTenantId,
      email: formValues.value.email.trim(),
      password: formValues.value.password
    });
    const session = storeClinicAdminSession(response);
    authStatus.value = session
      ? `Đăng nhập hợp lệ cho ${response.email}. Phiên JWT nội bộ đã được lưu đến ${formatExpiry(session.expiresAtUtc)}.`
      : `Đăng nhập hợp lệ cho ${response.email}. Identity Service đang trả ${response.authMode}.`;
    formValues.value.password = "";
  } catch (error) {
    authError.value = extractApiErrorMessage(error, "Không thể đăng nhập lúc này. Vui lòng kiểm tra email và mật khẩu.");
  } finally {
    isSubmitting.value = false;
  }
}

onMounted(async () => {
  if (!resolvedTenantId.value) {
    try {
      resolvedTenantId.value = await resolveAuthTenantId(route.query.tenantId);
    } catch {
      // Keep empty; user can see tenant missing alert if still unresolved
    }
  }
});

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
      <RouterLink to="/" class="brand-mark" aria-label="Trang chủ ClinicOS">
        <span aria-hidden="true">+</span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="brand-copy">
        <p>Clinic SaaS · Calm Clinical Care</p>
        <h1 id="login-brand-title">Cổng thông tin sức khỏe & quản trị phòng khám</h1>
        <span>{{ publicAuthRoleRedirectNote }}</span>
      </div>

      <div class="trust-grid" aria-label="Chỉ số tin cậy">
        <article v-for="metric in publicAuthLoginTrustMetrics" :key="metric.label">
          <strong>{{ metric.value }}</strong>
          <span>{{ metric.label }}</span>
        </article>
      </div>
    </section>

    <section class="form-panel" aria-labelledby="login-title">
      <div class="form-shell">
        <RouterLink to="/" class="back-link">← Quay lại website</RouterLink>
        <div class="form-heading">
          <p>Chào mừng trở lại</p>
          <h2 id="login-title">Đăng nhập</h2>
        </div>

        <div class="role-tabs" role="tablist" aria-label="Loại tài khoản đăng nhập">
          <button
            type="button"
            role="tab"
            :aria-selected="activeTab === 'patient'"
            :class="{ active: activeTab === 'patient' }"
            @click="selectTab('patient')"
          >
            Bệnh nhân
          </button>
          <button
            type="button"
            role="tab"
            :aria-selected="activeTab === 'clinic-admin'"
            :class="{ active: activeTab === 'clinic-admin' }"
            @click="selectTab('clinic-admin')"
          >
            Quản trị phòng khám
          </button>
        </div>

        <p v-if="!tenantId" class="auth-status error" role="alert">
          Thiếu tenant context. Hãy mở lại link đăng nhập có tenantId hoặc cấu hình tenant local.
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
              :placeholder="activeTab === 'patient' && field.id === 'email' ? 'benhnhan@email.com' : field.placeholder"
              required
              :disabled="isSubmitting"
            />
          </label>

          <div class="form-links-row">
            <RouterLink
              v-if="activeTab === 'patient'"
              :to="tenantId ? `/auth/verify-otp?purpose=register_verify&tenantId=${encodeURIComponent(tenantId)}` : '/auth/verify-otp'"
              class="forgot-link"
            >
              Xác thực OTP
            </RouterLink>
            <span v-else></span>
            <RouterLink
              :to="tenantId ? `/auth/forgot-password?tenantId=${encodeURIComponent(tenantId)}` : '/auth/forgot-password'"
              class="forgot-link"
            >
              Quên mật khẩu?
            </RouterLink>
          </div>

          <button type="submit" class="primary-action" :disabled="isSubmitting || !tenantId">
            {{
              isSubmitting
                ? "Đang xác thực..."
                : activeTab === "patient"
                  ? "Đăng nhập Cổng bệnh nhân"
                  : "Đăng nhập Quản trị"
            }}
          </button>
        </form>

        <p v-if="authStatus" class="auth-status success" role="status" aria-live="polite">{{ authStatus }}</p>
        <p v-if="authError" class="auth-status error" role="alert">{{ authError }}</p>

        <p v-if="activeTab === 'patient'" class="register-link">
          Chưa có tài khoản bệnh nhân?
          <RouterLink :to="tenantId ? `/auth/register?tenantId=${encodeURIComponent(tenantId)}` : '/auth/register'">
            Đăng ký ngay
          </RouterLink>
        </p>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-login-page {
  display: grid;
  grid-template-columns: minmax(420px, 600px) minmax(0, 1fr);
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
  padding: clamp(32px, 6vw, 64px);
  background: linear-gradient(145deg, #0D7A72, #0F172A);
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
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border: 1px solid rgba(255, 255, 255, 0.35);
  border-radius: var(--radius-button);
  background: rgba(255, 255, 255, 0.16);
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
  color: #5EEAD4;
  font-size: 13px;
  font-weight: 800;
  text-transform: uppercase;
  letter-spacing: 0.06em;
}

.brand-copy h1 {
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: clamp(30px, 3.8vw, 42px);
  line-height: 1.15;
  font-weight: 800;
}

.brand-copy span {
  max-width: 440px;
  color: rgba(255, 255, 255, 0.8);
  font-size: 15px;
  line-height: 24px;
}

.trust-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.trust-grid article {
  gap: var(--space-1);
  border: 1px solid rgba(255, 255, 255, 0.22);
  border-radius: var(--radius-card);
  background: rgba(255, 255, 255, 0.1);
  padding: var(--space-5);
}

.trust-grid strong {
  font-size: 24px;
  color: #5EEAD4;
}

.trust-grid span {
  color: rgba(255, 255, 255, 0.78);
  font-size: 13px;
  font-weight: 700;
}

.form-panel {
  align-items: center;
  justify-items: center;
  padding: clamp(24px, 6vw, 64px);
  background: #F8FAFC;
}

.form-shell {
  width: min(100%, 480px);
  gap: var(--space-5);
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(24px, 4vw, 36px);
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.05);
}

.back-link,
.forgot-link,
.register-link a {
  color: #0D7A72;
  font-size: 14px;
  font-weight: 700;
}

.form-heading {
  gap: 4px;
}

.form-heading p {
  color: #64748B;
  font-size: 14px;
}

.form-heading h2 {
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: 28px;
}

.role-tabs {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 6px;
  padding: 5px;
  background: #F1F5F9;
  border-radius: 12px;
}

.role-tabs button {
  min-height: 40px;
  border: 0;
  border-radius: 9px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.role-tabs button.active {
  background: #FFFFFF;
  color: #0D7A72;
  box-shadow: 0 2px 6px rgba(15, 23, 42, 0.08);
}

.login-form {
  gap: var(--space-4);
}

.login-form label {
  display: grid;
  gap: 6px;
}

.login-form label span {
  color: #334155;
  font-size: 13px;
  font-weight: 700;
}

.login-form input {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  min-height: 46px;
  padding: 0 14px;
}

.form-links-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.primary-action {
  min-height: 48px;
  border: 0;
  border-radius: 12px;
  background: #0D7A72;
  color: #FFFFFF;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.primary-action:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.auth-status {
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 12px 14px;
  font-size: 14px;
  line-height: 20px;
}

.auth-status.success {
  border-color: #86EFAC;
  background: #F0FDF4;
  color: #166534;
}

.auth-status.error {
  border-color: #FCA5A5;
  background: #FEF2F2;
  color: #B91C1C;
}

.register-link {
  text-align: center;
  color: #475569;
  font-size: 14px;
}

@media (max-width: 860px) {
  .auth-login-page {
    grid-template-columns: 1fr;
  }

  .brand-panel {
    padding: 28px 20px;
  }

  .trust-grid {
    grid-template-columns: 1fr;
  }
}
</style>
