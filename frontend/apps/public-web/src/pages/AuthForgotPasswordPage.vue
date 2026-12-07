<script setup lang="ts">
import type { PatientForgotPasswordResponse } from "@clinic-saas/shared-types";
import { ArrowRight, Calendar, HeartPulse, KeyRound, ShieldCheck } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  publicAuthForgotPasswordField,
  publicAuthForgotPasswordSecurityNotes
} from "../components/publicAuthForgotPasswordModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const email = ref("");
const resetStatus = ref("");
const resetError = ref("");
const isSubmitting = ref(false);
const resetResponse = ref<PatientForgotPasswordResponse | null>(null);
const clinicBrandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");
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
    resetError.value = "Không xác định được phòng khám hiện tại. Vui lòng quay về trang chủ và thử lại.";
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
      // Giữ trạng thái mặc định
    }
  }
  try {
    const snapshot = await publicWebsiteClient.getWebsiteSnapshot();
    clinicBrandName.value = resolveClinicBrandInfo(snapshot.data.settings).brandName;
  } catch {
    // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
  }
});
</script>

<template>
  <main class="auth-forgot-page">
    <div class="forgot-wrapper">
      <PublicPageBreadcrumb
        back-to="/auth/login?tab=patient"
        back-label="Quay lại Đăng nhập Sổ khám bệnh"
        :items="[
          { label: 'Trang chủ', to: homeRoutePath },
          { label: 'Sổ khám bệnh', to: '/auth/login?tab=patient' },
          { label: 'Quên mật khẩu' }
        ]"
        compact
      />

      <section class="forgot-card" aria-labelledby="forgot-title">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>{{ clinicBrandName }}</strong>
        </RouterLink>

        <div class="reset-badge" aria-hidden="true">
          <KeyRound :size="24" :stroke-width="2" />
        </div>

        <div class="heading-copy">
          <p>Khôi phục Sổ khám bệnh</p>
          <h1 id="forgot-title">Quên mật khẩu?</h1>
          <span>Nhập email đã đăng ký Sổ khám bệnh để nhận mã OTP 6 chữ số và đặt lại mật khẩu mới.</span>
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
              :disabled="isSubmitting"
            />
          </label>

          <button type="submit" :disabled="isSubmitting">
            {{ isSubmitting ? "Đang tạo mã OTP..." : "Gửi mã OTP khôi phục" }}
          </button>
        </form>

        <p v-if="resetStatus" class="reset-status success" role="status" aria-live="polite">{{ resetStatus }}</p>
        <p v-if="resetError" class="reset-status error" role="alert">{{ resetError }}</p>

        <section v-if="resetResponse" class="otp-next-banner" aria-labelledby="reset-otp-title">
          <div class="banner-head">
            <span>OTP KHÔI PHỤC</span>
            <small v-if="resetResponse.expiresAtUtc">
              Hết hạn {{ new Date(resetResponse.expiresAtUtc).toLocaleTimeString("vi-VN") }}
            </small>
          </div>
          <h2 id="reset-otp-title">
            {{
              resetResponse.devSandboxOtp
                ? `Mã OTP khôi phục: ${resetResponse.devSandboxOtp}`
                : `Kiểm tra hộp thư ${resetResponse.email}`
            }}
          </h2>
          <RouterLink :to="verifyOtpLink" class="otp-continue-btn">
            <span>Nhập OTP & Đặt lại mật khẩu</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </section>

        <!-- Hộp đặt lịch nhanh: Secondary Teal -->
        <div class="booking-shortcut">
          <span>Chỉ cần đặt lịch khám mới? Không cần đăng nhập!</span>
          <RouterLink :to="bookingRoutePath" class="shortcut-btn">
            <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay</span>
            <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
          </RouterLink>
        </div>

        <ul class="security-list" aria-label="Lưu ý bảo mật">
          <li v-for="note in publicAuthForgotPasswordSecurityNotes" :key="note">
            <ShieldCheck :size="15" :stroke-width="2" aria-hidden="true" />
            <span>{{ note }}</span>
          </li>
        </ul>
      </section>
    </div>
  </main>
</template>

<style scoped>
.auth-forgot-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(20px, 5vw, 56px) 16px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.forgot-wrapper {
  width: min(100%, 540px);
  display: grid;
  gap: 16px;
}

.forgot-card {
  display: grid;
  justify-items: center;
  gap: 18px;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  background: #FFFFFF;
  box-shadow: 0 16px 40px rgba(15, 23, 42, 0.06);
  padding: clamp(24px, 5vw, 40px);
  text-align: center;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
  text-decoration: none;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.reset-badge {
  width: 58px;
  height: 58px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1.5px solid #99F6E4;
  color: #0D9488;
}

.heading-copy {
  display: grid;
  gap: 6px;
  max-width: 440px;
}

.heading-copy p {
  margin: 0;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.05em;
}

.heading-copy h1 {
  margin: 0;
  font-size: 26px;
  font-weight: 800;
}

.heading-copy span {
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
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
  font-size: 13.5px;
  font-weight: 600;
}

.forgot-form input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  padding: 0 14px;
  font: inherit;
  font-size: 14.5px;
}

.forgot-form input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.forgot-form button {
  min-height: 48px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 15px;
  font-weight: 700;
  cursor: pointer;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.forgot-form button:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.reset-status {
  width: 100%;
  box-sizing: border-box;
  margin: 0;
  border-radius: 12px;
  padding: 12px 14px;
  font-size: 13.5px;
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

.otp-next-banner {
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
  padding: 3px 10px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11px;
  font-weight: 700;
}

.otp-next-banner h2 {
  margin: 0;
  font-family: "JetBrains Mono", monospace;
  font-size: 17px;
}

.otp-continue-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 44px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
  font-size: 14px;
  text-decoration: none;
}

.booking-shortcut {
  width: 100%;
  box-sizing: border-box;
  padding: 14px 16px;
  border-radius: 14px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  font-size: 13px;
  color: #334155;
  text-align: left;
}

.shortcut-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.shortcut-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

.security-list {
  width: 100%;
  margin: 0;
  padding: 0;
  list-style: none;
  text-align: left;
  color: #64748B;
  font-size: 13px;
  line-height: 1.55;
  display: grid;
  gap: 8px;
}

.security-list li {
  display: flex;
  align-items: flex-start;
  gap: 8px;
}

.security-list svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

@media (max-width: 520px) {
  .forgot-card {
    padding: 22px 18px;
  }

  .shortcut-btn {
    width: 100%;
    box-sizing: border-box;
    min-height: 44px;
  }
}
</style>
