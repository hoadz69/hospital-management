<script setup lang="ts">
import {
  ArrowLeft,
  ArrowRight,
  BarChart3,
  BookHeart,
  Building2,
  Calendar,
  CalendarCheck,
  ClipboardList,
  Eye,
  EyeOff,
  FileHeart,
  FlaskConical,
  HeartPulse,
  Lock,
  MessageSquareHeart,
  ShieldCheck,
  Stethoscope
} from "lucide-vue-next";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import { publicAuthLoginFormFields } from "../components/publicAuthLoginModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, homeRoutePath, patientDashboardRoutePath } from "../router/paths";
import { extractApiErrorMessage, resolveAuthTenantId } from "../services/authTenantHelper";
import { storeClinicAdminSession } from "../services/clinicAdminSession";
import { storePatientSession } from "../services/patientSession";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type LoginMode = "patient" | "clinic-admin";

const route = useRoute();
const router = useRouter();

const activeMode = ref<LoginMode>(resolveInitialMode());
const showPassword = ref(false);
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
const clinicBrandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");

const tenantId = computed(() => readQueryValue(route.query.tenantId) ?? resolvedTenantId.value);
const redirectTarget = computed(() => {
  const raw = readQueryValue(route.query.redirect);
  return raw && raw.startsWith("/") ? raw : patientDashboardRoutePath;
});

const patientBenefits = [
  {
    icon: FlaskConical,
    title: "Xem kết quả xét nghiệm & đơn thuốc",
    detail: "Tra cứu đầy đủ chỉ số cận lâm sàng, nhận xét bác sĩ và đơn thuốc kê đơn ngay trên điện thoại."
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

const staffCapabilities = [
  {
    icon: CalendarCheck,
    title: "Điều phối lịch hẹn & tiếp nhận",
    detail: "Xác nhận lịch hẹn trực tuyến, xếp phòng khám và theo dõi trạng thái bệnh nhân theo thời gian thực."
  },
  {
    icon: ClipboardList,
    title: "Bệnh án điện tử (EMR) & Đơn thuốc",
    detail: "Ghi nhận chẩn đoán, chỉ định cận lâm sàng và đồng bộ kết quả trực tiếp tới Sổ khám bệnh."
  },
  {
    icon: Stethoscope,
    title: "Quản lý bác sĩ, ca trực & bảng giá",
    detail: "Cập nhật lịch làm việc bác sĩ, danh mục dịch vụ và nội dung hiển thị trên Website phòng khám."
  },
  {
    icon: BarChart3,
    title: "Thu ngân & Báo cáo vận hành",
    detail: "Xuất phiếu thu minh bạch, đối soát công suất khám và báo cáo doanh thu theo chuyên khoa."
  }
] as const;

const activeBenefits = computed(() =>
  activeMode.value === "patient" ? patientBenefits : staffCapabilities
);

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
    showPassword.value = false;
    authStatus.value = "";
    authError.value = "";
  }
);

