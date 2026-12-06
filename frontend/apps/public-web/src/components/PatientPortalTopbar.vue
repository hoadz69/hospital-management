<script setup lang="ts">
import {
  ArrowLeft,
  CalendarPlus,
  HeartPulse,
  LogOut,
  RefreshCw
} from "lucide-vue-next";
import { computed } from "vue";
import { RouterLink } from "vue-router";
import { patientDashboardProfileTarget } from "./patientDashboardModel";
import {
  bookingRoutePath,
  homeRoutePath,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";

export type PatientPortalSectionId = "dashboard" | "appointments" | "labs" | "messages";

const props = withDefaults(
  defineProps<{
    activeSection: PatientPortalSectionId;
    mobileTitle: string;
    displayName?: string;
    displayInitials?: string;
    isRefreshing?: boolean;
  }>(),
  {
    displayName: "Bệnh nhân",
    displayInitials: "BN",
    isRefreshing: false
  }
);

const emit = defineEmits<{
  refresh: [];
  logout: [];
}>();

const navItems: ReadonlyArray<{
  id: PatientPortalSectionId;
  label: string;
  to: string;
}> = [
  { id: "dashboard", label: "Tổng quan", to: patientDashboardRoutePath },
  { id: "appointments", label: "Lịch hẹn", to: patientAppointmentsRoutePath },
  { id: "labs", label: "Xét nghiệm", to: patientLabResultsRoutePath },
  { id: "messages", label: "Tin nhắn", to: patientMessagesRoutePath }
];

const shortName = computed(() => {
  const clean = props.displayName.trim();
  if (!clean) {
    return "Bệnh nhân";
  }
  const parts = clean.split(/\s+/).filter(Boolean);
  return parts.length <= 2 ? clean : parts.slice(-2).join(" ");
});

const isDashboard = computed(() => props.activeSection === "dashboard");
</script>

<template>
  <header class="portal-header">
    <!-- Desktop Topbar (> 768px): 1 hàng cố định 68px -->
    <div class="desktop-topbar">
      <div class="desktop-topbar-inner">
        <div class="topbar-left">
          <RouterLink
            :to="patientDashboardRoutePath"
            class="brand-mark"
            aria-label="Sổ khám bệnh — Trang tổng quan"
          >
            <span class="brand-icon" aria-hidden="true">
              <HeartPulse :size="18" :stroke-width="2" />
            </span>
            <strong>Sổ khám bệnh</strong>
          </RouterLink>

          <span class="brand-divider" aria-hidden="true"></span>

          <RouterLink :to="homeRoutePath" class="website-back-link">
            <ArrowLeft :size="14" :stroke-width="2.1" aria-hidden="true" />
            <span>Website</span>
          </RouterLink>
        </div>

        <nav class="portal-nav" aria-label="Điều hướng Sổ khám bệnh">
          <RouterLink
            v-for="item in navItems"
            :key="item.id"
            :to="item.to"
            class="portal-nav-link"
            :class="{ 'is-active': activeSection === item.id }"
            :aria-current="activeSection === item.id ? 'page' : undefined"
          >
            {{ item.label }}
          </RouterLink>
        </nav>

        <div class="topbar-right">
          <RouterLink :to="bookingRoutePath" class="topbar-book-btn">
            <CalendarPlus :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch mới</span>
          </RouterLink>

          <RouterLink
            :to="patientDashboardProfileTarget"
            class="profile-chip"
            title="Hồ sơ sức khỏe cá nhân"
          >
            <span class="avatar-circle" aria-hidden="true">{{ displayInitials }}</span>
            <span class="avatar-name">{{ shortName }}</span>
          </RouterLink>

          <button
            type="button"
            class="logout-btn"
            aria-label="Đăng xuất Sổ khám bệnh"
            @click="emit('logout')"
          >
            <LogOut :size="15" :stroke-width="2" aria-hidden="true" />
            <span class="logout-label">Đăng xuất</span>
          </button>
        </div>
      </div>
    </div>

    <!-- Mobile App Bar (<= 768px): 56px gọn chuẩn ứng dụng sức khỏe -->
    <div class="mobile-appbar">
      <div class="mobile-appbar-left">
        <RouterLink
          v-if="isDashboard"
          :to="homeRoutePath"
          class="mobile-website-pill"
          aria-label="Quay lại Website phòng khám"
        >
          <ArrowLeft :size="14" :stroke-width="2.2" aria-hidden="true" />
          <span>Website</span>
        </RouterLink>
        <RouterLink
          v-else
          :to="patientDashboardRoutePath"
          class="mobile-back-icon-btn"
          aria-label="Quay lại Tổng quan Sổ khám bệnh"
        >
          <ArrowLeft :size="18" :stroke-width="2.2" aria-hidden="true" />
        </RouterLink>
      </div>

      <strong class="mobile-appbar-title">{{ mobileTitle }}</strong>

      <div class="mobile-appbar-actions">
        <button
          type="button"
          class="mobile-icon-btn"
          :disabled="isRefreshing"
          aria-label="Làm mới dữ liệu"
          title="Làm mới dữ liệu"
          @click="emit('refresh')"
        >
          <RefreshCw
            :size="17"
            :stroke-width="2"
            :class="{ 'is-spinning': isRefreshing }"
            aria-hidden="true"
          />
        </button>

        <button
          type="button"
          class="mobile-icon-btn"
          aria-label="Đăng xuất"
          title="Đăng xuất"
          @click="emit('logout')"
        >
          <LogOut :size="17" :stroke-width="2" aria-hidden="true" />
        </button>
      </div>
    </div>
  </header>
</template>

<style scoped>
.portal-header {
  position: sticky;
  top: 0;
  z-index: 35;
  background: rgba(255, 255, 255, 0.96);
  backdrop-filter: blur(12px);
  border-bottom: 1px solid #E2E8F0;
}

/* Desktop Topbar */
.desktop-topbar {
  display: block;
}

.desktop-topbar-inner {
  width: min(1240px, calc(100% - 32px));
  height: 68px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  min-width: 0;
}

.topbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-shrink: 0;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  font-size: 16px;
  font-weight: 800;
  letter-spacing: -0.01em;
  text-decoration: none;
  white-space: nowrap;
}

