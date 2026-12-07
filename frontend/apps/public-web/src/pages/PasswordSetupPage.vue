<script setup lang="ts">
import {
  ArrowLeft,
  CheckCircle2,
  Eye,
  EyeOff,
  HeartPulse,
  Home,
  Info,
  KeyRound
} from "lucide-vue-next";
import { computed, onMounted, reactive, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { homeRoutePath } from "../router/paths";
import { publicIdentityClient } from "../services/publicIdentityClient";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const form = reactive({
  newPassword: "",
  confirmPassword: ""
});
const showNewPassword = ref(false);
const showConfirmPassword = ref(false);
const isSubmitting = ref(false);
const statusMessage = ref("");
const errorMessage = ref("");
const activatedTenantId = ref("");
const clinicBrandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");

onMounted(async () => {
  try {
    const snapshot = await publicWebsiteClient.getWebsiteSnapshot();
    clinicBrandName.value = resolveClinicBrandInfo(snapshot.data.settings).brandName;
  } catch {
    // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
  }
});

const tokenId = computed(() => readQueryValue(route.query.tokenId));
const token = computed(() => readQueryValue(route.query.token));
const hasToken = computed(() => Boolean(tokenId.value && token.value));

const isLengthMet = computed(() => form.newPassword.length >= 8);
const isMatchMet = computed(
  () => form.confirmPassword.length > 0 && form.newPassword === form.confirmPassword
);

async function submitPasswordSetup() {
  statusMessage.value = "";
  errorMessage.value = "";

  if (!hasToken.value) {
    errorMessage.value =
      "Liên kết thiết lập mật khẩu không hợp lệ hoặc đã hết hạn. Vui lòng mở lại liên kết trong email mới nhất.";
    return;
  }

  if (!isLengthMet.value) {
    errorMessage.value = "Mật khẩu mới cần có tối thiểu 8 ký tự.";
    return;
  }

  if (!isMatchMet.value) {
    errorMessage.value = "Mật khẩu nhập lại chưa khớp. Vui lòng kiểm tra lại.";
    return;
  }

  isSubmitting.value = true;
  try {
    const response = await publicIdentityClient.completePasswordSetup({
      tokenId: tokenId.value!,
      token: token.value!,
      newPassword: form.newPassword
    });
    statusMessage.value =
      response.status === "active"
        ? "Tài khoản quản trị phòng khám đã được kích hoạt thành công. Bạn có thể quay lại màn hình đăng nhập."
        : "Đã ghi nhận yêu cầu kích hoạt tài khoản.";
    activatedTenantId.value = response.tenantId;
    form.newPassword = "";
    form.confirmPassword = "";
  } catch (error) {
    errorMessage.value =
      error instanceof Error ? error.message : "Không thể hoàn tất thiết lập mật khẩu lúc này.";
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
  query: activatedTenantId.value
    ? { tab: "clinic-admin", tenantId: activatedTenantId.value }
    : { tab: "clinic-admin" }
}));
</script>

