<script setup lang="ts">
import { BookHeart, Calendar, HeartPulse, Menu, X } from "lucide-vue-next";
import { computed, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import {
  aboutRoutePath,
  authLoginRoutePath,
  blogListRoutePath,
  bookingRoutePath,
  contactRoutePath,
  doctorsRoutePath,
  faqRoutePath,
  homeRoutePath,
  patientDashboardRoutePath,
  pricingRoutePath,
  servicesRoutePath
} from "../router/paths";
import { readPatientSession } from "../services/patientSession";

const props = withDefaults(
  defineProps<{
    brandName?: string;
    logoUrl?: string | null;
  }>(),
  {
    brandName: "Phòng khám Đa khoa An Tâm",
    logoUrl: null
  }
);

const emit = defineEmits<{
  bookingClick: [];
}>();

const route = useRoute();
const mobileMenuOpen = ref(false);
const logoLoadFailed = ref(false);

watch(
  () => props.logoUrl,
  () => {
    logoLoadFailed.value = false;
  }
);

const cleanBrandName = computed(() => {
  const raw = props.brandName?.trim() || "";
  if (!raw || raw.toLowerCase() === "demo clinic" || raw.toLowerCase().includes("smoke clinic")) {
    return "Phòng khám Đa khoa An Tâm";
  }
  return raw;
});

const showLogoImage = computed(() => {
  const url = props.logoUrl?.trim();
  return Boolean(url && !logoLoadFailed.value);
});

const patientSession = computed(() => {
  // Cập nhật trạng thái đăng nhập mỗi khi chuyển trang
  void route.fullPath;
  return readPatientSession();
});

const patientPortalTarget = computed(() =>
  patientSession.value ? patientDashboardRoutePath : `${authLoginRoutePath}?tab=patient`
);

const patientPortalTooltip = computed(() =>
  patientSession.value
    ? "Mở Sổ khám bệnh điện tử của bạn"
    : "Tra cứu kết quả xét nghiệm, đơn thuốc & lịch sử khám"
);

const navItems = [
  { label: "Trang chủ", to: homeRoutePath },
  { label: "Giới thiệu", to: aboutRoutePath },
  { label: "Dịch vụ", to: servicesRoutePath },
  { label: "Bác sĩ", to: doctorsRoutePath },
  { label: "Bảng giá", to: pricingRoutePath },
  { label: "Cẩm nang", to: blogListRoutePath },
  { label: "Hỏi đáp", to: faqRoutePath },
  { label: "Liên hệ", to: contactRoutePath }
] as const;

function isRouteActive(target: string): boolean {
  if (target === "/") {
    return route.path === "/";
  }
  return route.path === target || route.path.startsWith(`${target}/`);
}

function toggleMobileMenu() {
  mobileMenuOpen.value = !mobileMenuOpen.value;
}

function closeMobileMenu() {
  mobileMenuOpen.value = false;
}
</script>

<template>
  <header class="v3-public-header">
    <div class="v3-header-inner">
      <RouterLink :to="homeRoutePath" class="v3-brand-mark" aria-label="Về trang chủ" @click="closeMobileMenu">
        <img
          v-if="showLogoImage"
          :src="props.logoUrl!"
          :alt="cleanBrandName"
          class="v3-brand-logo"
          @error="logoLoadFailed = true"
        />
        <span v-else class="v3-brand-icon" aria-hidden="true">
          <HeartPulse :size="20" :stroke-width="2" />
        </span>
        <strong class="v3-brand-title">{{ cleanBrandName }}</strong>
      </RouterLink>

      <nav class="v3-nav-links" aria-label="Điều hướng chính">
        <RouterLink
          v-for="item in navItems"
          :key="item.to"
          :to="item.to"
          :class="{ active: isRouteActive(item.to) }"
        >
          {{ item.label }}
        </RouterLink>
      </nav>

      <div class="v3-header-actions">
        <RouterLink
          :to="patientPortalTarget"
          class="v3-portal-link"
          :class="{ active: isRouteActive('/patient') || isRouteActive('/auth') }"
          :title="patientPortalTooltip"
        >
          <BookHeart :size="16" :stroke-width="1.9" aria-hidden="true" />
          <span>Sổ khám bệnh</span>
        </RouterLink>

        <RouterLink
          :to="bookingRoutePath"
          class="v3-booking-cta"
          aria-label="Đặt lịch khám ngay"
          title="Đặt lịch khám trong 60 giây — Không cần đăng ký tài khoản"
          @click="emit('bookingClick')"
        >
          <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
          <span class="v3-cta-full">Đặt lịch khám ngay</span>
          <span class="v3-cta-short">Đặt lịch</span>
        </RouterLink>

        <button
          type="button"
          class="v3-mobile-toggle"
          :aria-expanded="mobileMenuOpen"
          aria-controls="v3-mobile-nav-drawer"
          :aria-label="mobileMenuOpen ? 'Đóng menu điều hướng' : 'Mở menu điều hướng'"
          @click="toggleMobileMenu"
        >
          <X v-if="mobileMenuOpen" :size="20" :stroke-width="2" aria-hidden="true" />
          <Menu v-else :size="20" :stroke-width="2" aria-hidden="true" />
        </button>
      </div>
    </div>

    <div v-if="mobileMenuOpen" id="v3-mobile-nav-drawer" class="v3-mobile-drawer">
      <nav aria-label="Điều hướng di động">
        <RouterLink
          v-for="item in navItems"
          :key="item.to"
          :to="item.to"
          :class="{ active: isRouteActive(item.to) }"
          @click="closeMobileMenu"
        >
          {{ item.label }}
        </RouterLink>

        <div class="v3-mobile-divider" aria-hidden="true"></div>

        <RouterLink :to="patientPortalTarget" class="v3-mobile-portal" @click="closeMobileMenu">
          <BookHeart :size="18" :stroke-width="1.9" aria-hidden="true" />
          <span>
            <strong>Sổ khám bệnh</strong>
            <small>Tra cứu kết quả xét nghiệm, đơn thuốc & lịch sử khám</small>
          </span>
        </RouterLink>

        <RouterLink
          :to="bookingRoutePath"
          class="v3-mobile-booking"
          @click="() => { closeMobileMenu(); emit('bookingClick'); }"
        >
          <span class="v3-mobile-booking-main">
            <Calendar :size="18" :stroke-width="2" aria-hidden="true" />
            <strong>Đặt lịch khám ngay</strong>
          </span>
          <small class="v3-mobile-booking-sub">Không cần đăng nhập · 60 giây</small>
        </RouterLink>
      </nav>
    </div>
  </header>
</template>

<style scoped>
.v3-public-header {
  position: sticky;
  top: 0;
  z-index: 40;
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  background: var(--color-surface-glass-strong, rgba(255, 255, 255, 0.94));
  backdrop-filter: var(--backdrop-blur-glass, blur(14px) saturate(160%));
  -webkit-backdrop-filter: var(--backdrop-blur-glass, blur(14px) saturate(160%));
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.v3-header-inner {
  width: min(1320px, calc(100% - 32px));
  min-height: 76px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  min-width: 0;
}

.v3-brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: var(--color-text-primary, #0F172A);
  text-decoration: none;
  font-size: 16px;
  font-weight: 700;
  flex-shrink: 0;
  min-width: 0;
  max-width: 290px;
}

.v3-brand-title {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.v3-brand-icon {
  display: inline-grid;
  place-items: center;
  width: 38px;
  height: 38px;
  border-radius: 12px;
  background: var(--gradient-brand-teal, linear-gradient(135deg, #0D9488 0%, #0F766E 100%));
  color: #FFFFFF;
  flex-shrink: 0;
  box-shadow: var(--shadow-brand-button, 0 4px 12px rgba(13, 148, 136, 0.24));
}

.v3-brand-logo {
  width: 38px;
  height: 38px;
  border-radius: 12px;
  object-fit: cover;
  flex-shrink: 0;
}

.v3-nav-links {
  display: flex;
  align-items: center;
  gap: 2px;
  min-width: 0;
}

.v3-nav-links a {
  padding: 8px 9px;
  border-radius: 999px;
  color: var(--color-text-secondary, #475569);
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.v3-nav-links a:hover,
.v3-nav-links a.active {
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
}

.v3-header-actions {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.v3-portal-link {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 14px;
  border: 1px solid var(--color-input-border, #CBD5E1);
  border-radius: 999px;
  background: #FFFFFF;
  color: var(--color-text-primary, #0F172A);
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease, box-shadow 150ms ease;
}

.v3-portal-link:hover,
.v3-portal-link.active {
  border-color: var(--color-brand-primary, #0D9488);
  color: var(--color-brand-primary-strong, #0F766E);
  background: var(--color-surface-hero-mint, #F0FDFA);
}

.v3-portal-link:focus-visible,
.v3-booking-cta:focus-visible,
.v3-mobile-toggle:focus-visible,
.v3-brand-mark:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring-offset, 0 0 0 2px #FFFFFF, 0 0 0 4px rgba(13, 148, 136, 0.52));
}

.v3-booking-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 18px;
  border-radius: 999px;
  background: var(--gradient-brand-teal, linear-gradient(135deg, #0D9488 0%, #0F766E 100%));
  color: #FFFFFF;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  box-shadow: var(--shadow-brand-button, 0 6px 16px rgba(13, 148, 136, 0.25));
  transition: background 180ms ease, box-shadow 180ms ease, transform 150ms ease;
}

.v3-booking-cta :deep(svg) {
  flex-shrink: 0;
}

.v3-cta-short {
  display: none;
}

.v3-booking-cta:hover {
  background: var(--gradient-brand-teal-hover, linear-gradient(135deg, #0F766E 0%, #115E59 100%));
  box-shadow: var(--shadow-brand-button-hover, 0 8px 20px -4px rgba(13, 148, 136, 0.36));
  transform: translateY(-1px);
}

.v3-mobile-toggle {
  display: none;
  width: 44px;
  height: 44px;
  flex: 0 0 auto;
  place-items: center;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 12px;
  background: #FFFFFF;
  color: var(--color-text-primary, #0F172A);
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.v3-mobile-toggle:hover {
  border-color: var(--color-brand-primary, #0D9488);
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
}

.v3-mobile-drawer {
  display: none;
  border-top: 1px solid var(--color-border-subtle, #E2E8F0);
  background: #FFFFFF;
  padding: 16px;
  box-shadow: var(--shadow-elevation-3, 0 16px 32px rgba(15, 23, 42, 0.08));
}

.v3-mobile-drawer nav {
  display: grid;
  gap: 6px;
}

.v3-mobile-drawer a {
  padding: 11px 14px;
  border-radius: 12px;
  color: #334155;
  font-size: 14.5px;
  font-weight: 600;
  text-decoration: none;
}

.v3-mobile-drawer a.active {
  background: #F0FDFA;
  color: #0F766E;
}

.v3-mobile-divider {
  height: 1px;
  background: #E2E8F0;
  margin: 6px 0;
}

.v3-mobile-portal {
  display: flex;
  align-items: center;
  gap: 12px;
  border: 1px solid #CBD5E1;
  background: #F8FAFC;
}

.v3-mobile-portal span {
  display: grid;
  gap: 2px;
}

.v3-mobile-portal strong {
  color: #0F172A;
  font-size: 14px;
}

.v3-mobile-portal small {
  color: #64748B;
  font-size: 12px;
  font-weight: 500;
}

.v3-mobile-drawer a.v3-mobile-booking {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 3px;
  min-height: 56px;
  padding: 12px 16px;
  border-radius: 16px;
  background: var(--gradient-brand-teal, linear-gradient(135deg, #0D9488 0%, #0F766E 100%));
  color: #FFFFFF;
  text-align: center;
  margin-top: 4px;
  box-shadow: var(--shadow-brand-button);
}

.v3-mobile-booking-main {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
}

.v3-mobile-booking-main strong {
  color: #FFFFFF;
  font-size: 15px;
  font-weight: 700;
  line-height: 20px;
}

.v3-mobile-booking-sub {
  color: rgba(255, 255, 255, 0.88);
  font-size: 12px;
  font-weight: 500;
  line-height: 16px;
}

@media (max-width: 1180px) {
  .v3-nav-links {
    display: none;
  }

  .v3-mobile-toggle {
    display: inline-grid;
  }

  .v3-mobile-drawer {
    display: block;
  }
}

@media (max-width: 640px) {
  .v3-header-inner {
    width: calc(100% - 24px);
    min-height: 68px;
    gap: 8px;
  }

  .v3-portal-link {
    display: none;
  }

  .v3-brand-mark {
    flex: 1 1 auto;
    min-width: 0;
    max-width: none;
    gap: 8px;
    font-size: 14.5px;
  }

  .v3-brand-icon,
  .v3-brand-logo {
    width: 34px;
    height: 34px;
    border-radius: 10px;
  }

  .v3-header-actions {
    gap: 8px;
  }

  .v3-booking-cta {
    min-height: 44px;
    padding: 0 14px;
    font-size: 13px;
    gap: 6px;
  }

  .v3-cta-full {
    display: none;
  }

  .v3-cta-short {
    display: inline;
  }
}

@media (max-width: 360px) {
  .v3-header-inner {
    width: calc(100% - 20px);
    gap: 6px;
  }

  .v3-brand-mark {
    font-size: 13.5px;
    gap: 6px;
  }

  .v3-booking-cta {
    padding: 0 11px;
    font-size: 12.5px;
  }

  .v3-booking-cta :deep(svg) {
    display: none;
  }
}
</style>
