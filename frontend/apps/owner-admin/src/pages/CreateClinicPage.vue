<script setup lang="ts">
// Trang khởi tạo phòng khám mới, giữ nguyên dữ liệu khi trùng thông tin và chuyển sang trang chi tiết khi tạo thành công.
import { isApiConflictError } from "@clinic-saas/api-client";
import type { ApiConflictError, TenantCreateRequest } from "@clinic-saas/shared-types";
import { AppButton, StatePanel } from "@clinic-saas/ui";
import { ArrowLeft, ChevronRight } from "lucide-vue-next";
import { ref } from "vue";
import { useRouter } from "vue-router";
import CreateTenantWizard from "../components/CreateTenantWizard.vue";
import { tenantClient } from "../services/tenantClient";

const router = useRouter();
const submitting = ref(false);
const conflict = ref<ApiConflictError | undefined>();
const error = ref<string | null>(null);

async function createTenant(payload: TenantCreateRequest) {
  submitting.value = true;
  conflict.value = undefined;
  error.value = null;

  try {
    const tenant = await tenantClient.createTenant(payload);
    await router.push(`/clinics/${tenant.id}`);
  } catch (createError) {
    if (isApiConflictError(createError)) {
      conflict.value = createError as ApiConflictError;
      return;
    }

    error.value = createError instanceof Error ? createError.message : "Không tạo được phòng khám.";
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <div class="create-page">
    <nav class="page-breadcrumb" aria-label="Đường dẫn điều hướng">
      <RouterLink to="/dashboard">Quản trị Nền tảng</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <RouterLink to="/clinics">Quản lý phòng khám</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <span aria-current="page">Tạo phòng khám mới</span>
    </nav>

    <section class="page-heading">
      <div>
        <p class="eyebrow">Khởi tạo cơ sở y tế</p>
        <h2>Thêm phòng khám mới</h2>
      </div>
      <RouterLink to="/clinics">
        <AppButton label="Quay lại Danh sách phòng khám" variant="secondary">
          <template #icon>
            <ArrowLeft :size="16" :stroke-width="2" />
          </template>
        </AppButton>
      </RouterLink>
    </section>

    <StatePanel v-if="error" title="Không tạo được phòng khám" :description="error" tone="danger">
      <template #action>
        <AppButton label="Bỏ qua" variant="secondary" @click="error = null" />
      </template>
    </StatePanel>

    <CreateTenantWizard :conflict="conflict" :submitting="submitting" @submit="createTenant" />
  </div>
</template>

<style scoped>
.create-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-breadcrumb {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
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

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2 {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.page-heading h2 {
  max-width: 100%;
  overflow-wrap: anywhere;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

a {
  text-decoration: none;
}

@media (max-width: 640px) {
  .page-heading {
    align-items: stretch;
    flex-direction: column;
    gap: var(--space-3);
  }

  .page-heading h2 {
    font-size: 22px;
    line-height: 30px;
  }

  .page-heading a :deep(.app-button) {
    width: 100%;
  }
}
</style>