<template>
  <main class="password-setup-page">
    <div class="setup-wrapper">
      <PublicPageBreadcrumb
        back-to="/auth/login?tab=clinic-admin"
        back-label="Quay lại Đăng nhập nhân sự"
        :items="[
          { label: 'Trang chủ', to: homeRoutePath },
          { label: 'Đăng nhập nhân sự', to: '/auth/login?tab=clinic-admin' },
          { label: 'Thiết lập mật khẩu' }
        ]"
        compact
      />

      <section class="setup-card" aria-labelledby="password-setup-title">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>{{ clinicBrandName }}</strong>
        </RouterLink>

        <div class="setup-badge" aria-hidden="true">
          <KeyRound :size="24" :stroke-width="2" />
        </div>

        <div class="heading-copy">
          <p>Kích hoạt tài khoản nhân sự</p>
          <h1 id="password-setup-title">Thiết lập mật khẩu đầu tiên</h1>
          <span>Hoàn tất kích hoạt tài khoản quản trị phòng khám từ email lời mời chính thức.</span>
        </div>

        <!-- Trạng thái !hasToken dịu nhẹ kèm 2 nút điều hướng rõ ràng -->
        <section v-if="!hasToken" class="missing-token-notice" role="status" aria-live="polite">
          <div class="notice-head">
            <span class="notice-icon" aria-hidden="true">
              <Info :size="18" :stroke-width="2" />
            </span>
            <div>
              <strong>Liên kết kích hoạt chưa đầy đủ hoặc đã hết hạn</strong>
              <p>
                Vui lòng mở đúng liên kết thiết lập mật khẩu trong email lời mời mới nhất từ phòng khám, hoặc liên hệ quản trị viên để gửi lại lời mời.
              </p>
            </div>
          </div>

          <div class="notice-actions">
            <RouterLink :to="loginRoute" class="notice-primary-btn">
              <ArrowLeft :size="15" :stroke-width="2.1" aria-hidden="true" />
              <span>Quay lại Đăng nhập nhân sự</span>
            </RouterLink>
            <RouterLink :to="homeRoutePath" class="notice-secondary-btn">
              <Home :size="15" :stroke-width="2" aria-hidden="true" />
              <span>Về Trang chủ</span>
            </RouterLink>
          </div>
        </section>

        <form class="setup-form" @submit.prevent="submitPasswordSetup">
          <label for="password-setup-new">
            <span>Mật khẩu mới</span>
            <div class="input-with-toggle">
              <input
                id="password-setup-new"
                v-model="form.newPassword"
                :type="showNewPassword ? 'text' : 'password'"
                name="newPassword"
                autocomplete="new-password"
                placeholder="Nhập mật khẩu mới (tối thiểu 8 ký tự)"
                class="has-toggle"
                minlength="8"
                required
                :disabled="isSubmitting || !hasToken"
              />
              <button
                type="button"
                class="password-toggle-btn"
                :aria-label="showNewPassword ? 'Ẩn mật khẩu mới' : 'Hiện mật khẩu mới'"
                :aria-pressed="showNewPassword"
                @click="showNewPassword = !showNewPassword"
              >
                <EyeOff v-if="showNewPassword" :size="18" :stroke-width="1.9" aria-hidden="true" />
                <Eye v-else :size="18" :stroke-width="1.9" aria-hidden="true" />
              </button>
            </div>
          </label>

          <label for="password-setup-confirm">
            <span>Nhập lại mật khẩu mới</span>
            <div class="input-with-toggle">
              <input
                id="password-setup-confirm"
                v-model="form.confirmPassword"
                :type="showConfirmPassword ? 'text' : 'password'"
                name="confirmPassword"
                autocomplete="new-password"
                placeholder="Nhập lại mật khẩu để xác nhận"
                class="has-toggle"
                minlength="8"
                required
                :disabled="isSubmitting || !hasToken"
              />
              <button
                type="button"
                class="password-toggle-btn"
                :aria-label="showConfirmPassword ? 'Ẩn mật khẩu xác nhận' : 'Hiện mật khẩu xác nhận'"
                :aria-pressed="showConfirmPassword"
                @click="showConfirmPassword = !showConfirmPassword"
              >
                <EyeOff v-if="showConfirmPassword" :size="18" :stroke-width="1.9" aria-hidden="true" />
                <Eye v-else :size="18" :stroke-width="1.9" aria-hidden="true" />
              </button>
            </div>
          </label>

          <!-- Checklist 2 điều kiện trực quan -->
          <div class="password-checklist" aria-label="Tiêu chí mật khẩu" aria-live="polite">
            <span class="check-pill" :class="{ 'is-valid': isLengthMet }">
              <CheckCircle2 :size="15" :stroke-width="2.1" aria-hidden="true" />
              <span>≥ 8 ký tự</span>
            </span>
            <span class="check-pill" :class="{ 'is-valid': isMatchMet }">
              <CheckCircle2 :size="15" :stroke-width="2.1" aria-hidden="true" />
              <span>2 mật khẩu khớp nhau</span>
            </span>
          </div>

          <button type="submit" class="submit-btn" :disabled="isSubmitting || !hasToken">
            {{ isSubmitting ? "Đang kích hoạt..." : "Kích hoạt tài khoản" }}
          </button>
        </form>

        <p v-if="statusMessage" class="setup-status success" role="status" aria-live="polite">
          {{ statusMessage }}
        </p>
        <p v-if="errorMessage" class="setup-status error" role="alert">{{ errorMessage }}</p>

        <RouterLink v-if="hasToken" :to="loginRoute" class="back-link">
          Đi tới màn hình đăng nhập nhân sự →
        </RouterLink>
      </section>
    </div>
  </main>
</template>

<style scoped>
.password-setup-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(20px, 5vw, 56px) 16px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.setup-wrapper {
  width: min(100%, 540px);
  display: grid;
  gap: 16px;
}

.setup-card {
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

.setup-badge {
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

/* Gentle Missing-Token Notice */
.missing-token-notice {
  width: 100%;
  box-sizing: border-box;
  border-radius: 16px;
  border: 1px solid #FDE68A;
  background: #FFFBEB;
  padding: 16px 18px;
  text-align: left;
  display: grid;
  gap: 14px;
}

.notice-head {
  display: flex;
  align-items: flex-start;
  gap: 12px;
}

.notice-icon {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: #FEF3C7;
  color: #B45309;
  flex-shrink: 0;
}

.notice-head strong {
  display: block;
  font-size: 14px;
  color: #92400E;
  margin-bottom: 3px;
}

.notice-head p {
  margin: 0;
  font-size: 13px;
  line-height: 1.55;
  color: #78350F;
}

.notice-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.notice-primary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.notice-secondary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.notice-secondary-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.setup-form {
  width: 100%;
  display: grid;
  gap: 14px;
}

.setup-form label {
  display: grid;
  gap: 6px;
  text-align: left;
}

.setup-form label span {
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
}

.input-with-toggle {
  position: relative;
  display: flex;
  align-items: center;
}

.setup-form input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14.5px;
  padding: 0 14px;
}

.setup-form input.has-toggle {
  padding-right: 48px;
}

.setup-form input:disabled {
  background: #F8FAFC;
  color: #94A3B8;
  cursor: not-allowed;
}

.setup-form input:focus {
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

.password-checklist {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.check-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #64748B;
  font-size: 12.5px;
  font-weight: 600;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.check-pill.is-valid {
  border-color: #A7F3D0;
  background: #ECFDF5;
  color: #059669;
}

.submit-btn {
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

.submit-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.setup-status {
  width: 100%;
  box-sizing: border-box;
  margin: 0;
  border-radius: 12px;
  padding: 12px 14px;
  font-size: 13.5px;
  text-align: left;
}

.setup-status.success {
  border: 1px solid #86EFAC;
  background: #F0FDF4;
  color: #166534;
}

.setup-status.error {
  border: 1px solid #FCA5A5;
  background: #FEF2F2;
  color: #B91C1C;
}

.back-link {
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
}

@media (max-width: 520px) {
  .setup-card {
    padding: 22px 16px;
  }

  .notice-actions {
    display: grid;
    grid-template-columns: 1fr;
  }
}
</style>
