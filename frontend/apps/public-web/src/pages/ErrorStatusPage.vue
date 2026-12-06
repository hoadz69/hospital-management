<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { contactRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";
import { getLastKnownTenantStatus } from "../services/tenantStatusCache";

type StatusVariant = "404" | "500" | "503" | "tenant-suspended";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const maintenanceSeconds = ref(15 * 60);
let countdownTimer: ReturnType<typeof setInterval> | null = null;

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const tenantStatus = computed(() => getLastKnownTenantStatus());

const variant = computed<StatusVariant>(() => {
  const raw = String(route.params.code ?? route.query.mode ?? "").trim().toLowerCase();
  if (raw === "500") return "500";
  if (raw === "503" || raw === "maintenance") return "503";
  if (raw === "tenant-suspended" || raw === "suspended") return "tenant-suspended";
  return "404";
});

const formattedCountdown = computed(() => {
  const mins = Math.floor(maintenanceSeconds.value / 60);
  const secs = maintenanceSeconds.value % 60;
  return `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
});

const statusConfig = computed(() => {
  switch (variant.value) {
    case "500":
      return {
        code: "500",
        pill: "Lỗi hệ thống tạm thời",
        title: "Máy chủ đang gặp sự cố ngoài ý muốn",
        description:
          "Yêu cầu của bạn chưa thể hoàn tất ngay lúc này. Đội ngũ kỹ thuật đã ghi nhận và đang xử lý.",
        primaryLabel: "Tải lại trang",
        primaryIsReload: true
      };
    case "503":
      return {
        code: "503",
        pill: "Bảo trì định kỳ",
        title: "Hệ thống đang được nâng cấp",
        description:
          "Phòng khám đang bảo trì hạ tầng để cải thiện tốc độ đặt lịch và bảo mật hồ sơ bệnh án.",
        primaryLabel: "Thử truy cập lại",
        primaryIsReload: true
      };
    case "tenant-suspended":
      return {
        code: "TẠM NGƯNG",
        pill: "Trạng thái phòng khám",
        title: "Phòng khám tạm ngừng tiếp nhận trực tuyến",
        description: `${tenantStatus.value?.displayName || brand.value.brandName} hiện đang tạm ngừng hoạt động trên nền tảng. Vui lòng liên hệ trực tiếp bộ phận hỗ trợ của phòng khám.`,
        primaryLabel: "Kiểm tra lại trạng thái",
        primaryIsReload: true
      };
    default:
      return {
        code: "404",
        pill: "Không tìm thấy trang",
        title: "Đường dẫn bạn truy cập không tồn tại",
        description:
          "Trang có thể đã được di chuyển hoặc địa chỉ URL chưa chính xác. Bạn có thể quay về trang chủ hoặc đặt lịch khám.",
        primaryLabel: "Về trang chủ",
        primaryIsReload: false
      };
  }
});

function reloadPage() {
  if (typeof window !== "undefined") {
    window.location.assign(homeRoutePath);
  }
}

onMounted(async () => {
  countdownTimer = setInterval(() => {
    if (maintenanceSeconds.value > 0) {
      maintenanceSeconds.value -= 1;
    }
  }, 1000);

  try {
    const res = await publicWebsiteClient.getWebsiteSnapshot();
    settings.value = res.data.settings;
  } catch {
    // Keep fallback brand contact info
  }
});

onUnmounted(() => {
  if (countdownTimer) {
    clearInterval(countdownTimer);
  }
});
</script>

<template>
  <main class="v3-status-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: statusConfig.pill }
      ]"
    />

    <section class="status-section">
      <div class="status-card">
        <span class="status-pill">{{ statusConfig.pill }}</span>
        <div class="status-code">{{ statusConfig.code }}</div>
        <h1>{{ statusConfig.title }}</h1>
        <p class="status-desc">{{ statusConfig.description }}</p>

        <!-- Maintenance Countdown (503) -->
        <div v-if="variant === '503'" class="countdown-box" aria-live="polite">
          <span>Thời gian dự kiến hoàn tất bảo trì</span>
          <strong>{{ formattedCountdown }}</strong>
        </div>

        <!-- Tenant Suspended Contact Info -->
        <div v-if="variant === 'tenant-suspended'" class="suspended-contact-box">
          <h2>Thông tin liên hệ phòng khám</h2>
          <dl>
            <div>
              <dt>Đơn vị</dt>
              <dd>{{ tenantStatus?.displayName || brand.brandName }}</dd>
            </div>
            <div>
              <dt>Hotline hỗ trợ</dt>
              <dd><a :href="`tel:${brand.phone}`">{{ brand.phone }}</a></dd>
            </div>
            <div>
              <dt>Email</dt>
              <dd><a :href="`mailto:${brand.email}`">{{ brand.email }}</a></dd>
            </div>
            <div>
              <dt>Địa chỉ</dt>
              <dd>{{ brand.address }}</dd>
            </div>
          </dl>
        </div>

        <div class="status-actions">
          <button
            v-if="statusConfig.primaryIsReload"
            type="button"
            class="btn-primary"
            @click="reloadPage"
          >
            {{ statusConfig.primaryLabel }}
          </button>
          <RouterLink v-else :to="homeRoutePath" class="btn-primary">
            {{ statusConfig.primaryLabel }}
          </RouterLink>

          <RouterLink :to="contactRoutePath" class="btn-secondary">Liên hệ hỗ trợ</RouterLink>
        </div>
      </div>
    </section>

    <PublicSiteFooter
      :brand-name="brand.brandName"
      :phone="brand.phone"
      :email="brand.email"
      :address="brand.address"
    />
  </main>
</template>

<style scoped>
.v3-status-page {
  min-height: 100vh;
  display: grid;
  grid-template-rows: auto auto 1fr auto;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.status-section {
  display: grid;
  place-items: center;
  padding: 56px 16px;
}

.status-card {
  width: min(640px, 100%);
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 24px;
  padding: 44px 36px;
  text-align: center;
  box-shadow: 0 16px 40px rgba(15, 23, 42, 0.06);
  display: grid;
  justify-items: center;
  gap: 16px;
}

.status-pill {
  padding: 6px 14px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0D7A72;
  font-size: 12.5px;
  font-weight: 700;
}

.status-code {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(44px, 7vw, 68px);
  font-weight: 900;
  color: #0D7A72;
  line-height: 1;
}

.status-card h1 {
  margin: 0;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(22px, 3vw, 28px);
}

.status-desc {
  margin: 0;
  max-width: 500px;
  color: #475569;
  font-size: 15.5px;
  line-height: 24px;
}

.countdown-box {
  width: 100%;
  max-width: 340px;
  padding: 16px;
  border-radius: 14px;
  background: #0F172A;
  color: #FFFFFF;
  display: grid;
  gap: 6px;
}

.countdown-box span {
  font-size: 12.5px;
  color: #CBD5E1;
}

.countdown-box strong {
  font-family: "JetBrains Mono", monospace;
  font-size: 32px;
  color: #5EEAD4;
}

.suspended-contact-box {
  width: 100%;
  text-align: left;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 20px;
}

.suspended-contact-box h2 {
  margin: 0 0 12px;
  font-size: 15px;
}

.suspended-contact-box dl {
  margin: 0;
  display: grid;
  gap: 8px;
}

.suspended-contact-box dl > div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  font-size: 14px;
}

.suspended-contact-box dt {
  color: #64748B;
}

.suspended-contact-box dd {
  margin: 0;
  font-weight: 600;
}

.suspended-contact-box a {
  color: #0D7A72;
  text-decoration: none;
}

.status-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 12px;
  margin-top: 8px;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  padding: 0 20px;
  border-radius: 12px;
  font: inherit;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.btn-primary {
  border: 0;
  background: #0D7A72;
  color: #FFFFFF;
}

.btn-secondary {
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  color: #0F172A;
}
</style>
