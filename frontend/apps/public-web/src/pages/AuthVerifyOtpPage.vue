<script setup lang="ts">
import type { PatientOtpPurpose } from "@clinic-saas/shared-types";
import { Calendar, HeartPulse, ShieldCheck } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import { publicAuthVerifyOtpDigits } from "../components/publicAuthVerifyOtpModel";
import { bookingRoutePath, homeRoutePath, patientDashboardRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { storePatientSession } from "../services/patientSession";

const route = useRoute();
const router = useRouter();

function readQueryString(key: string): string {
  const val = route.query[key];
  return typeof val === "string" ? val.trim() : "";
}

function initialPurpose(): PatientOtpPurpose {
  const raw = readQueryString("purpose");
  if (raw === "password_reset" || raw === "login_otp" || raw === "register_verify") {
    return raw;
  }
  return "register_verify";
}

function initialOtpDigits(): string[] {
  const prefill = readQueryString("otp").replace(/\D/g, "").slice(0, 6);
  if (prefill.length === 6) {
    return prefill.split("");
  }
  return [...publicAuthVerifyOtpDigits];
}

const purpose = ref<PatientOtpPurpose>(initialPurpose());
const email = ref<string>(readQueryString("email"));
const otpDigits = ref<string[]>(initialOtpDigits());
const sandboxOtp = ref<string>(readQueryString("otp"));
const newPassword = ref("");
const confirmNewPassword = ref("");
const otpStatus = ref("");
const otpError = ref("");
const isSubmitting = ref(false);
const isResending = ref(false);
const resolvedTenantId = ref<string>(
  readQueryString("tenantId")
    || import.meta.env.VITE_PUBLIC_TENANT_ID
    || import.meta.env.VITE_CLINIC_TENANT_ID
    || ""
);

const otpCode = computed(() => otpDigits.value.join(""));

function updateDigit(index: number, value: string) {
  const clean = value.replace(/\D/g, "");
  if (clean.length > 1) {
    const chars = clean.slice(0, 6).split("");
    for (let i = 0; i < 6; i += 1) {
      otpDigits.value[i] = chars[i] ?? "";
    }
    return;
  }
  otpDigits.value[index] = clean.slice(0, 1);
}

function applySandboxOtp() {
  const digits = sandboxOtp.value.replace(/\D/g, "").slice(0, 6);
  if (digits.length === 6) {
    otpDigits.value = digits.split("");
  }
}

async function submitOtp() {
  otpStatus.value = "";
  otpError.value = "";

  const cleanEmail = email.value.trim();
  if (!cleanEmail) {
    otpError.value = "Vui lòng nhập email tài khoản.";
    return;
  }
  if (otpCode.value.length !== 6) {
    otpError.value = "Vui lòng nhập đủ 6 chữ số OTP.";
    return;
  }
  if (purpose.value === "password_reset") {
    if (newPassword.value.length < 8) {
      otpError.value = "Mật khẩu mới phải có ít nhất 8 ký tự.";
      return;
    }
    if (newPassword.value !== confirmNewPassword.value) {
      otpError.value = "Mật khẩu xác nhận chưa khớp.";
      return;
    }
  }

  const tenantId = resolvedTenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = tenantId;
  if (!tenantId) {
    otpError.value = "Không xác định được phòng khám hiện tại. Vui lòng quay lại trang chủ.";
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.patientVerifyOtp(tenantId, {
      email: cleanEmail,
      purpose: purpose.value,
      otpCode: otpCode.value,
      newPassword: purpose.value === "password_reset" ? newPassword.value : null
    });

    if (purpose.value === "password_reset") {
      otpStatus.value = response.passwordUpdated
        ? "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập Sổ khám bệnh ngay bây giờ."
        : "Xác thực OTP thành công.";
      setTimeout(() => {
        void router.push("/auth/login?tab=patient");
      }, 1200);
      return;
    }

    const session = storePatientSession(response);
    if (session) {
      otpStatus.value = `Xác thực thành công cho ${session.email}. Đang mở Sổ khám bệnh điện tử...`;
      await router.push(patientDashboardRoutePath);
      return;
    }

    otpStatus.value = "Xác thực OTP thành công. Vui lòng đăng nhập để mở Sổ khám bệnh.";
  } catch (error) {
    otpError.value = extractApiErrorMessage(error, "Mã OTP không hợp lệ hoặc đã hết hạn.");
  } finally {
    isSubmitting.value = false;
  }
}

async function resendResetOtp() {
  otpStatus.value = "";
  otpError.value = "";
  const cleanEmail = email.value.trim();
  if (!cleanEmail) {
    otpError.value = "Vui lòng nhập email trước khi gửi lại mã OTP.";
    return;
  }

  const tenantId = resolvedTenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = tenantId;
  if (!tenantId) {
    otpError.value = "Không xác định được phòng khám hiện tại.";
    return;
  }

  isResending.value = true;
  try {
    const res = await publicIdentityClient.patientForgotPassword(tenantId, { email: cleanEmail });
    if (res.devSandboxOtp) {
      sandboxOtp.value = res.devSandboxOtp;
      applySandboxOtp();
    }
    otpStatus.value = res.message || "Đã gửi lại mã OTP mới tới email của bạn.";
  } catch (error) {
    otpError.value = extractApiErrorMessage(error, "Không thể gửi lại mã OTP lúc này.");
  } finally {
    isResending.value = false;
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
  <main class="auth-otp-page">
    <div class="otp-wrapper">
      <PublicPageBreadcrumb
        back-to="/auth/login?tab=patient"
        back-label="Quay lại Đăng nhập Sổ khám bệnh"
        :items="[
          { label: 'Trang chủ', to: homeRoutePath },
          { label: 'Sổ khám bệnh', to: '/auth/login?tab=patient' },
          { label: 'Xác thực OTP' }
        ]"
        compact
      />

      <section class="otp-card" aria-labelledby="otp-title">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>Phòng khám Đa khoa An Tâm</strong>
        </RouterLink>

        <div class="otp-badge" aria-hidden="true">
          <ShieldCheck :size="24" :stroke-width="2" />
        </div>

        <div class="heading-copy">
          <p>Bảo mật Sổ khám bệnh</p>
          <h1 id="otp-title">Xác thực mã OTP</h1>
          <span>
            {{
              purpose === "password_reset"
                ? "Nhập mã OTP 6 chữ số và thiết lập mật khẩu mới cho Sổ khám bệnh."
                : "Nhập mã OTP 6 chữ số để kích hoạt tài khoản Sổ khám bệnh điện tử."
            }}
          </span>
        </div>

        <section v-if="sandboxOtp" class="sandbox-otp-banner" aria-label="Mã OTP dùng thử">
          <div>
            <strong>Mã OTP dùng thử: {{ sandboxOtp }}</strong>
            <span>Mã xác thực nhanh dành cho môi trường kiểm thử.</span>
          </div>
          <button type="button" @click="applySandboxOtp">Điền nhanh OTP</button>
        </section>

        <form class="otp-form" @submit.prevent="submitOtp">
          <div class="purpose-row">
            <button
              type="button"
              :class="{ active: purpose === 'register_verify' }"
              @click="purpose = 'register_verify'"
            >
              Kích hoạt tài khoản
            </button>
            <button
              type="button"
              :class="{ active: purpose === 'password_reset' }"
              @click="purpose = 'password_reset'"
            >
              Đặt lại mật khẩu
            </button>
          </div>

          <label class="field-block" for="otp-email-input">
            <span>Email tài khoản</span>
            <input
              id="otp-email-input"
              v-model="email"
              type="email"
              placeholder="benhnhan@email.com"
              required
              :disabled="isSubmitting"
            />
          </label>

          <fieldset>
            <legend>Nhập mã xác thực gồm 6 chữ số</legend>
            <div class="otp-grid">
              <input
                v-for="(_, index) in otpDigits"
                :key="index"
                :value="otpDigits[index]"
                :aria-label="`Chữ số OTP ${index + 1}`"
                inputmode="numeric"
                autocomplete="one-time-code"
                maxlength="6"
                :disabled="isSubmitting"
                @input="updateDigit(index, ($event.target as HTMLInputElement).value)"
              />
            </div>
          </fieldset>

          <template v-if="purpose === 'password_reset'">
            <label class="field-block" for="otp-new-password">
              <span>Mật khẩu mới (tối thiểu 8 ký tự)</span>
              <input
                id="otp-new-password"
                v-model="newPassword"
                type="password"
                autocomplete="new-password"
                placeholder="Nhập mật khẩu mới"
                required
                :disabled="isSubmitting"
              />
            </label>
            <label class="field-block" for="otp-confirm-password">
              <span>Xác nhận mật khẩu mới</span>
              <input
                id="otp-confirm-password"
                v-model="confirmNewPassword"
                type="password"
                autocomplete="new-password"
                placeholder="Nhập lại mật khẩu mới"
                required
                :disabled="isSubmitting"
              />
            </label>
          </template>

          <button type="submit" class="submit-btn" :disabled="isSubmitting">
            {{ isSubmitting ? "Đang xác thực..." : "Xác nhận OTP" }}
          </button>
        </form>

        <div v-if="purpose === 'password_reset'" class="secondary-actions">
          <button type="button" :disabled="isResending" @click="resendResetOtp">
            {{ isResending ? "Đang gửi lại..." : "Gửi lại mã OTP khôi phục" }}
          </button>
        </div>

        <p v-if="otpStatus" class="otp-status success" role="status" aria-live="polite">{{ otpStatus }}</p>
        <p v-if="otpError" class="otp-status error" role="alert">{{ otpError }}</p>

        <div class="booking-shortcut">
          <span>Chỉ cần đặt lịch khám? Không cần tài khoản!</span>
          <RouterLink :to="bookingRoutePath" class="shortcut-btn">
            <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay</span>
          </RouterLink>
        </div>
      </section>
    </div>
  </main>
</template>

<style scoped>
.auth-otp-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(24px, 5vw, 56px);
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.otp-wrapper {
  width: min(100%, 560px);
  display: grid;
  gap: 16px;
}

.otp-card {
  display: grid;
  justify-items: center;
  gap: 18px;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  background: #FFFFFF;
  box-shadow: 0 16px 40px rgba(15, 23, 42, 0.06);
  padding: clamp(28px, 5vw, 44px);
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
  background: #0D9488;
  color: #FFFFFF;
}

.otp-badge {
  width: 56px;
  height: 56px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0D9488;
}

.heading-copy {
  display: grid;
  gap: 6px;
}

.heading-copy p {
  margin: 0;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.heading-copy h1 {
  margin: 0;
  font-size: 26px;
  font-weight: 800;
}

.heading-copy span {
  color: #475569;
  font-size: 14.5px;
  line-height: 1.55;
}

.sandbox-otp-banner {
  width: 100%;
  box-sizing: border-box;
  background: #F0FDFA;
  border: 1px solid #5EEAD4;
  border-radius: 12px;
  padding: 12px 14px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  text-align: left;
}

.sandbox-otp-banner strong {
  display: block;
  font-family: "JetBrains Mono", monospace;
  font-size: 15px;
  color: #0F172A;
}

.sandbox-otp-banner span {
  font-size: 12.5px;
  color: #475569;
}

.sandbox-otp-banner button {
  padding: 8px 14px;
  border: 0;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  cursor: pointer;
}

.otp-form {
  width: 100%;
  display: grid;
  gap: 16px;
}

.purpose-row {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 6px;
  padding: 4px;
  background: #F1F5F9;
  border-radius: 12px;
}

.purpose-row button {
  min-height: 38px;
  border: 0;
  border-radius: 9px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.purpose-row button.active {
  background: #FFFFFF;
  color: #0F766E;
  box-shadow: 0 2px 6px rgba(15, 23, 42, 0.08);
}

.field-block {
  display: grid;
  gap: 6px;
  text-align: left;
}

.field-block span {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.field-block input {
  width: 100%;
  box-sizing: border-box;
  min-height: 44px;
  padding: 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  font: inherit;
}

.otp-form fieldset {
  border: 0;
  padding: 0;
  margin: 0;
  display: grid;
  gap: 10px;
}

.otp-form legend {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.otp-grid {
  display: grid;
  grid-template-columns: repeat(6, 46px);
  justify-content: center;
  gap: 8px;
}

.otp-grid input {
  width: 46px;
  height: 54px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  font: inherit;
  font-size: 22px;
  font-weight: 800;
  text-align: center;
}

.otp-grid input:focus,
.field-block input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.submit-btn {
  min-height: 46px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.secondary-actions button {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  border-radius: 999px;
  padding: 8px 16px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.otp-status {
  width: 100%;
  box-sizing: border-box;
  margin: 0;
  border-radius: 12px;
  padding: 12px 14px;
  font-size: 13.5px;
  text-align: left;
}

.otp-status.success {
  background: #F0FDF4;
  border: 1px solid #86EFAC;
  color: #166534;
}

.otp-status.error {
  background: #FEF2F2;
  border: 1px solid #FCA5A5;
  color: #B91C1C;
}

.booking-shortcut {
  width: 100%;
  box-sizing: border-box;
  padding: 12px 14px;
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
}

.shortcut-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 7px 14px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
  text-decoration: none;
}

@media (max-width: 480px) {
  .otp-grid {
    grid-template-columns: repeat(6, 40px);
    gap: 6px;
  }

  .otp-grid input {
    width: 40px;
    height: 48px;
  }
}
</style>
