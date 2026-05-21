<script setup lang="ts">
import { RouterLink } from "vue-router";
import { bookingRoutePath } from "../router";
import {
  patientMobileRefreshStatus,
  patientMobileTabs,
  patientMobileUnavailableStatus,
  type PatientMobileTabId
} from "./patientMobileNavModel";

defineProps<{
  activeTab?: PatientMobileTabId;
}>();

const emit = defineEmits<{
  pending: [message: string];
}>();

function showMobilePendingStatus(label: string) {
  emit("pending", `${label}: ${patientMobileUnavailableStatus}`);
}
</script>

<template>
  <div class="patient-mobile-shell" aria-label="Patient portal mobile controls">
    <button class="mobile-refresh" type="button" @click="emit('pending', patientMobileRefreshStatus)">
      Lam moi
    </button>

    <RouterLink :to="bookingRoutePath" class="mobile-booking-fab">Dat lich</RouterLink>

    <nav class="mobile-tabbar" aria-label="Patient portal mobile">
      <component
        :is="tab.target ? RouterLink : 'button'"
        v-for="tab in patientMobileTabs"
        :key="tab.id"
        class="mobile-tab"
        :class="{ active: activeTab === tab.id }"
        :to="tab.target"
        :type="tab.target ? undefined : 'button'"
        :aria-current="activeTab === tab.id ? 'page' : undefined"
        @click="tab.target ? undefined : showMobilePendingStatus(tab.label)"
      >
        <span aria-hidden="true">{{ tab.label.slice(0, 1) }}</span>
        <strong>{{ tab.label }}</strong>
      </component>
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
    font-weight: 900;
  }

  .mobile-refresh {
    display: flex;
    width: min(calc(100% - 28px), 1180px);
    min-height: 44px;
    align-items: center;
    justify-content: center;
    margin: var(--space-3) auto 0;
    border: 1px solid var(--color-border-subtle);
    border-radius: var(--radius-pill);
    background: var(--color-surface-elevated);
    color: var(--color-brand-primary);
    cursor: pointer;
  }

  .mobile-booking-fab {
    position: fixed;
    right: 16px;
    bottom: calc(88px + env(safe-area-inset-bottom, 0px));
    z-index: 35;
    display: inline-flex;
    min-height: 52px;
    align-items: center;
    justify-content: center;
    border-radius: var(--radius-pill);
    background: var(--color-brand-primary);
    color: var(--color-on-brand);
    box-shadow: var(--shadow-button);
    padding: 0 var(--space-5);
    text-decoration: none;
  }

  .mobile-tabbar {
    position: fixed;
    right: 0;
    bottom: 0;
    left: 0;
    z-index: 30;
    display: grid;
    grid-template-columns: repeat(5, minmax(0, 1fr));
    gap: var(--space-1);
    border-top: 1px solid var(--color-border-subtle);
    background: color-mix(in srgb, var(--color-surface-elevated) 96%, transparent);
    padding: var(--space-2) var(--space-2) calc(var(--space-2) + env(safe-area-inset-bottom, 0px));
  }

  .mobile-tab {
    display: grid;
    min-width: 0;
    min-height: 56px;
    place-items: center;
    gap: var(--space-1);
    border: 0;
    border-radius: var(--radius-button);
    background: transparent;
    color: var(--color-text-secondary);
    cursor: pointer;
    padding: var(--space-1);
    text-align: center;
    text-decoration: none;
  }

  .mobile-tab span {
    display: grid;
    width: 24px;
    height: 24px;
    place-items: center;
    border-radius: var(--radius-pill);
    background: var(--color-surface-muted);
    color: inherit;
    font-size: 12px;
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
    background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
    color: var(--color-brand-primary);
  }

  .mobile-tab.active span {
    background: var(--color-brand-primary);
    color: var(--color-on-brand);
  }

  .mobile-safe-area {
    height: calc(104px + env(safe-area-inset-bottom, 0px));
  }

  .mobile-refresh:hover,
  .mobile-tab:hover {
    background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
  }

  .mobile-refresh:focus-visible,
  .mobile-booking-fab:focus-visible,
  .mobile-tab:focus-visible {
    outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
    outline-offset: 3px;
  }
}
</style>