function switchMode(mode: LoginMode) {
  activeMode.value = mode;
  showPassword.value = false;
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
  try {
    const snapshot = await publicWebsiteClient.getWebsiteSnapshot();
    clinicBrandName.value = resolveClinicBrandInfo(snapshot.data.settings).brandName;
  } catch {
    // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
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
    <section
      class="brand-panel"
      :class="{ 'is-staff-mode': activeMode === 'clinic-admin' }"
      aria-labelledby="login-brand-title"
    >
      <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
        <span aria-hidden="true">
          <HeartPulse :size="20" :stroke-width="2" />
        </span>
        <strong>{{ clinicBrandName }}</strong>
      </RouterLink>

      <div class="brand-copy">
        <span class="brand-pill">
          <BookHeart v-if="activeMode === 'patient'" :size="15" :stroke-width="2" aria-hidden="true" />
          <Building2 v-else :size="15" :stroke-width="2" aria-hidden="true" />
          <span>{{ activeMode === "patient" ? "Sổ khám bệnh điện tử" : "Cổng nhân sự nội bộ" }}</span>
        </span>
        <h1 id="login-brand-title">
          {{
            activeMode === "patient"
              ? "Sổ khám bệnh & Tra cứu kết quả khám"
              : "Cổng Nhân Sự & Vận hành Phòng khám"
          }}
        </h1>
        <p>
          {{
            activeMode === "patient"
              ? "Toàn bộ lịch sử khám, kết quả xét nghiệm, đơn thuốc và trao đổi bác sĩ của bạn được lưu trữ bảo mật và đồng bộ xuyên suốt."
              : "Không gian làm việc dành riêng cho bác sĩ, điều dưỡng và quản trị viên điều phối hoạt động khám chữa bệnh hằng ngày."
          }}
        </p>
      </div>

      <div
        class="benefits-list"
        :aria-label="activeMode === 'patient' ? '4 tiện ích của Sổ khám bệnh điện tử' : '4 nghiệp vụ Cổng nhân sự'"
      >
        <article v-for="benefit in activeBenefits" :key="benefit.title" class="benefit-item">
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
        <span>
          {{
            activeMode === "patient"
              ? "Hồ sơ bệnh án được bảo mật riêng tư theo Nghị định 13/2023/NĐ-CP"
              : "Phiên làm việc nội bộ được phân quyền và ghi nhật ký kiểm soát an toàn"
          }}
        </span>
      </div>
    </section>

    <!-- Cột phải Desktop / Khối trên cùng Mobile (order: 1) -->
    <section class="form-panel" aria-labelledby="login-title">
      <div class="form-wrapper">
        <div class="desktop-breadcrumb-wrap">
          <PublicPageBreadcrumb
            :back-to="homeRoutePath"
            back-label="Quay lại Trang chủ"
            :items="[
              { label: 'Trang chủ', to: homeRoutePath },
              { label: activeMode === 'patient' ? 'Sổ khám bệnh' : 'Đăng nhập nhân sự' }
            ]"
            compact
          />
        </div>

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
                  ? "Nhập email và mật khẩu để truy cập hồ sơ khám bệnh cá nhân của bạn."
                  : "Sử dụng tài khoản nội bộ được phòng khám cấp để đăng nhập."
              }}
            </p>
          </div>

          <p v-if="!tenantId" class="auth-status error" role="alert">
            Chưa kết nối được thông tin phòng khám. Vui lòng quay lại trang chủ và mở lại trang đăng nhập.
          </p>

          <form class="login-form" @submit.prevent="submitLogin">
            <label v-for="field in publicAuthLoginFormFields" :key="field.id" :for="`auth-${field.id}`">
              <span>{{ field.label }}</span>
              <div class="input-with-toggle">
                <input
                  :id="`auth-${field.id}`"
                  v-model="formValues[field.id]"
                  :name="field.id"
                  :type="field.id === 'password' ? (showPassword ? 'text' : 'password') : field.type"
                  :autocomplete="field.autocomplete"
                  :placeholder="activeMode === 'clinic-admin' && field.id === 'email' ? 'nhansu@thucphamthuytrang.site' : field.placeholder"
                  :class="{ 'has-toggle': field.id === 'password' }"
                  required
                  :disabled="isSubmitting"
                />
                <button
                  v-if="field.id === 'password'"
                  type="button"
                  class="password-toggle-btn"
                  :aria-label="showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'"
                  :aria-pressed="showPassword"
                  @click="showPassword = !showPassword"
                >
                  <EyeOff v-if="showPassword" :size="18" :stroke-width="1.9" aria-hidden="true" />
                  <Eye v-else :size="18" :stroke-width="1.9" aria-hidden="true" />
                </button>
              </div>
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

        <!-- Hộp đặt lịch nhanh: Secondary Teal button để Primary thuộc về Mở Sổ khám bệnh -->
        <aside v-if="activeMode === 'patient'" class="quick-booking-callout" aria-label="Đặt lịch không cần đăng nhập">
          <div class="callout-copy">
            <strong>Bạn chỉ cần đặt lịch khám mới?</strong>
            <p>Chọn bác sĩ và khung giờ trống chỉ trong 60 giây — không cần tạo tài khoản.</p>
          </div>
          <RouterLink :to="bookingRoutePath" class="callout-booking-btn">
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
.auth-login-page {
  display: grid;
  grid-template-columns: minmax(400px, 560px) minmax(0, 1fr);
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

.brand-panel.is-staff-mode {
  background: linear-gradient(150deg, #0F172A 0%, #134E4A 52%, #0F766E 100%);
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
  font-size: clamp(26px, 3.3vw, 36px);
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
  color: rgba(255, 255, 255, 0.84);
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
  width: min(100%, 500px);
  display: grid;
  gap: 16px;
}

.form-shell {
  display: grid;
  gap: 18px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(22px, 4vw, 32px);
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
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.form-heading h2 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
  line-height: 1.3;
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

.input-with-toggle {
  position: relative;
  display: flex;
  align-items: center;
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
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.login-form input.has-toggle {
  padding-right: 48px;
}

.login-form input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.password-toggle-btn {
  position: absolute;
  right: 4px;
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
  transition: filter 150ms ease, transform 150ms ease;
}

.primary-action:hover:not(:disabled) {
  filter: brightness(0.96);
  transform: translateY(-1px);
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
  padding: 6px 10px;
}

.subtle-staff-link:hover {
  color: #0F766E;
  text-decoration: underline;
}

/* Quick Booking Callout (Secondary Teal Hierarchy) */
.quick-booking-callout {
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1px solid #99F6E4;
  border-radius: 18px;
  padding: 16px 18px;
  display: grid;
  gap: 12px;
}

.callout-copy strong {
  display: block;
  font-size: 14.5px;
  color: #0F766E;
  margin-bottom: 3px;
}

.callout-copy p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.5;
  color: #475569;
}

.callout-booking-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  transition: background-color 150ms ease, color 150ms ease, box-shadow 150ms ease;
}

.callout-booking-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.22);
}

@media (max-width: 960px) {
  .auth-login-page {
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
}
</style>
