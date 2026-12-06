<script setup lang="ts">
import { computed, ref } from "vue";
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
    brandName: "ClinicOS",
    logoUrl: null
  }
);

const emit = defineEmits<{
  bookingClick: [];
}>();

const route = useRoute();
const mobileMenuOpen = ref(false);

const patientSession = computed(() => {
  // Re-evaluate on route navigation
  void route.fullPath;
  return readPatientSession();
});

const patientPortalTarget = computed(() =>
  patientSession.value ? patientDashboardRoutePath : `${authLoginRoutePath}?tab=patient`
);

const patientPortalLabel = computed(() =>
  patientSession.value ? "Cổng bệnh nhân" : "Cổng bệnh nhân"
);

const navItems = [
  { label: "Trang chủ", to: homeRoutePath },
  { label: "Giới thiệu", to: aboutRoutePath },
  { label: "Dịch vụ", to: servicesRoutePath },
  { label: "Bác sĩ", to: doctorsRoutePath },
  { label: "Bảng giá", to: pricingRoutePath },
  { label: "Blog", to: blogListRoutePath },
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
      <RouterLink :to="homeRoutePath" class="v3-brand-mark" aria-label="Trang chủ" @click="closeMobileMenu">
        <img v-if="props.logoUrl" :src="props.logoUrl" :alt="props.brandName" class="v3-brand-logo" />
        <span v-else class="v3-brand-icon" aria-hidden="true">+</span>
        <strong>{{ props.brandName }}</strong>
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
        >
          {{ patientPortalLabel }}
        </RouterLink>
        <RouterLink
          :to="bookingRoutePath"
          class="v3-booking-cta"
          @click="emit('bookingClick')"
        >
          Đặt lịch
        </RouterLink>
        <button
          type="button"
          class="v3-mobile-toggle"
          :aria-expanded="mobileMenuOpen"
          aria-controls="v3-mobile-nav-drawer"
          aria-label="Mở menu điều hướng"
          @click="toggleMobileMenu"
        >
          {{ mobileMenuOpen ? "✕" : "☰" }}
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
        <RouterLink :to="patientPortalTarget" @click="closeMobileMenu">
          {{ patientPortalLabel }}
        </RouterLink>
        <RouterLink
          :to="bookingRoutePath"
          class="v3-mobile-booking"
          @click="() => { closeMobileMenu(); emit('bookingClick'); }"
        >
          Đặt lịch khám ngay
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
  border-bottom: 1px solid #E2E8F0;
  background: rgba(255, 255, 255, 0.96);
  backdrop-filter: blur(10px);
  font-family: "Plus Jakarta Sans", Inter, ui-sans-serif, system-ui, sans-serif;
}

.v3-header-inner {
  width: min(1240px, calc(100% - 32px));
  min-height: 76px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.v3-brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  text-decoration: none;
  font-size: 18px;
  font-weight: 800;
  flex-shrink: 0;
}

.v3-brand-icon {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: #0D7A72;
  color: #FFFFFF;
  font-size: 20px;
  font-weight: 900;
}

.v3-brand-logo {
  width: 34px;
  height: 34px;
  border-radius: 10px;
  object-fit: cover;
}

.v3-nav-links {
  display: flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
  overflow-x: auto;
}

.v3-nav-links a {
  padding: 8px 11px;
  border-radius: 999px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.v3-nav-links a:hover,
.v3-nav-links a.active {
  background: #F0FDFA;
  color: #0D7A72;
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
  min-height: 40px;
  padding: 0 14px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.v3-portal-link:hover,
.v3-portal-link.active {
  border-color: #0D7A72;
  color: #0D7A72;
  background: #F0FDFA;
}

.v3-booking-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 40px;
  padding: 0 18px;
  border-radius: 999px;
  background: #0D7A72;
  color: #FFFFFF;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  box-shadow: 0 4px 12px rgba(13, 122, 114, 0.22);
}

.v3-booking-cta:hover {
  background: #0B655E;
}

.v3-mobile-toggle {
  display: none;
  width: 40px;
  height: 40px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 18px;
  cursor: pointer;
}

.v3-mobile-drawer {
  display: none;
  border-top: 1px solid #E2E8F0;
  background: #FFFFFF;
  padding: 16px;
}

.v3-mobile-drawer nav {
  display: grid;
  gap: 8px;
}

.v3-mobile-drawer a {
  padding: 10px 14px;
  border-radius: 10px;
  color: #334155;
  font-size: 14px;
  font-weight: 600;
  text-decoration: none;
}

.v3-mobile-drawer a.active {
  background: #F0FDFA;
  color: #0D7A72;
}

.v3-mobile-drawer a.v3-mobile-booking {
  background: #0D7A72;
  color: #FFFFFF;
  text-align: center;
  font-weight: 700;
}

@media (max-width: 1080px) {
  .v3-nav-links,
  .v3-portal-link {
    display: none;
  }

  .v3-mobile-toggle,
  .v3-mobile-drawer {
    display: block;
  }
}
</style>
