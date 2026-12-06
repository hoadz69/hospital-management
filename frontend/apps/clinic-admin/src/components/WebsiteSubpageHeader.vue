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
    <div class="website-subpage-header__left">
      <RouterLink :to="websiteBuilderShellRoutePath" class="subpage-back-btn">
        <ArrowLeft :size="15" :stroke-width="2.1" aria-hidden="true" />
        <span>Quay lại Thiết kế Website</span>
      </RouterLink>

      <nav class="subpage-breadcrumb" aria-label="Breadcrumb">
        <ol>
          <li>
            <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
          </li>
          <li class="crumb-sep" aria-hidden="true">
            <ChevronRight :size="13" />
          </li>
          <li>
            <RouterLink :to="websiteBuilderShellRoutePath">Thiết kế Website</RouterLink>
          </li>
          <li class="crumb-sep" aria-hidden="true">
            <ChevronRight :size="13" />
          </li>
          <li aria-current="page">{{ currentLabel }}</li>
        </ol>
      </nav>
    </div>

    <a
      class="subpage-external-btn"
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
  justify-content: space-between;
  gap: 12px 16px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  padding: 12px 16px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.website-subpage-header__left {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px 14px;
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
  color: #94a3b8;
}

.subpage-breadcrumb li[aria-current="page"] {
  color: #0f172a;
  font-weight: 600;
}

@media (max-width: 640px) {
  .website-subpage-header {
    padding: 12px;
    gap: 10px;
  }

  .website-subpage-header__left {
    width: 100%;
    gap: 8px;
  }

  .subpage-back-btn,
  .subpage-external-btn {
    min-height: 44px;
    width: 100%;
  }

  .subpage-breadcrumb {
    width: 100%;
  }

  .subpage-breadcrumb ol {
    font-size: 12px;
  }
}
</style>
