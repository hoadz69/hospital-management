<script setup lang="ts">
import {
  Calendar,
  CalendarPlus,
  FlaskConical,
  Home,
  MessageSquareHeart,
  RefreshCw,
  UserRound
} from "lucide-vue-next";
import type { Component } from "vue";
import { RouterLink } from "vue-router";
import { bookingRoutePath } from "../router/paths";
import {
  createPatientMobileRefreshDraft,
  patientMobileTabs,
  type PatientMobileTabId
} from "./patientMobileNavModel";

defineProps<{
  activeTab?: PatientMobileTabId;
}>();

const emit = defineEmits<{
  pending: [message: string];
}>();

const tabIcons: Record<PatientMobileTabId, Component> = {
  home: Home,
  appointments: Calendar,
  labs: FlaskConical,
  messages: MessageSquareHeart,
  account: UserRound
};

function refreshMobilePortal() {
  emit("pending", createPatientMobileRefreshDraft().message);
}
</script>

<template>
  <div class="patient-mobile-shell" aria-label="Điều hướng Sổ khám bệnh trên di động">
    <button class="mobile-refresh" type="button" @click="refreshMobilePortal">
      <RefreshCw :size="16" :stroke-width="2" aria-hidden="true" />
      <span>Làm mới dữ liệu</span>
    </button>

    <RouterLink :to="bookingRoutePath" class="mobile-booking-fab">
      <CalendarPlus :size="18" :stroke-width="2" aria-hidden="true" />
      <span>Đặt lịch</span>
    </RouterLink>

    <nav class="mobile-tabbar" aria-label="Danh mục Sổ khám bệnh">
      <RouterLink
        v-for="tab in patientMobileTabs"
        :key="tab.id"
        class="mobile-tab"
        :class="{ active: activeTab === tab.id }"
        :to="tab.target"
        :aria-current="activeTab === tab.id ? 'page' : undefined"
      >
        <span class="mobile-tab-icon" aria-hidden="true">
          <component :is="tabIcons[tab.id]" :size="18" :stroke-width="1.9" />
        </span>
        <strong>{{ tab.label }}</strong>
      </RouterLink>
    </nav>

    <div class="mobile-safe-area" aria-hidden="true"></div>
  </div>
</template>

<style scoped>
.patient-mobile-shell {
  display: none;
}

@media (max-width: 620px) {
  .patient-mobile-shell {
    display: block;
  }

  .mobile-refresh,
  .mobile-booking-fab,
  .mobile-tab {
    box-sizing: border-box;
    font: inherit;
    font-weight: 600;
  }

  .mobile-refresh {
    display: flex;
    width: min(calc(100% - 28px), 1180px);
    min-height: 44px;
    align-items: center;
    justify-content: center;
    gap: 8px;
    margin: 12px auto 0;
    border: 1px solid var(--color-border-subtle, #E2E8F0);
    border-radius: 999px;
    background: var(--color-surface-elevated, #FFFFFF);
    color: var(--color-brand-primary-strong, #0F766E);
    cursor: pointer;
  }

  .mobile-booking-fab {
    position: fixed;
    right: 16px;
    bottom: calc(84px + env(safe-area-inset-bottom, 0px));
    z-index: 35;
    display: inline-flex;
    min-height: 48px;
    align-items: center;
    justify-content: center;
    gap: 8px;
    border-radius: 999px;
    background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
    color: #FFFFFF;
    box-shadow: 0 8px 20px rgba(13, 148, 136, 0.32);
    padding: 0 18px;
    text-decoration: none;
    font-weight: 700;
  }

  .mobile-tabbar {
    position: fixed;
    right: 0;
    bottom: 0;
    left: 0;
    z-index: 30;
    display: grid;
    grid-template-columns: repeat(5, minmax(0, 1fr));
    gap: 4px;
    border-top: 1px solid var(--color-border-subtle, #E2E8F0);
    background: rgba(255, 255, 255, 0.97);
    backdrop-filter: blur(10px);
    padding: 8px 8px calc(8px + env(safe-area-inset-bottom, 0px));
  }

  .mobile-tab {
    display: grid;
    min-width: 0;
    min-height: 54px;
    place-items: center;
    gap: 4px;
    border: 0;
    border-radius: 12px;
    background: transparent;
    color: var(--color-text-secondary, #475569);
    cursor: pointer;
    padding: 4px;
    text-align: center;
    text-decoration: none;
  }

  .mobile-tab-icon {
    display: grid;
    width: 28px;
    height: 28px;
    place-items: center;
    border-radius: 999px;
    color: inherit;
  }

  .mobile-tab strong {
    max-width: 100%;
    overflow: hidden;
    font-size: 11px;
    line-height: 14px;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .mobile-tab.active {
    background: #F0FDFA;
    color: #0F766E;
  }

  .mobile-tab.active .mobile-tab-icon {
    background: #CCFBF1;
    color: #0F766E;
  }

  .mobile-safe-area {
    height: calc(104px + env(safe-area-inset-bottom, 0px));
  }
}
</style>
