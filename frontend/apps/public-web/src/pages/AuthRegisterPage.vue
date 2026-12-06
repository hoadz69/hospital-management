<script setup lang="ts">
import type { PatientRegisterResponse } from "@clinic-saas/shared-types";
import { ArrowRight, BookHeart, Calendar, CheckCircle2, HeartPulse } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  publicAuthRegisterFields,
  publicAuthRegisterPlanChip,
  publicAuthRegisterTrustNotes
} from "../components/publicAuthRegisterModel";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { publicIdentityClient } from "../services/publicIdentityClient";

const route = useRoute();
const formValues = ref<Record<string, string>>({
  fullName: "",
  email: "",
  phone: "",
  password: "",
  confirmPassword: ""
});
const acceptedTerms = ref(false);
const registerStatus = ref("");
const registerError = ref("");
const isSubmitting = ref(false);
const registerResult = ref<PatientRegisterResponse | null>(null);
const resolvedTenantId = ref<string>(
  (typeof route.query.tenantId === "string" ? route.query.tenantId.trim() : "")
    || import.meta.env.VITE_PUBLIC_TENANT_ID
    || import.meta.env.VITE_CLINIC_TENANT_ID
    || ""
);

const patientFields = computed(() =>
  publicAuthRegisterFields.filter((field) => field.id !== "clinicName")
);

const verifyOtpLink = computed(() => {
  if (!registerResult.value) {
    return "/auth/verify-otp";
  }
  const params = new URLSearchParams({
    purpose: "register_verify",
    email: registerResult.value.email
  });
  if (registerResult.value.devSandboxOtp) {
    params.set("otp", registerResult.value.devSandboxOtp);
  }
  if (resolvedTenantId.value) {
    params.set("tenantId", resolvedTenantId.value);
  }
  return `/auth/verify-otp?${params.toString()}`;
});

async function submitRegister() {
  registerStatus.value = "";
  registerError.value = "";

  const password = formValues.value.password ?? "";
  const confirmPassword = formValues.value.confirmPassword ?? "";
  if (password.length < 8) {
    registerError.value = "Mật khẩu phải có ít nhất 8 ký tự.";
    return;
  }
  if (password !== confirmPassword) {
    registerError.value = "Mật khẩu xác nhận chưa khớp.";
    return;
  }

  const tenantId = resolvedTenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = tenantId;
  if (!tenantId) {
    registerError.value = "Không xác định được phòng khám hiện tại. Vui lòng quay lại trang chủ và thử lại.";
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.patientRegister(tenantId, {
      fullName: formValues.value.fullName.trim(),
      email: formValues.value.email.trim(),
      phone: formValues.value.phone.trim() || null,
      password
    });
    registerResult.value = response;
    registerStatus.value = `Đã tạo tài khoản cho ${response.email}. Vui lòng nhập mã OTP 6 chữ số để kích hoạt Sổ khám bệnh.`;
  } catch (error) {
    registerError.value = extractApiErrorMessage(error, "Không thể đăng ký tài khoản lúc này. Vui lòng thử lại.");
  } finally {
    isSubmitting.value = false;
  }
}

onMounted(async () => {
  if (!resolvedTenantId.value) {
    try {
      resolvedTenantId.value = await resolveAuthTenantId(route.query.tenantId);
    } catch {
      // Giữ trạng thái an toàn
    }
  }
});
</script>

