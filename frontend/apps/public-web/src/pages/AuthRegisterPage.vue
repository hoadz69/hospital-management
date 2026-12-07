<script setup lang="ts">
import type { PatientRegisterResponse } from "@clinic-saas/shared-types";
import {
  ArrowLeft,
  ArrowRight,
  BookHeart,
  Calendar,
  CheckCircle2,
  Eye,
  EyeOff,
  HeartPulse
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  publicAuthRegisterFields,
  publicAuthRegisterPlanChip,
  publicAuthRegisterTrustNotes
} from "../components/publicAuthRegisterModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const formValues = ref<Record<string, string>>({
  fullName: "",
  email: "",
  phone: "",
  password: "",
  confirmPassword: ""
});
const showPassword = ref(false);
const showConfirmPassword = ref(false);
const acceptedTerms = ref(false);
const registerStatus = ref("");
const registerError = ref("");
const isSubmitting = ref(false);
const registerResult = ref<PatientRegisterResponse | null>(null);
const clinicBrandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");
const resolvedTenantId = ref<string>(
  (typeof route.query.tenantId === "string" ? route.query.tenantId.trim() : "")
    || import.meta.env.VITE_PUBLIC_TENANT_ID
    || import.meta.env.VITE_CLINIC_TENANT_ID
    || ""
);

const patientFields = computed(() =>
  publicAuthRegisterFields.filter((field) => field.id !== "clinicName")
);

const isPasswordLengthValid = computed(() => (formValues.value.password ?? "").length >= 8);
const isPasswordMatched = computed(
  () =>
    (formValues.value.confirmPassword ?? "").length > 0 &&
    formValues.value.password === formValues.value.confirmPassword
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

function resolveInputType(fieldId: string, fallbackType: string): string {
  if (fieldId === "password") {
    return showPassword.value ? "text" : "password";
  }
  if (fieldId === "confirmPassword") {
    return showConfirmPassword.value ? "text" : "password";
  }
  return fallbackType;
}

function togglePasswordVisibility(fieldId: string) {
  if (fieldId === "password") {
    showPassword.value = !showPassword.value;
  } else if (fieldId === "confirmPassword") {
    showConfirmPassword.value = !showConfirmPassword.value;
  }
}

function isPasswordFieldVisible(fieldId: string): boolean {
  return fieldId === "password" ? showPassword.value : showConfirmPassword.value;
}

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
  try {
    const snapshot = await publicWebsiteClient.getWebsiteSnapshot();
    clinicBrandName.value = resolveClinicBrandInfo(snapshot.data.settings).brandName;
  } catch {
    // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
  }
});
</script>

