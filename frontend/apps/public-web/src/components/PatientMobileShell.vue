<script setup lang="ts">
import {
  Calendar,
  FlaskConical,
  Home,
  MessageSquareHeart,
  UserRound
} from "lucide-vue-next";
import type { Component } from "vue";
import { RouterLink } from "vue-router";
import {
  patientMobileTabs,
  type PatientMobileTabId
} from "./patientMobileNavModel";

defineProps<{
  activeTab?: PatientMobileTabId;
}>();

defineEmits<{
  pending: [message: string];
}>();

const tabIcons: Record<PatientMobileTabId, Component> = {
  home: Home,
  appointments: Calendar,
  labs: FlaskConical,
  messages: MessageSquareHeart,
  account: UserRound
};
</script>

<template>
  <div class="patient-mobile-shell" aria-label="Điều hướng Sổ khám bệnh trên di động">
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
          <component :is="tabIcons[tab.id]" :size="18" :stroke-width="activeTab === tab.id ? 2.2 : 1.85" />
        </span>
        <strong>{{ tab.label }}</strong>
      </RouterLink>
    </nav>
  </div>
</template>

<style scoped>
.patient-mobile-shell {
  display: none;
}

@media (max-width: 768px) {
  .patient-mobile-shell {
    display: block;
  }

  .mobile-tabbar {
    position: fixed;
    right: 0;
    bottom: 0;
    left: 0;
    z-index: 40;
    display: grid;
    grid-template-columns: repeat(5, minmax(0, 1fr));
    gap: 2px;
    min-height: 64px;
    box-sizing: border-box;
    border-top: 1px solid #E2E8F0;
    background: rgba(255, 255, 255, 0.97);
    backdrop-filter: blur(12px);
    box-shadow: 0 -4px 18px rgba(15, 23, 42, 0.06);
    padding: 6px 6px calc(6px + env(safe-area-inset-bottom, 0px));
  }

  .mobile-tab {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    min-width: 0;
    min-height: 52px;
    gap: 3px;
    border: 0;
    border-radius: 12px;
    background: transparent;
    color: #64748B;
    font: inherit;
    font-weight: 600;
    padding: 4px 2px;
    text-align: center;
    text-decoration: none;
    transition: color 140ms ease, background-color 140ms ease;
  }

  .mobile-tab-icon {
    display: inline-grid;
    width: 38px;
    height: 28px;
    place-items: center;
    border-radius: 999px;
    color: inherit;
    transition: background-color 140ms ease, color 140ms ease;
  }

  .mobile-tab strong {
    max-width: 100%;
    overflow: hidden;
    font-size: 11px;
    font-weight: 600;
    line-height: 14px;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .mobile-tab.active {
    color: #0F766E;
  }

  .mobile-tab.active .mobile-tab-icon {
    background: #CCFBF1;
    color: #0F766E;
  }

  .mobile-tab.active strong {
    font-weight: 700;
    color: #0F766E;
  }
}
</style>
