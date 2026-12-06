<script setup lang="ts">
import type { PatientForgotPasswordResponse } from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import {
  publicAuthForgotPasswordField,
  publicAuthForgotPasswordSecurityNotes
} from "../components/publicAuthForgotPasswordModel";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { publicIdentityClient } from "../services/publicIdentityClient";

const route = useRoute();
const email = ref("");
const resetStatus = ref("");
const resetError = ref("");
const isSubmitting = ref(false);
const resetResponse = ref<PatientForgotPasswordResponse | null>(null);
const resolvedTenantId = ref<string>(
  (typeof route.query.tenantId === "string" ? route.query.tenantId.trim() : "")
    || import.meta.env.VITE_PUBLIC_TENANT_ID
    || import.meta.env.VITE_CLINIC_TENANT_ID
    || ""
);

const verifyOtpLink = computed(() => {
  if (!resetResponse.value) {
    return "/auth/verify-otp?purpose=password_reset";
  }
  const params = new URLSearchParams({
    purpose: "password_reset",
    email: resetResponse.value.email
  });
  if (resetResponse.value.devSandboxOtp) {
    params.set("otp", resetResponse.value.devSandboxOtp);
  }
  if (resolvedTenantId.value) {
    params.set("tenantId", resolvedTenantId.value);
  }
  return `/auth/verify-otp?${params.toString()}`;
});

async function submitPasswordReset() {
  resetStatus.value = "";
  resetError.value = "";

  const tenantId = resolvedTenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = tenantId;
  if (!tenantId) {
    resetError.value = "Thiếu tenantId để gửi yêu cầu khôi phục mật khẩu.";
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.patientForgotPassword(tenantId, {
      email: email.value.trim()
    });
    resetResponse.value = response;
    resetStatus.value = response.message || "Nếu email tồn tại trong hệ thống, mã OTP khôi phục đã được tạo.";
  } catch (error) {
    resetError.value = extractApiErrorMessage(error, "Không thể gửi yêu cầu khôi phục mật khẩu lúc này.");
  } finally {
    isSubmitting.value = false;
  }
}

onMounted(async () => {
  if (!resolvedTenantId.value) {
    try {
      resolvedTenantId.value = await resolveAuthTenantId(route.query.tenantId);
    } catch {
      // Ignore
    }
  }
});
</script>

<template>
  <main class="auth-forgot-page">
    <section class="forgot-card" aria-labelledby="forgot-title">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chủ ClinicOS">
        <span aria-hidden="true">+</span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <div class="reset-badge" aria-hidden="true">OTP</div>

      <div class="heading-copy">
        <p>Khôi phục truy cập</p>
        <h1 id="forgot-title">Quên mật khẩu?</h1>
        <span>Nhập email đã đăng ký để nhận mã OTP 6 chữ số và đặt lại mật khẩu mới.</span>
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
            placeholder="benhnhan@email.com"
            required
            :disabled="isSubmitting"
          />
        </label>

        <button type="submit" :disabled="isSubmitting">
          {{ isSubmitting ? "Đang tạo mã OTP..." : "Gửi mã OTP khôi phục" }}
        </button>
      </form>

      <p v-if="resetStatus" class="reset-status success" role="status" aria-live="polite">{{ resetStatus }}</p>
      <p v-if="resetError" class="reset-status error" role="alert">{{ resetError }}</p>

      <!-- Dev Sandbox OTP Banner -->
      <section v-if="resetResponse" class="sandbox-otp-banner" aria-labelledby="reset-otp-title">
        <div class="banner-head">
          <span>{{ resetResponse.deliveryMode === "dev-sandbox" ? "DEV SANDBOX OTP" : "OTP KHÔI PHỤC" }}</span>
          <small v-if="resetResponse.expiresAtUtc">
            Hết hạn {{ new Date(resetResponse.expiresAtUtc).toLocaleTimeString("vi-VN") }}
          </small>
        </div>
        <h2 id="reset-otp-title">
          {{
            resetResponse.devSandboxOtp
              ? `Mã OTP dùng thử: ${resetResponse.devSandboxOtp}`
              : `Kiểm tra hộp thư ${resetResponse.email}`
          }}
        </h2>
        <RouterLink :to="verifyOtpLink" class="otp-continue-btn">
          Nhập OTP & Đặt lại mật khẩu →
        </RouterLink>
      </section>

      <ul class="security-list" aria-label="Bảo mật đặt lại mật khẩu">
        <li v-for="note in publicAuthForgotPasswordSecurityNotes" :key="note">{{ note }}</li>
      </ul>

      <RouterLink to="/auth/login?tab=patient" class="back-link">← Quay lại đăng nhập</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.auth-forgot-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(24px, 6vw, 64px);
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  color: #0F172A;
  font-family: var(--font-family-sans);
}

.forgot-card {
  width: min(100%, 560px);
  display: grid;
  justify-items: center;
  gap: 20px;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  background: #FFFFFF;
  box-shadow: 0 16px 40px rgba(15, 23, 42, 0.06);
  padding: clamp(28px, 5vw, 48px);
  text-align: center;
}

.brand-mark,
.back-link {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  font-size: 18px;
  font-weight: 900;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: #0D7A72;
  color: #FFFFFF;
}

.reset-badge {
  width: 56px;
  height: 56px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0D7A72;
  font-size: 13px;
  font-weight: 900;
}

.heading-copy {
  display: grid;
  gap: 6px;
  max-width: 440px;
}

.heading-copy p {
  margin: 0;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.heading-copy h1 {
  margin: 0;
  font-family: "Plus Jakarta Sans", Inter, sans-serif;
  font-size: 28px;
}

.heading-copy span {
  color: #475569;
  font-size: 14.5px;
  line-height: 22px;
}

.forgot-form {
  width: 100%;
  display: grid;
  gap: 14px;
}

.forgot-form label {
  display: grid;
  gap: 6px;
  text-align: left;
}

.forgot-form label span {
  color: #334155;
  font-size: 13px;
  font-weight: 700;
}

.forgot-form input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  font: inherit;
}

.forgot-form button {
  min-height: 46px;
  border: 0;
  border-radius: 12px;
  background: #0D7A72;
  color: #FFFFFF;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.reset-status {
  width: 100%;
  box-sizing: border-box;
  margin: 0;
  border-radius: 10px;
  padding: 12px 14px;
  font-size: 14px;
  text-align: left;
}

.reset-status.success {
  background: #F0FDF4;
  border: 1px solid #86EFAC;
  color: #166534;
}

.reset-status.error {
  background: #FEF2F2;
  border: 1px solid #FCA5A5;
  color: #B91C1C;
}

.sandbox-otp-banner {
  width: 100%;
  box-sizing: border-box;
  background: #F0FDFA;
  border: 1px solid #5EEAD4;
  border-radius: 14px;
  padding: 16px;
  text-align: left;
  display: grid;
  gap: 10px;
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

.sandbox-otp-banner h2 {
  margin: 0;
  font-family: "JetBrains Mono", monospace;
  font-size: 17px;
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
}

.security-list {
  width: 100%;
  margin: 0;
  padding-left: 18px;
  text-align: left;
  color: #64748B;
  font-size: 13.5px;
  line-height: 21px;
  display: grid;
  gap: 6px;
}

.back-link {
  color: #0D7A72;
  font-size: 14px;
  font-weight: 700;
}
</style>
