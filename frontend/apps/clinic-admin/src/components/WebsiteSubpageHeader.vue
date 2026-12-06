<script setup lang="ts">
import { ArrowLeft, ChevronRight, ExternalLink } from "lucide-vue-next";
import { RouterLink } from "vue-router";
import { publicWebsitePreviewUrl } from "./clinicNavigation";
import { websiteBuilderShellRoutePath } from "../router/paths";

defineProps<{
  currentLabel: string;
}>();
</script>

<template>
  <div class="website-subpage-header">
    <div class="website-subpage-header__actions">
      <RouterLink :to="websiteBuilderShellRoutePath" class="subpage-back-btn">
        <ArrowLeft :size="15" :stroke-width="2.1" aria-hidden="true" />
        <span class="label-desktop">Quay lại Thiết kế Website</span>
        <span class="label-mobile">Thiết kế Web</span>
      </RouterLink>

      <a
        class="subpage-external-btn subpage-external-btn--mobile"
        :href="publicWebsitePreviewUrl"
        target="_blank"
        rel="noopener noreferrer"
      >
        <ExternalLink :size="14" :stroke-width="2" aria-hidden="true" />
        <span>Xem Website</span>
      </a>
    </div>

    <nav class="subpage-breadcrumb" aria-label="Breadcrumb">
      <ol>
        <li>
          <RouterLink to="/dashboard">
            <span class="label-desktop">Quản trị Phòng khám</span>
            <span class="label-mobile">Quản trị</span>
          </RouterLink>
        </li>
        <li class="crumb-sep" aria-hidden="true">
          <ChevronRight :size="13" />
        </li>
        <li>
          <RouterLink :to="websiteBuilderShellRoutePath">
            <span class="label-desktop">Thiết kế Website</span>
            <span class="label-mobile">Website</span>
          </RouterLink>
        </li>
        <li class="crumb-sep" aria-hidden="true">
          <ChevronRight :size="13" />
        </li>
        <li class="crumb-current" aria-current="page">{{ currentLabel }}</li>
      </ol>
    </nav>

    <a
      class="subpage-external-btn subpage-external-btn--desktop"
      :href="publicWebsitePreviewUrl"
      target="_blank"
      rel="noopener noreferrer"
    >
      <ExternalLink :size="14" :stroke-width="2" aria-hidden="true" />
      <span>Xem Website thực tế</span>
    </a>
  </div>
</template>

<style scoped>
.website-subpage-header {
  grid-column: 1 / -1;
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px 14px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  padding: 12px 16px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.website-subpage-header__actions {
  display: flex;
  align-items: center;
}

.label-mobile {
  display: none;
}

.subpage-back-btn,
.subpage-external-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 13px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  text-decoration: none;
  transition: border-color 150ms ease, color 150ms ease, background-color 150ms ease, box-shadow 150ms ease;
}

.subpage-back-btn:hover,
.subpage-external-btn:hover {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.subpage-external-btn {
  border-color: #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.subpage-external-btn.subpage-external-btn--mobile {
  display: none;
}

.subpage-external-btn.subpage-external-btn--desktop {
  margin-left: auto;
}

.subpage-external-btn:hover {
  border-color: #0d9488;
  background: #ccfbf1;
  color: #0f766e;
}

.subpage-back-btn:focus-visible,
.subpage-external-btn:focus-visible,
.subpage-breadcrumb a:focus-visible {
  outline: none;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.subpage-breadcrumb {
  min-width: 0;
}

.subpage-breadcrumb ol {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 5px;
  font-size: 12.5px;
  line-height: 18px;
}

.subpage-breadcrumb a {
  color: #64748b;
  font-weight: 500;
  text-decoration: none;
  border-radius: 4px;
}

.subpage-breadcrumb a:hover {
  color: #0d9488;
  text-decoration: underline;
}

.crumb-sep {
  display: inline-flex;
  align-items: center;
  flex-shrink: 0;
  color: #94a3b8;
}

.crumb-current {
  min-width: 0;
  color: #0f172a;
  font-weight: 600;
}

@media (max-width: 640px) {
  .website-subpage-header {
    display: grid;
    gap: 8px;
    padding: 10px 12px;
  }

  .website-subpage-header__actions {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
  }

  .label-desktop {
    display: none;
  }

  .label-mobile {
    display: inline;
  }

  .subpage-external-btn.subpage-external-btn--desktop {
    display: none;
  }

  .subpage-external-btn.subpage-external-btn--mobile {
    display: inline-flex;
  }

  .subpage-back-btn,
  .subpage-external-btn.subpage-external-btn--mobile {
    min-height: 44px;
    width: 100%;
    padding: 0 10px;
    font-size: 12.5px;
  }

  .subpage-breadcrumb {
    width: 100%;
    min-width: 0;
  }

  .subpage-breadcrumb ol {
    flex-wrap: nowrap;
    width: 100%;
    min-width: 0;
    font-size: 12px;
    gap: 4px;
  }

  .subpage-breadcrumb li:not(.crumb-current) {
    flex-shrink: 0;
    white-space: nowrap;
  }

  .crumb-current {
    flex: 1 1 auto;
    min-width: 0;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}
</style>