.brand-icon {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 4px 10px rgba(13, 148, 136, 0.24);
  flex-shrink: 0;
}

.brand-divider {
  width: 1px;
  height: 22px;
  background: #E2E8F0;
  flex-shrink: 0;
}

.website-back-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 34px;
  padding: 0 11px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.website-back-link:hover {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.portal-nav {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px;
  border-radius: 999px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  min-width: 0;
}

.portal-nav-link {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 36px;
  padding: 0 15px;
  border-radius: 999px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease, box-shadow 150ms ease;
}

.portal-nav-link:hover {
  color: #0F766E;
  background: rgba(240, 253, 250, 0.7);
}

.portal-nav-link.is-active {
  background: #FFFFFF;
  color: #0F766E;
  font-weight: 700;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.08);
}

.topbar-right {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.topbar-book-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 38px;
  padding: 0 16px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.25);
  transition: transform 140ms ease, box-shadow 140ms ease, filter 140ms ease;
}

.topbar-book-btn,
.topbar-book-btn span,
.topbar-book-btn svg {
  color: #FFFFFF;
}

.topbar-book-btn:hover {
  filter: brightness(0.96);
  transform: translateY(-1px);
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.3);
}

.profile-chip {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 38px;
  padding: 3px 12px 3px 4px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  color: #0F172A;
  text-decoration: none;
  transition: border-color 150ms ease, background-color 150ms ease;
}

.profile-chip:hover {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.avatar-circle {
  display: inline-grid;
  place-items: center;
  width: 30px;
  height: 30px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 800;
  flex-shrink: 0;
}

.avatar-name {
  max-width: 112px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 600;
  color: #1E293B;
}

.logout-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 150ms ease, color 150ms ease, background-color 150ms ease;
}

.logout-btn:hover {
  border-color: #FCA5A5;
  background: #FEF2F2;
  color: #B91C1C;
}

/* Mobile App Bar */
.mobile-appbar {
  display: none;
}

.is-spinning {
  animation: topbar-spin 850ms linear infinite;
}

@keyframes topbar-spin {
  to {
    transform: rotate(360deg);
  }
}

/* Laptop / Tablet compact desktop bar */
@media (max-width: 1120px) {
  .avatar-name {
    display: none;
  }

  .profile-chip {
    padding: 3px;
  }

  .logout-label {
    display: none;
  }

  .logout-btn {
    width: 38px;
    padding: 0;
  }

  .portal-nav-link {
    padding: 0 12px;
    font-size: 13px;
  }
}

/* Mobile <= 768px: Switch to 56px Health App Bar */
@media (max-width: 768px) {
  .desktop-topbar {
    display: none;
  }

  .mobile-appbar {
    display: grid;
    grid-template-columns: minmax(76px, auto) minmax(0, 1fr) auto;
    align-items: center;
    gap: 8px;
    height: 56px;
    padding: 0 12px;
    box-sizing: border-box;
  }

  .mobile-appbar-left {
    display: flex;
    align-items: center;
  }

  .mobile-website-pill {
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
  }

  .mobile-back-icon-btn {
    display: inline-grid;
    place-items: center;
    width: 40px;
    height: 40px;
    border-radius: 12px;
    border: 1px solid #E2E8F0;
    background: #F8FAFC;
    color: #0F172A;
    text-decoration: none;
  }

  .mobile-appbar-title {
    text-align: center;
    font-size: 15.5px;
    font-weight: 700;
    color: #0F172A;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .mobile-appbar-actions {
    display: flex;
    align-items: center;
    justify-content: flex-end;
    gap: 6px;
  }

  .mobile-icon-btn {
    display: inline-grid;
    place-items: center;
    width: 38px;
    height: 38px;
    border-radius: 11px;
    border: 1px solid #E2E8F0;
    background: #FFFFFF;
    color: #334155;
    cursor: pointer;
    padding: 0;
  }

  .mobile-icon-btn:disabled {
    opacity: 0.6;
    cursor: not-allowed;
  }
}

@media (prefers-reduced-motion: reduce) {
  .topbar-book-btn:hover {
    transform: none;
  }

  .is-spinning {
    animation-duration: 1600ms;
  }
}
</style>
