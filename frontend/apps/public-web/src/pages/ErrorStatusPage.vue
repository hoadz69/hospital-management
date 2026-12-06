<script setup lang="ts">
import {
  ArrowRight,
  CalendarCheck,
  Home,
  Phone,
  RefreshCw,
  Search,
  Stethoscope,
  Tag,
  Users
} from "lucide-vue-next";
import { computed, onMounted, onUnmounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { WebsiteSettings } from "@clinic-saas/shared-types";
import MedicalEditorialArtwork, {
  type MedicalEditorialArtworkVariant
} from "../components/MedicalEditorialArtwork.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import {
  bookingRoutePath,
  contactRoutePath,
  doctorsRoutePath,
  homeRoutePath,
  pricingRoutePath,
  searchRoutePath,
  servicesRoutePath
} from "../router/paths";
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

const artworkVariant = computed<MedicalEditorialArtworkVariant>(() => {
  if (variant.value === "tenant-suspended") return "status-suspended";
  return `status-${variant.value}`;
});

const formattedCountdown = computed(() => {
  const mins = Math.floor(maintenanceSeconds.value / 60);
  const secs = maintenanceSeconds.value % 60;
  return `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
});

const quickExitLinks = [
  {
    title: "Dịch vụ chuyên khoa",
    description: "Xem danh mục gói khám & dịch vụ y tế",
    to: servicesRoutePath,
    icon: Stethoscope
  },
  {
    title: "Đội ngũ bác sĩ",
    description: "Tra cứu bác sĩ & lịch tiếp đón",
    to: doctorsRoutePath,
    icon: Users
  },
  {
    title: "Bảng giá công khai",
    description: "Tham khảo chi phí & quyền lợi BHYT",
    to: pricingRoutePath,
    icon: Tag
  },
  {
    title: "Tìm kiếm nhanh",
    description: "Tìm theo chuyên khoa, triệu chứng, bài viết",
    to: searchRoutePath,
    icon: Search
  }
];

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
          "Trang có thể đã được di chuyển hoặc địa chỉ URL chưa chính xác. Bạn có thể quay về trang chủ, đặt lịch khám hoặc chọn nhanh các mục bên dưới.",
        primaryLabel: "Về Trang chủ",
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
      <div class="status-card" :class="{ 'is-404': variant === '404' }">
        <div class="status-artwork">
          <MedicalEditorialArtwork :variant="artworkVariant" />
        </div>

        <span class="status-pill">{{ statusConfig.pill }}</span>
        <div class="status-code num-value">{{ statusConfig.code }}</div>
        <h1>{{ statusConfig.title }}</h1>
        <p class="status-desc">{{ statusConfig.description }}</p>

        <!-- Maintenance Countdown (503) -->
        <div v-if="variant === '503'" class="countdown-box" aria-live="polite">
          <span>Thời gian dự kiến hoàn tất bảo trì</span>
          <strong class="num-value">{{ formattedCountdown }}</strong>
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
              <dd><a :href="`tel:${brand.phone}`" class="num-value">{{ brand.phone }}</a></dd>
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

        <!-- Actions -->
        <div class="status-actions">
          <template v-if="variant === '404'">
            <RouterLink :to="homeRoutePath" class="btn-primary">
              <Home :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Về Trang chủ</span>
            </RouterLink>
            <RouterLink :to="bookingRoutePath" class="btn-secondary">
              <CalendarCheck :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám ngay</span>
            </RouterLink>
          </template>
          <template v-else>
            <button
              v-if="statusConfig.primaryIsReload"
              type="button"
              class="btn-primary"
              @click="reloadPage"
            >
              <RefreshCw :size="16" :stroke-width="2" aria-hidden="true" />
              <span>{{ statusConfig.primaryLabel }}</span>
            </button>
            <RouterLink v-else :to="homeRoutePath" class="btn-primary">
              <Home :size="16" :stroke-width="2" aria-hidden="true" />
              <span>{{ statusConfig.primaryLabel }}</span>
            </RouterLink>

            <RouterLink :to="contactRoutePath" class="btn-secondary">
              <Phone :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Liên hệ hỗ trợ</span>
            </RouterLink>
          </template>
        </div>

        <RouterLink v-if="variant === '404'" :to="contactRoutePath" class="support-inline-link">
          <span>Cần hỗ trợ tìm thông tin? Liên hệ hỗ trợ</span>
          <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
        </RouterLink>

        <!-- Khối 4 Lối Thoát Nhanh (2x2 Desktop / 1 cột Mobile) cho biến thể 404 -->
        <div v-if="variant === '404'" class="quick-exits-wrap">
          <p class="quick-exits-heading">Hoặc truy cập nhanh các trang phổ biến</p>
          <div class="quick-exits-grid">
            <RouterLink
              v-for="item in quickExitLinks"
              :key="item.to"
              :to="item.to"
              class="quick-exit-card"
            >
              <span class="exit-icon" aria-hidden="true">
                <component :is="item.icon" :size="18" :stroke-width="2" />
              </span>
              <span class="exit-copy">
                <strong>{{ item.title }}</strong>
                <small>{{ item.description }}</small>
              </span>
              <ArrowRight :size="15" :stroke-width="2" class="exit-arrow" aria-hidden="true" />
            </RouterLink>
          </div>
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
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 42%);
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.status-section {
  display: grid;
  place-items: center;
  padding: 48px 16px 64px;
}

.status-card {
  width: min(720px, 100%);
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 24px;
  padding: 40px 36px;
  text-align: center;
  box-shadow: 0 18px 44px rgba(15, 23, 42, 0.06);
  display: grid;
  justify-items: center;
  gap: 14px;
}

.status-artwork {
  width: min(260px, 100%);
  height: 140px;
}

.status-pill {
  padding: 6px 14px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.status-code {
  font-size: clamp(42px, 6.5vw, 64px);
  font-weight: 800;
  color: #0F766E;
  line-height: 1.05;
  letter-spacing: -0.02em;
}

.status-card h1 {
  margin: 0;
  font-size: clamp(22px, 3vw, 28px);
  font-weight: 700;
  line-height: 1.3;
}

.status-desc {
  margin: 0;
  max-width: 540px;
  color: #475569;
  font-size: 15px;
  line-height: 1.65;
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
  font-weight: 800;
  color: #14B8A6;
}

.suspended-contact-box {
  width: 100%;
  text-align: left;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px;
}

.suspended-contact-box h2 {
  margin: 0 0 12px;
  font-size: 15px;
  font-weight: 700;
}

.suspended-contact-box dl {
  margin: 0;
  display: grid;
  gap: 8px;
}

.suspended-contact-box dl > div {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 10px;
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
  color: #0F766E;
  text-decoration: none;
}

.status-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 12px;
  margin-top: 6px;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font: inherit;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.btn-primary {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.btn-secondary:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.support-inline-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
}

.support-inline-link:hover {
  color: #0D9488;
}

.quick-exits-wrap {
  width: 100%;
  margin-top: 14px;
  padding-top: 22px;
  border-top: 1px solid #E2E8F0;
  text-align: left;
}

.quick-exits-heading {
  margin: 0 0 14px;
  text-align: center;
  font-size: 12.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.06em;
  color: #64748B;
}

.quick-exits-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.quick-exit-card {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #0F172A;
  text-decoration: none;
  transition: border-color 150ms ease, background-color 150ms ease, transform 150ms ease;
}

.quick-exit-card:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  transform: translateY(-1px);
}

.exit-icon {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  background: #FFFFFF;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.exit-copy {
  flex: 1;
  min-width: 0;
  display: grid;
  gap: 2px;
}

.exit-copy strong {
  font-size: 14px;
  font-weight: 700;
  color: #0F172A;
}

.exit-copy small {
  font-size: 12px;
  color: #64748B;
  line-height: 1.4;
}

.exit-arrow {
  color: #0F766E;
  flex-shrink: 0;
}

@media (max-width: 640px) {
  .status-card {
    padding: 28px 20px;
  }

  .quick-exits-grid {
    grid-template-columns: 1fr;
  }

  .status-actions {
    flex-direction: column;
    width: 100%;
  }

  .btn-primary,
  .btn-secondary {
    width: 100%;
    justify-content: center;
    box-sizing: border-box;
  }
}
</style>