<template>
  <main class="auth-register-page">
    <!-- Mobile Compact Clinic Bar (chỉ hiện <= 960px, order 0) -->
    <header class="mobile-clinic-bar">
      <RouterLink :to="homeRoutePath" class="mobile-bar-brand">
        <span class="mobile-bar-icon" aria-hidden="true">
          <HeartPulse :size="17" :stroke-width="2" />
        </span>
        <strong>{{ clinicBrandName }}</strong>
      </RouterLink>
      <RouterLink :to="homeRoutePath" class="mobile-bar-back">
        <ArrowLeft :size="14" :stroke-width="2.1" aria-hidden="true" />
        <span>Trang chủ</span>
      </RouterLink>
    </header>

    <!-- Cột trái Desktop / Khối dưới Mobile (order: 2) -->
    <section class="brand-panel" aria-labelledby="register-brand-title">
      <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
        <span aria-hidden="true">
          <HeartPulse :size="20" :stroke-width="2" />
        </span>
        <strong>{{ clinicBrandName }}</strong>
      </RouterLink>

      <div class="brand-copy">
        <span class="brand-pill">
          <BookHeart :size="15" :stroke-width="2" aria-hidden="true" />
          {{ publicAuthRegisterPlanChip }}
        </span>
        <h1 id="register-brand-title">Đăng ký Sổ khám bệnh điện tử</h1>
        <p>
          Lưu trữ trọn vẹn hồ sơ khám chữa bệnh, xem kết quả xét nghiệm trực tuyến và chủ động theo dõi lịch hẹn cùng bác sĩ.
        </p>
      </div>

      <div class="trust-list" aria-label="Quyền lợi Sổ khám bệnh">
        <article v-for="note in publicAuthRegisterTrustNotes" :key="note">
          <CheckCircle2 :size="18" :stroke-width="2" aria-hidden="true" />
          <p>{{ note }}</p>
        </article>
      </div>
    </section>

    <!-- Cột phải Desktop / Khối trên cùng Mobile (order: 1) -->
    <section class="form-panel" aria-labelledby="register-title">
      <div class="form-wrapper">
        <div class="desktop-breadcrumb-wrap">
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
        </div>

        <div class="form-shell">
          <div class="form-heading">
            <p>Đăng ký Sổ khám bệnh</p>
            <h2 id="register-title">Tạo tài khoản bệnh nhân</h2>
          </div>

          <form class="register-form" @submit.prevent="submitRegister">
            <div class="field-grid">
              <label v-for="field in patientFields" :key="field.id" :for="`auth-register-${field.id}`">
                <span>{{ field.label }}{{ field.required ? " *" : "" }}</span>
                <div class="input-with-toggle">
                  <input
                    :id="`auth-register-${field.id}`"
                    v-model="formValues[field.id]"
                    :name="field.id"
                    :type="resolveInputType(field.id, field.type)"
                    :autocomplete="field.autocomplete"
                    :placeholder="field.placeholder"
                    :class="{ 'has-toggle': field.id === 'password' || field.id === 'confirmPassword' }"
                    :required="field.required"
                    :disabled="isSubmitting"
                  />
                  <button
                    v-if="field.id === 'password' || field.id === 'confirmPassword'"
                    type="button"
                    class="password-toggle-btn"
                    :aria-label="isPasswordFieldVisible(field.id) ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'"
                    :aria-pressed="isPasswordFieldVisible(field.id)"
                    @click="togglePasswordVisibility(field.id)"
                  >
                    <EyeOff v-if="isPasswordFieldVisible(field.id)" :size="18" :stroke-width="1.9" aria-hidden="true" />
                    <Eye v-else :size="18" :stroke-width="1.9" aria-hidden="true" />
                  </button>
                </div>
              </label>
            </div>

            <!-- Thanh chỉ báo yêu cầu mật khẩu trực quan -->
            <div class="password-checks" aria-live="polite">
              <span class="password-check-item" :class="{ 'is-valid': isPasswordLengthValid }">
                <CheckCircle2 :size="15" :stroke-width="2.1" aria-hidden="true" />
                <span>Tối thiểu 8 ký tự</span>
              </span>
              <span class="password-check-item" :class="{ 'is-valid': isPasswordMatched }">
                <CheckCircle2 :size="15" :stroke-width="2.1" aria-hidden="true" />
                <span>Hai mật khẩu khớp nhau</span>
              </span>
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

          <section v-if="registerResult" class="otp-next-banner" aria-labelledby="register-otp-title">
            <div class="banner-head">
              <span>XÁC THỰC OTP</span>
              <small>Hết hạn lúc {{ new Date(registerResult.expiresAtUtc).toLocaleTimeString("vi-VN") }}</small>
            </div>
            <h3 id="register-otp-title">
              {{
                registerResult.devSandboxOtp
                  ? `Mã OTP xác thực: ${registerResult.devSandboxOtp}`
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

        <!-- Hộp đặt lịch nhanh: Secondary Teal -->
        <aside class="quick-booking-callout" aria-label="Đặt lịch không cần tài khoản">
          <div class="callout-copy">
            <strong>Chỉ cần đặt lịch khám mới?</strong>
            <p>Bạn không cần đăng ký tài khoản — chọn bác sĩ và xác nhận lịch ngay.</p>
          </div>
          <RouterLink :to="bookingRoutePath" class="callout-btn">
            <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay</span>
            <ArrowRight :size="15" :stroke-width="2.1" aria-hidden="true" />
          </RouterLink>
        </aside>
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

.mobile-clinic-bar {
  display: none;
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

.form-shell {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(22px, 4vw, 32px);
  display: grid;
  gap: 18px;
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.05);
}

.form-heading p {
  margin: 0 0 4px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.form-heading h2 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
}

.register-form {
  display: grid;
  gap: 14px;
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

.input-with-toggle {
  position: relative;
  display: flex;
  align-items: center;
}

.field-grid input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  padding: 0 14px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14.5px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.field-grid input.has-toggle {
  padding-right: 46px;
}

.field-grid input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.password-toggle-btn {
  position: absolute;
  right: 3px;
  display: inline-grid;
  place-items: center;
  width: 40px;
  height: 40px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #64748B;
  cursor: pointer;
  padding: 0;
}

.password-toggle-btn:hover {
  color: #0F766E;
  background: #F0FDFA;
}

.password-checks {
  display: flex;
  flex-wrap: wrap;
  gap: 8px 14px;
  padding: 10px 12px;
  border-radius: 12px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.password-check-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  font-weight: 600;
  color: #64748B;
  transition: color 150ms ease;
}

.password-check-item.is-valid {
  color: #059669;
}

.terms-row {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 44px;
  cursor: pointer;
}

.terms-row input[type="checkbox"] {
  width: 18px;
  height: 18px;
  accent-color: #0D9488;
  flex-shrink: 0;
  cursor: pointer;
}

.terms-row span {
  line-height: 1.45;
  font-weight: 500;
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
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.primary-action:disabled {
  opacity: 0.55;
  cursor: not-allowed;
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

.otp-next-banner {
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

.otp-next-banner h3 {
  margin: 0;
  font-family: "JetBrains Mono", monospace;
  font-size: 18px;
  color: #0F172A;
}

.otp-next-banner p {
  margin: 0;
  font-size: 13.5px;
  color: #334155;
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

/* Quick Booking Callout — Secondary Teal */
.quick-booking-callout {
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1px solid #99F6E4;
  border-radius: 18px;
  padding: 16px 18px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.callout-copy strong {
  display: block;
  color: #0F766E;
  font-size: 14.5px;
  margin-bottom: 2px;
}

.callout-copy p {
  margin: 0;
  font-size: 13px;
  color: #475569;
}

.callout-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.callout-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

@media (max-width: 960px) {
  .auth-register-page {
    display: flex;
    flex-direction: column;
  }

  .mobile-clinic-bar {
    order: 0;
    position: sticky;
    top: 0;
    z-index: 30;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
    height: 56px;
    padding: 0 14px;
    background: rgba(255, 255, 255, 0.96);
    backdrop-filter: blur(10px);
    border-bottom: 1px solid #E2E8F0;
  }

  .mobile-bar-brand {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    color: #0F172A;
    font-size: 14px;
    font-weight: 700;
    text-decoration: none;
    min-width: 0;
  }

  .mobile-bar-brand strong {
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .mobile-bar-icon {
    display: inline-grid;
    place-items: center;
    width: 32px;
    height: 32px;
    border-radius: 9px;
    background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
    color: #FFFFFF;
    flex-shrink: 0;
  }

  .mobile-bar-back {
    display: inline-flex;
    align-items: center;
    gap: 5px;
    min-height: 36px;
    padding: 0 11px;
    border-radius: 999px;
    border: 1px solid #E2E8F0;
    background: #F8FAFC;
    color: #0F766E;
    font-size: 12.5px;
    font-weight: 700;
    text-decoration: none;
    white-space: nowrap;
    flex-shrink: 0;
  }

  .desktop-breadcrumb-wrap {
    display: none;
  }

  .form-panel {
    order: 1;
    padding: 18px 14px 24px;
  }

  .brand-panel {
    order: 2;
    padding: 26px 16px 32px;
    gap: 20px;
  }

  .brand-panel .brand-mark {
    display: none;
  }

  .field-grid {
    grid-template-columns: 1fr;
  }

  .callout-btn {
    width: 100%;
    box-sizing: border-box;
  }
}
</style>