<template>
  <main class="auth-register-page">
    <section class="brand-panel" aria-labelledby="register-brand-title">
      <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
        <span aria-hidden="true">
          <HeartPulse :size="20" :stroke-width="2" />
        </span>
        <strong>Phòng khám Đa khoa An Tâm</strong>
      </RouterLink>

      <div class="brand-copy">
        <span class="brand-pill">
          <BookHeart :size="15" :stroke-width="2" aria-hidden="true" />
          {{ publicAuthRegisterPlanChip }}
        </span>
        <h1 id="register-brand-title">Đăng ký Sổ khám bệnh điện tử</h1>
        <p>
          Sổ khám bệnh điện tử dành cho bệnh nhân muốn xem kết quả xét nghiệm, đơn thuốc, đổi/hủy lịch hẹn hoặc nhắn tin bác sĩ.
        </p>
      </div>

      <div class="trust-list" aria-label="Quyền lợi Sổ khám bệnh">
        <article v-for="note in publicAuthRegisterTrustNotes" :key="note">
          <CheckCircle2 :size="18" :stroke-width="2" aria-hidden="true" />
          <p>{{ note }}</p>
        </article>
      </div>
    </section>

    <section class="form-panel" aria-labelledby="register-title">
      <div class="form-wrapper">
        <PublicPageBreadcrumb
          :back-to="homeRoutePath"
          back-label="Quay lại Trang chủ"
          :items="[
            { label: 'Trang chủ', to: homeRoutePath },
            { label: 'Sổ khám bệnh', to: '/auth/login?tab=patient' },
            { label: 'Đăng ký tài khoản' }
          ]"
          compact
        />

        <aside class="quick-booking-callout">
          <p>
            <strong>Chỉ cần đặt lịch khám mới?</strong> Bạn không cần đăng ký tài khoản.
          </p>
          <RouterLink :to="bookingRoutePath" class="callout-btn">
            <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay — Không cần đăng nhập</span>
          </RouterLink>
        </aside>

        <div class="form-shell">
          <div class="form-heading">
            <p>Đăng ký Sổ khám bệnh</p>
            <h2 id="register-title">Tạo tài khoản bệnh nhân</h2>
          </div>

          <form class="register-form" @submit.prevent="submitRegister">
            <div class="field-grid">
              <label v-for="field in patientFields" :key="field.id" :for="`auth-register-${field.id}`">
                <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
                <input
                  :id="`auth-register-${field.id}`"
                  v-model="formValues[field.id]"
                  :name="field.id"
                  :type="field.type"
                  :autocomplete="field.autocomplete"
                  :placeholder="field.placeholder"
                  :required="field.required"
                  :disabled="isSubmitting"
                />
              </label>
            </div>

            <label class="terms-row">
              <input v-model="acceptedTerms" type="checkbox" required :disabled="isSubmitting" />
              <span>Tôi đồng ý với Điều khoản sử dụng và Chính sách bảo mật dữ liệu y tế</span>
            </label>

            <button type="submit" class="primary-action" :disabled="isSubmitting">
              {{ isSubmitting ? "Đang tạo tài khoản..." : "Đăng ký & Nhận mã OTP" }}
            </button>
          </form>

          <p v-if="registerStatus" class="register-status success" role="status" aria-live="polite">{{ registerStatus }}</p>
          <p v-if="registerError" class="register-status error" role="alert">{{ registerError }}</p>

          <section v-if="registerResult" class="sandbox-otp-banner" aria-labelledby="sandbox-otp-title">
            <div class="banner-head">
              <span>XÁC THỰC OTP</span>
              <small>Hết hạn lúc {{ new Date(registerResult.expiresAtUtc).toLocaleTimeString("vi-VN") }}</small>
            </div>
            <h3 id="sandbox-otp-title">
              {{
                registerResult.devSandboxOtp
                  ? `Mã OTP dùng thử: ${registerResult.devSandboxOtp}`
                  : `Đã gửi mã OTP tới ${registerResult.email}`
              }}
            </h3>
            <p>Email đăng ký: <strong>{{ registerResult.email }}</strong></p>
            <RouterLink :to="verifyOtpLink" class="otp-continue-btn">
              <span>Nhập OTP xác thực ngay</span>
              <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </section>

          <p class="login-link">
            Đã có tài khoản Sổ khám bệnh?
            <RouterLink to="/auth/login?tab=patient">Đăng nhập ngay</RouterLink>
          </p>
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-register-page {
  display: grid;
  grid-template-columns: minmax(380px, 540px) minmax(0, 1fr);
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.brand-panel {
  display: grid;
  align-content: space-between;
  gap: 28px;
  padding: clamp(28px, 5vw, 52px);
  background: linear-gradient(150deg, #0F766E 0%, #0D9488 48%, #0F172A 100%);
  color: #FFFFFF;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #FFFFFF;
  font-size: 16.5px;
  font-weight: 700;
  text-decoration: none;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 38px;
  height: 38px;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.16);
  border: 1px solid rgba(255, 255, 255, 0.28);
}

.brand-pill {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  color: #CCFBF1;
  font-size: 12.5px;
  font-weight: 700;
  margin-bottom: 10px;
}

.brand-copy h1 {
  margin: 0 0 12px;
  font-size: clamp(26px, 3.4vw, 36px);
  line-height: 1.25;
  font-weight: 800;
}

.brand-copy p {
  margin: 0;
  color: rgba(255, 255, 255, 0.86);
  font-size: 14.5px;
  line-height: 1.65;
}

.trust-list {
  display: grid;
  gap: 12px;
}

.trust-list article {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 14px;
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.18);
}

