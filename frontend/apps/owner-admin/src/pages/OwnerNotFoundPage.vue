<script setup lang="ts">
// Trang thông báo không tìm thấy đường dẫn trong Quản trị Nền tảng, đảm bảo không bao giờ rơi vào màn hình trắng.
import { AppButton, AppCard } from "@clinic-saas/ui";
import { ArrowLeft, Building2, Compass, SearchX } from "lucide-vue-next";
import { useRoute } from "vue-router";

const route = useRoute();
</script>

<template>
  <div class="not-found-page">
    <nav class="page-breadcrumb" aria-label="Đường dẫn điều hướng">
      <RouterLink to="/dashboard">Quản trị Nền tảng</RouterLink>
      <span aria-hidden="true">/</span>
      <span aria-current="page">Không tìm thấy trang</span>
    </nav>

    <AppCard class="not-found-card">
      <div class="not-found-icon" aria-hidden="true">
        <SearchX :size="32" :stroke-width="1.8" />
      </div>
      <p class="eyebrow">Lỗi 404</p>
      <h2>Không tìm thấy trang bạn yêu cầu</h2>
      <p class="description">
        Đường dẫn <code>{{ route.fullPath }}</code> không tồn tại hoặc đã được di chuyển trong hệ thống Quản trị Nền tảng.
      </p>

      <div class="actions">
        <RouterLink to="/dashboard">
          <AppButton label="Quay lại Tổng quan">
            <template #icon>
              <ArrowLeft :size="16" :stroke-width="2" />
            </template>
          </AppButton>
        </RouterLink>
        <RouterLink to="/clinics">
          <AppButton label="Danh sách phòng khám" variant="secondary">
            <template #icon>
              <Building2 :size="16" :stroke-width="1.8" />
            </template>
          </AppButton>
        </RouterLink>
        <RouterLink to="/overview">
          <AppButton label="Toàn cảnh dự án" variant="ghost">
            <template #icon>
              <Compass :size="16" :stroke-width="1.8" />
            </template>
          </AppButton>
        </RouterLink>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.not-found-page {
  display: grid;
  gap: var(--space-4);
  min-width: 0;
}

.page-breadcrumb {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.page-breadcrumb a {
  color: var(--color-brand-primary);
  text-decoration: none;
}

.page-breadcrumb a:hover {
  text-decoration: underline;
}

.not-found-card {
  max-width: 640px;
  display: grid;
  justify-items: start;
  gap: var(--space-3);
  padding: var(--space-6);
}

.not-found-icon {
  width: 60px;
  height: 60px;
  display: grid;
  place-items: center;
  border-radius: 16px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.eyebrow,
h2,
.description {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

h2 {
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

.description {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 22px;
}

.description code {
  padding: 2px 6px;
  border-radius: 6px;
  background: var(--color-surface-muted);
  color: var(--color-brand-primary-strong, #0f766e);
  font-family: var(--font-family-mono);
  font-size: 13px;
}

.actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
  margin-top: var(--space-2);
}

.actions a {
  text-decoration: none;
}
</style>
