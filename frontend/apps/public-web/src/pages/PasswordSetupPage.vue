<script setup lang="ts">
import { HeartPulse, KeyRound } from "lucide-vue-next";
import { computed, reactive, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import { homeRoutePath } from "../router/paths";
import { publicIdentityClient } from "../services/publicIdentityClient";

const route = useRoute();
const form = reactive({
  newPassword: "",
  confirmPassword: ""
});
const isSubmitting = ref(false);
const statusMessage = ref("");
const errorMessage = ref("");
const activatedTenantId = ref("");

const tokenId = computed(() => readQueryValue(route.query.tokenId));
const token = computed(() => readQueryValue(route.query.token));
const hasToken = computed(() => Boolean(tokenId.value && token.value));

async function submitPasswordSetup() {
  statusMessage.value = "";
  errorMessage.value = "";

  if (!hasToken.value) {
    errorMessage.value = "Liên kết thiết lập mật khẩu không hợp lệ hoặc đã hết hạn. Vui lòng mở lại liên kết trong email mới nhất.";
    return;
  }

  if (form.newPassword.length < 8) {
    errorMessage.value = "Mật khẩu mới cần có tối thiểu 8 ký tự.";
    return;
  }

  if (form.newPassword !== form.confirmPassword) {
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
    errorMessage.value = error instanceof Error ? error.message : "Không thể hoàn tất thiết lập mật khẩu lúc này.";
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
        back-to="/auth/login?tab=patient"
        back-label="Quay lại Đăng nhập"
        :items="[
          { label: 'Trang chủ', to: homeRoutePath },
          { label: 'Đăng nhập', to: '/auth/login?tab=patient' },
          { label: 'Thiết lập mật khẩu' }
        ]"
        compact
      />

      <section class="setup-card" aria-labelledby="password-setup-title">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về trang chủ">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>Phòng khám Đa khoa An Tâm</strong>
        </RouterLink>

        <div class="setup-badge" aria-hidden="true">
          <KeyRound :size="24" :stroke-width="2" />
        </div>

        <div class="heading-copy">
          <p>Kích hoạt tài khoản nhân sự</p>
          <h1 id="password-setup-title">Thiết lập mật khẩu đầu tiên</h1>
          <span>Hoàn tất kích hoạt tài khoản quản trị phòng khám từ email lời mời.</span>
        </div>

        <p v-if="!hasToken" class="setup-status error" role="alert">
          Liên kết thiết lập mật khẩu bị thiếu mã xác thực. Vui lòng mở đúng liên kết trong email lời mời mới nhất.
        </p>

        <form class="setup-form" @submit.prevent="submitPasswordSetup">
          <label for="password-setup-new">
            <span>Mật khẩu mới (tối thiểu 8 ký tự)</span>
            <input
              id="password-setup-new"
              v-model="form.newPassword"
              type="password"
              name="newPassword"
              autocomplete="new-password"
              placeholder="Nhập mật khẩu mới"
              minlength="8"
              required
              :disabled="isSubmitting"
            />
          </label>

          <label for="password-setup-confirm">
            <span>Nhập lại mật khẩu mới</span>
            <input
              id="password-setup-confirm"
              v-model="form.confirmPassword"
              type="password"
              name="confirmPassword"
              autocomplete="new-password"
              placeholder="Nhập lại mật khẩu"
              minlength="8"
              required
              :disabled="isSubmitting"
            />
          </label>

          <button type="submit" :disabled="isSubmitting || !hasToken">
            {{ isSubmitting ? "Đang kích hoạt..." : "Kích hoạt tài khoản" }}
          </button>
        </form>

        <p v-if="statusMessage" class="setup-status success" role="status" aria-live="polite">
          {{ statusMessage }}
        </p>
        <p v-if="errorMessage" class="setup-status error" role="alert">{{ errorMessage }}</p>

        <RouterLink :to="loginRoute" class="back-link">Đi tới màn hình đăng nhập nhân sự →</RouterLink>
      </section>
    </div>
  </main>
</template>

<style scoped>
.password-setup-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: clamp(24px, 5vw, 56px);
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.setup-wrapper {
  width: min(100%, 560px);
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

.setup-badge {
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
  max-width: 440px;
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
  line-height: 1.6;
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

.setup-form input {
  width: 100%;
  box-sizing: border-box;
  min-height: 46px;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  padding: 0 14px;
}

.setup-form input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.setup-form button {
  min-height: 46px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.setup-form button:disabled {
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
</style>
