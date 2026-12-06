<script setup lang="ts">
import {
  ArrowRight,
  BookHeart,
  Calendar,
  CalendarCheck,
  FileHeart,
  FlaskConical,
  HeartPulse,
  Lock,
  MessageSquareHeart,
  ShieldCheck
} from "lucide-vue-next";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  publicAuthLoginFormFields,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";
import { bookingRoutePath, homeRoutePath, patientDashboardRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { storeClinicAdminSession } from "../services/clinicAdminSession";
import { storePatientSession } from "../services/patientSession";
import { publicIdentityClient } from "../services/publicIdentityClient";

type LoginMode = "patient" | "clinic-admin";

const route = useRoute();
const router = useRouter();

const activeMode = ref<LoginMode>(resolveInitialMode());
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

const patientBenefits = [
  {
    icon: FlaskConical,
    title: "Xem kết quả xét nghiệm & đơn thuốc",
    detail: "Tra cứu đầy đủ chỉ số xét nghiệm, chẩn đoán và đơn thuốc bác sĩ kê ngay trên điện thoại."
  },
  {
    icon: CalendarCheck,
    title: "Theo dõi, đổi giờ hoặc hủy lịch hẹn",
    detail: "Chủ động điều chỉnh khung giờ khám hoặc đặt tái khám nhanh không cần gọi tổng đài."
  },
  {
    icon: MessageSquareHeart,
    title: "Nhắn tin hỏi bác sĩ sau khám",
    detail: "Trao đổi trực tiếp với bác sĩ phụ trách khi cần tư vấn thêm về thuốc hoặc triệu chứng."
  },
  {
    icon: FileHeart,
    title: "Lưu hồ sơ sức khỏe cá nhân an toàn",
    detail: "Ghi nhớ tiền sử bệnh, cảnh báo dị ứng thuốc và thông tin BHYT cho những lần khám tiếp theo."
  }
] as const;

function resolveInitialMode(): LoginMode {
  const tabQuery = readQueryValue(route.query.tab);
  if (tabQuery === "clinic-admin" || tabQuery === "admin") {
    return "clinic-admin";
  }
  return "patient";
}

watch(
  () => route.query.tab,
  () => {
    activeMode.value = resolveInitialMode();
    authStatus.value = "";
    authError.value = "";
  }
);

function switchMode(mode: LoginMode) {
  activeMode.value = mode;
  authStatus.value = "";
  authError.value = "";
}

async function submitLogin() {
  authStatus.value = "";
  authError.value = "";

  const activeTenantId = tenantId.value || (await resolveAuthTenantId(route.query.tenantId));
  resolvedTenantId.value = activeTenantId;

  if (!activeTenantId) {
    authError.value = "Không xác định được phòng khám hiện tại. Vui lòng tải lại trang hoặc quay về trang chủ.";
    return;
  }

  isSubmitting.value = true;
  try {
    if (activeMode.value === "patient") {
      const response = await publicIdentityClient.patientLogin(activeTenantId, {
        email: formValues.value.email.trim(),
        password: formValues.value.password
      });
      const session = storePatientSession(response);
      formValues.value.password = "";
      if (session) {
        authStatus.value = `Đăng nhập thành công cho ${session.fullName}. Đang mở Sổ khám bệnh điện tử...`;
        await router.push(redirectTarget.value);
        return;
      }
      authError.value = "Không thể khởi tạo phiên đăng nhập. Vui lòng thử lại sau ít phút.";
      return;
    }

    const response = await publicIdentityClient.clinicAdminLogin({
      tenantId: activeTenantId,
      email: formValues.value.email.trim(),
      password: formValues.value.password
    });
    const session = storeClinicAdminSession(response);
    authStatus.value = session
      ? `Đăng nhập nhân sự thành công cho ${response.email}. Phiên làm việc có hiệu lực đến ${formatExpiry(session.expiresAtUtc)}.`
      : `Đăng nhập nhân sự thành công cho ${response.email}.`;
    formValues.value.password = "";
  } catch (error) {
    authError.value = extractApiErrorMessage(error, "Email hoặc mật khẩu chưa chính xác. Vui lòng kiểm tra lại.");
  } finally {
    isSubmitting.value = false;
  }
}

onMounted(async () => {
  if (!resolvedTenantId.value) {
    try {
      resolvedTenantId.value = await resolveAuthTenantId(route.query.tenantId);
    } catch {
      // Giữ trạng thái an toàn nếu chưa cấu hình phòng khám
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
    <!-- Cột trái: Giải thích rõ Sổ khám bệnh điện tử & 4 tiện ích -->
    <section class="brand-panel" aria-labelledby="login-brand-title">
      <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
        <span aria-hidden="true">
          <HeartPulse :size="20" :stroke-width="2" />
        </span>
        <strong>Phòng khám Đa khoa An Tâm</strong>
      </RouterLink>

      <div class="brand-copy">
        <span class="brand-pill">
          <BookHeart :size="15" :stroke-width="2" aria-hidden="true" />
          Sổ khám bệnh điện tử
        </span>
        <h1 id="login-brand-title">Sổ khám bệnh & Tra cứu kết quả khám</h1>
        <p>{{ publicAuthRoleRedirectNote }}</p>
      </div>

      <div class="benefits-list" aria-label="4 tiện ích của Sổ khám bệnh điện tử">
        <article v-for="benefit in patientBenefits" :key="benefit.title" class="benefit-item">
          <span class="benefit-icon" aria-hidden="true">
            <component :is="benefit.icon" :size="18" :stroke-width="2" />
          </span>
          <div>
            <strong>{{ benefit.title }}</strong>
            <span>{{ benefit.detail }}</span>
          </div>
        </article>
      </div>

      <div class="brand-security-note">
        <ShieldCheck :size="16" :stroke-width="2" aria-hidden="true" />
        <span>Hồ sơ bệnh án được bảo mật riêng tư theo Nghị định 13/2023/NĐ-CP</span>
      </div>
    </section>

    <!-- Cột phải: Thẻ chuyển nhanh Đặt lịch + Form đăng nhập -->
    <section class="form-panel" aria-labelledby="login-title">
      <div class="form-wrapper">
        <PublicPageBreadcrumb
          :back-to="homeRoutePath"
          back-label="Quay lại Trang chủ"
          :items="[
            { label: 'Trang chủ', to: homeRoutePath },
            { label: activeMode === 'patient' ? 'Sổ khám bệnh' : 'Đăng nhập nhân sự' }
          ]"
          compact
        />

        <!-- Thẻ giải thích & nút chuyển thẳng Đặt lịch không cần đăng nhập -->
        <aside v-if="activeMode === 'patient'" class="quick-booking-callout" aria-label="Đặt lịch không cần đăng nhập">
          <div class="callout-copy">
            <strong>Bạn chỉ cần đặt lịch khám mới?</strong>
            <p>
              Sổ khám bệnh điện tử dành cho bệnh nhân muốn xem kết quả xét nghiệm, đơn thuốc, đổi/hủy lịch hẹn hoặc nhắn tin bác sĩ.
              Nếu bạn chỉ cần đặt lịch khám mới, hãy đặt ngay không cần tài khoản!
            </p>
          </div>
          <RouterLink :to="bookingRoutePath" class="callout-booking-btn">
            <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay — Không cần đăng nhập</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </aside>

        <div class="form-shell">
          <div class="form-heading">
            <span class="form-eyebrow">
              <Lock :size="14" :stroke-width="2" aria-hidden="true" />
              {{ activeMode === "patient" ? "Sổ khám bệnh điện tử" : "Cổng nhân sự nội bộ" }}
            </span>
            <h2 id="login-title">
              {{ activeMode === "patient" ? "Đăng nhập Sổ khám bệnh" : "Đăng nhập Nhân sự Phòng khám" }}
            </h2>
            <p>
              {{
                activeMode === "patient"
                  ? "Nhập email và mật khẩu để xem kết quả xét nghiệm, đơn thuốc và lịch hẹn đã đặt."
                  : "Dành riêng cho bác sĩ, điều dưỡng và quản trị viên phòng khám."
              }}
            </p>
          </div>

          <p v-if="!tenantId" class="auth-status error" role="alert">
            Chưa kết nối được thông tin phòng khám. Vui lòng quay lại trang chủ và mở lại trang đăng nhập.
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
                :placeholder="activeMode === 'clinic-admin' && field.id === 'email' ? 'nhansu@antamclinic.vn' : field.placeholder"
                required
                :disabled="isSubmitting"
              />
            </label>

            <div class="form-links-row">
              <RouterLink
                v-if="activeMode === 'patient'"
                :to="tenantId ? `/auth/verify-otp?purpose=register_verify&tenantId=${encodeURIComponent(tenantId)}` : '/auth/verify-otp'"
                class="text-link"
              >
                Nhập mã xác thực OTP
              </RouterLink>
              <span v-else></span>
              <RouterLink
                :to="tenantId ? `/auth/forgot-password?tenantId=${encodeURIComponent(tenantId)}` : '/auth/forgot-password'"
                class="text-link"
              >
                Quên mật khẩu?
              </RouterLink>
            </div>

            <button type="submit" class="primary-action" :disabled="isSubmitting || !tenantId">
              {{
                isSubmitting
                  ? "Đang xác thực tài khoản..."
                  : activeMode === "patient"
                    ? "Mở Sổ khám bệnh"
                    : "Đăng nhập Nhân sự"
              }}
            </button>
          </form>

          <p v-if="authStatus" class="auth-status success" role="status" aria-live="polite">{{ authStatus }}</p>
          <p v-if="authError" class="auth-status error" role="alert">{{ authError }}</p>

          <p v-if="activeMode === 'patient'" class="register-link">
            Chưa có tài khoản Sổ khám bệnh?
            <RouterLink :to="tenantId ? `/auth/register?tenantId=${encodeURIComponent(tenantId)}` : '/auth/register'">
              Đăng ký miễn phí
            </RouterLink>
          </p>

          <div class="staff-switch-footer">
            <button
              v-if="activeMode === 'patient'"
              type="button"
              class="subtle-staff-link"
              @click="switchMode('clinic-admin')"
            >
              Dành cho nhân sự phòng khám →
            </button>
            <button
              v-else
              type="button"
              class="subtle-staff-link"
              @click="switchMode('patient')"
            >
              ← Quay lại đăng nhập Sổ khám bệnh (Bệnh nhân)
            </button>
          </div>
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.auth-login-page {
  display: grid;
  grid-template-columns: minmax(400px, 560px) minmax(0, 1fr);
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
  width: fit-content;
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

.brand-copy {
  display: grid;
  gap: 12px;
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
}

.brand-copy h1 {
  margin: 0;
  font-size: clamp(28px, 3.4vw, 38px);
  line-height: 1.25;
  font-weight: 800;
}

.brand-copy p {
  margin: 0;
  color: rgba(255, 255, 255, 0.88);
  font-size: 14.5px;
  line-height: 1.65;
}

.benefits-list {
  display: grid;
  gap: 12px;
}

.benefit-item {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 14px;
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.16);
}

.benefit-icon {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: rgba(204, 251, 241, 0.2);
  color: #99F6E4;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.benefit-item strong {
  display: block;
  font-size: 14px;
  margin-bottom: 2px;
}

.benefit-item span {
  font-size: 12.5px;
  line-height: 1.5;
  color: rgba(255, 255, 255, 0.82);
}

.brand-security-note {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 12.5px;
  color: #99F6E4;
}

/* Right Panel */
.form-panel {
  display: grid;
  place-items: center;
  padding: clamp(24px, 5vw, 52px);
}

.form-wrapper {
  width: min(100%, 520px);
  display: grid;
  gap: 18px;
}

.quick-booking-callout {
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1.5px solid #5EEAD4;
  border-radius: 18px;
  padding: 18px 20px;
  display: grid;
  gap: 12px;
}

.callout-copy strong {
  display: block;
  font-size: 15.5px;
  color: #0F766E;
  margin-bottom: 4px;
}

.callout-copy p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #334155;
}

.callout-booking-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 18px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.callout-booking-btn:hover {
  filter: brightness(0.95);
}

.form-shell {
  display: grid;
  gap: 18px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(24px, 4vw, 34px);
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.05);
}

.form-heading {
  display: grid;
  gap: 6px;
}

.form-eyebrow {
  display: inline-flex;
  align-items: center;
  gap: 6px;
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

.form-heading p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.55;
}

.login-form {
  display: grid;
  gap: 14px;
}

.login-form label {
  display: grid;
  gap: 6px;
}

.login-form label span {
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
}

.login-form input {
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
}

.login-form input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.form-links-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
}

.text-link,
.register-link a {
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.text-link:hover,
.register-link a:hover {
  text-decoration: underline;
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

.auth-status {
  margin: 0;
  border-radius: 12px;
  padding: 12px 14px;
  font-size: 13.5px;
  line-height: 1.5;
}

.auth-status.success {
  border: 1px solid #86EFAC;
  background: #F0FDF4;
  color: #166534;
}

.auth-status.error {
  border: 1px solid #FCA5A5;
  background: #FEF2F2;
  color: #B91C1C;
}

.register-link {
  margin: 0;
  text-align: center;
  color: #475569;
  font-size: 14px;
}

.staff-switch-footer {
  padding-top: 14px;
  border-top: 1px solid #F1F5F9;
  text-align: center;
}

.subtle-staff-link {
  border: 0;
  background: transparent;
  color: #64748B;
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
}

.subtle-staff-link:hover {
  color: #0F766E;
  text-decoration: underline;
}

@media (max-width: 960px) {
  .auth-login-page {
    grid-template-columns: 1fr;
  }

  .brand-panel {
    padding: 28px 20px;
  }
}
</style>