.trust-list svg {
  color: #99F6E4;
  flex-shrink: 0;
  margin-top: 2px;
}

.trust-list p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.5;
}

.form-panel {
  display: grid;
  place-items: center;
  padding: clamp(24px, 5vw, 48px);
}

.form-wrapper {
  width: min(100%, 560px);
  display: grid;
  gap: 16px;
}

.quick-booking-callout {
  background: #F0FDFA;
  border: 1px solid #5EEAD4;
  border-radius: 16px;
  padding: 16px 18px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.quick-booking-callout p {
  margin: 0;
  font-size: 13.5px;
  color: #334155;
}

.quick-booking-callout strong {
  color: #0F766E;
}

.callout-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  min-height: 38px;
  padding: 0 14px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.form-shell {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(24px, 4vw, 34px);
  display: grid;
  gap: 18px;
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.05);
}

.form-heading p {
  margin: 0 0 4px;
  color: #0D9488;
  font-size: 12.5px;
  font-weight: 700;
  text-transform: uppercase;
}

.form-heading h2 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
}

.register-form {
  display: grid;
  gap: 16px;
}

.field-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.field-grid label {
  display: grid;
  gap: 6px;
}

.field-grid label:first-child {
  grid-column: 1 / -1;
}

.field-grid span,
.terms-row span {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.field-grid input {
  width: 100%;
  box-sizing: border-box;
  min-height: 44px;
  padding: 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
}

.field-grid input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.terms-row {
  display: flex;
  align-items: center;
  gap: 10px;
}

.primary-action {
  min-height: 48px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 15px;
  font-weight: 700;
  cursor: pointer;
}

.register-status {
  margin: 0;
  padding: 12px 14px;
  border-radius: 12px;
  font-size: 13.5px;
}

.register-status.success {
  background: #F0FDF4;
  border: 1px solid #86EFAC;
  color: #166534;
}

.register-status.error {
  background: #FEF2F2;
  border: 1px solid #FCA5A5;
  color: #B91C1C;
}

.sandbox-otp-banner {
  background: #F0FDFA;
  border: 1px solid #5EEAD4;
  border-radius: 14px;
  padding: 16px 18px;
  display: grid;
  gap: 8px;
}

.banner-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.banner-head span {
  padding: 3px 10px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 700;
}

.banner-head small {
  color: #475569;
  font-size: 12px;
}

.sandbox-otp-banner h3 {
  margin: 0;
  font-family: "JetBrains Mono", monospace;
  font-size: 18px;
  color: #0F172A;
}

.sandbox-otp-banner p {
  margin: 0;
  font-size: 13.5px;
  color: #334155;
}

.otp-continue-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 42px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
  font-size: 14px;
  text-decoration: none;
  margin-top: 4px;
}

.login-link {
  margin: 0;
  text-align: center;
  color: #475569;
  font-size: 14px;
}

.login-link a {
  color: #0F766E;
  font-weight: 700;
  text-decoration: none;
}

@media (max-width: 900px) {
  .auth-register-page,
  .field-grid {
    grid-template-columns: 1fr;
  }
}
</style>
