<script setup lang="ts">
import type { PatientRegisterResponse } from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import {
  publicAuthRegisterFields,
  publicAuthRegisterPlanChip,
  publicAuthRegisterTrustNotes
} from "../components/publicAuthRegisterModel";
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
    registerError.value = "Mật khẩu xác nhận không khớp.";
    return;
  }

  const tenantId = resolvedTenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = tenantId;
  if (!tenantId) {
    registerError.value = "Thiếu tenantId để đăng ký tài khoản bệnh nhân.";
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
    registerStatus.value = `Đã tạo tài khoản cho ${response.email}. Vui lòng nhập mã OTP 6 chữ số để kích hoạt Cổng bệnh nhân.`;
  } catch (error) {
    registerError.value = extractApiErrorMessage(error, "Không thể đăng ký tài khoản lúc này.");
  } finally {
    isSubmitting.value = false;
  }
}

onMounted(async () => {
  if (!resolvedTenantId.value) {
    try {
      resolvedTenantId.value = await resolveAuthTenantId(route.query.tenantId);
    } catch {
      // Keep empty
    }
  }
});
</script>

<template>
  <main class="auth-register-page">
    <section class="brand-panel" aria-labelledby="register-brand-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chủ ClinicOS">
        <span aria-hidden="true">+</span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="brand-copy">
        <p>Cổng bệnh nhân trực tuyến</p>
        <h1 id="register-brand-title">Tạo tài khoản bệnh nhân trong 60 giây</h1>
        <span>{{ publicAuthRegisterPlanChip }} — Đặt lịch khám, xem kết quả xét nghiệm và nhắn tin với bác sĩ.</span>
      </div>

      <div class="trust-list" aria-label="Quyền lợi tài khoản">
        <article v-for="note in publicAuthRegisterTrustNotes" :key="note">
          <span aria-hidden="true"></span>
          <p>{{ note }}</p>
        </article>
      </div>
    </section>

    <section class="form-panel" aria-labelledby="register-title">
      <div class="form-shell">
        <RouterLink to="/" class="back-link">← Quay lại website</RouterLink>
        <div class="form-heading">
          <p>Đăng ký thành viên</p>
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

        <!-- Dev Sandbox OTP Banner -->
        <section v-if="registerResult" class="sandbox-otp-banner" aria-labelledby="sandbox-otp-title">
          <div class="banner-head">
            <span>{{ registerResult.deliveryMode === "dev-sandbox" ? "DEV SANDBOX OTP" : "XÁC THỰC OTP" }}</span>
            <small>Hết hạn lúc {{ new Date(registerResult.expiresAtUtc).toLocaleTimeString("vi-VN") }}</small>
          </div>
          <h3 id="sandbox-otp-title">
            {{
              registerResult.devSandboxOtp
                ? `Mã OTP dùng thử: ${registerResult.devSandboxOtp}`
                : `Đã gửi mã OTP tới ${registerResult.email}`
            }}
          </h3>
          <p>Email: <strong>{{ registerResult.email }}</strong> · Trạng thái: {{ registerResult.status }}</p>
          <RouterLink :to="verifyOtpLink" class="otp-continue-btn">
            Nhập OTP xác thực ngay →
          </RouterLink>
        </section>

        <p class="login-link">
          Đã có tài khoản?
          <RouterLink to="/auth/login?tab=patient">Đăng nhập ngay</RouterLink>
        </p>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-register-page {
  display: grid;
  grid-template-columns: minmax(400px, 560px) minmax(0, 1fr);
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans);
}

.brand-panel {
  display: grid;
  align-content: space-between;
  gap: 32px;
  padding: clamp(32px, 5vw, 60px);
  background: linear-gradient(145deg, #0D7A72, #0F172A);
  color: #FFFFFF;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #FFFFFF;
  font-size: 18px;
  font-weight: 900;
  text-decoration: none;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.16);
  border: 1px solid rgba(255, 255, 255, 0.3);
}

.brand-copy p {
  margin: 0 0 10px;
  color: #5EEAD4;
  font-size: 13px;
  font-weight: 800;
  text-transform: uppercase;
}

.brand-copy h1 {
  margin: 0 0 12px;
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: clamp(28px, 3.6vw, 40px);
  line-height: 1.15;
}

.brand-copy span {
  color: rgba(255, 255, 255, 0.8);
  font-size: 15px;
  line-height: 23px;
}

.trust-list {
  display: grid;
  gap: 12px;
}

.trust-list article {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.18);
}

.trust-list article > span {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  background: #5EEAD4;
  flex-shrink: 0;
}

.trust-list p {
  margin: 0;
  font-size: 14px;
}

.form-panel {
  display: grid;
  place-items: center;
  padding: clamp(24px, 5vw, 56px);
}

.form-shell {
  width: min(100%, 540px);
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(24px, 4vw, 36px);
  display: grid;
  gap: 20px;
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.05);
}

.back-link,
.login-link a {
  color: #0D7A72;
  font-weight: 700;
  font-size: 14px;
  text-decoration: none;
}

.form-heading p {
  margin: 0 0 4px;
  color: #64748B;
  font-size: 14px;
}

.form-heading h2 {
  margin: 0;
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: 28px;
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
  font-size: 13px;
  font-weight: 700;
  color: #334155;
}

.field-grid input {
  width: 100%;
  box-sizing: border-box;
  min-height: 44px;
  padding: 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  font: inherit;
}

.terms-row {
  display: flex;
  align-items: center;
  gap: 10px;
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

.register-status {
  margin: 0;
  padding: 12px 14px;
  border-radius: 10px;
  font-size: 14px;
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
  padding: 3px 8px;
  border-radius: 999px;
  background: #0D7A72;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 800;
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
  min-height: 42px;
  border-radius: 10px;
  background: #0D7A72;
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

@media (max-width: 860px) {
  .auth-register-page,
  .field-grid {
    grid-template-columns: 1fr;
  }
}
</style>
