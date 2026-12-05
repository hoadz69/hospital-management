<script setup lang="ts">
import { CommandPalette } from "@clinic-saas/ui";
import { computed, ref, watch } from "vue";
import { useRouter } from "vue-router";

const props = defineProps<{
  open: boolean;
}>();

const emit = defineEmits<{
  close: [];
}>();

type OwnerCommandItem = {
  id: string;
  label: string;
  meta?: string;
  hint?: string;
  icon?: string;
  to: string;
};

const router = useRouter();
const query = ref("");

const recentTenants: OwnerCommandItem[] = [
  { id: "tenant-mat-saigon", label: "mat-saigon", meta: "Tenant", icon: "▣", to: "/clinics" },
  { id: "tenant-rhm-hadong", label: "rhm-hadong", meta: "Tenant", icon: "▣", to: "/clinics" }
];

// Danh sách lệnh tìm kiếm nhanh Ctrl+K bao phủ toàn bộ module Owner Admin V3.
const actions: OwnerCommandItem[] = [
  { id: "platform-overview", label: "Toàn cảnh dự án (Dashboard Preview)", meta: "Panorama", hint: "G O", to: "/overview", icon: "◈" },
  { id: "create-clinic", label: "Tạo phòng khám mới", meta: "Onboarding", hint: "Ctrl N", to: "/owner/tenants/onboard", icon: "+" },
  { id: "plan-catalog", label: "Mở gói & module", meta: "Plans", hint: "Ctrl P", to: "/plans", icon: "▦" },
  { id: "domains-ssl", label: "Quản lý Tên miền & SSL", meta: "DNS/SSL", hint: "Ctrl D", to: "/domains", icon: "◎" },
  { id: "templates-library", label: "Thư viện Mẫu giao diện (6 mẫu)", meta: "Templates", hint: "G T", to: "/templates", icon: "◫" },
  { id: "billing-overview", label: "Thanh toán nền tảng & MRR", meta: "Billing", hint: "G B", to: "/billing", icon: "▤" },
  { id: "monitoring-health", label: "Báo cáo & Giám sát 13 Microservices", meta: "Monitoring", hint: "G M", to: "/monitoring", icon: "▧" },
  { id: "audit-log", label: "Xem nhật ký bảo mật cross-tenant", meta: "Security", hint: "Ctrl L", to: "/audit-logs", icon: "☷" },
  { id: "platform-settings", label: "Cài đặt nền tảng (Provider-free)", meta: "Settings", hint: "G S", to: "/settings", icon: "⚙" }
];

const routesById = new Map<string, string>(
  [...recentTenants, ...actions].map((item) => [item.id, item.to])
);

const sections = computed(() => {
  const normalizedQuery = query.value.trim().toLowerCase();
  const matchesQuery = (item: OwnerCommandItem) => {
    if (!normalizedQuery) {
      return true;
    }

    return [item.label, item.meta, item.hint].some((value) => value?.toLowerCase().includes(normalizedQuery));
  };

  return [
    {
      id: "recent",
      label: "Recent",
      items: recentTenants.filter(matchesQuery)
    },
    {
      id: "actions",
      label: "Actions",
      items: actions.filter(matchesQuery)
    }
  ];
});

async function selectCommand(item: { id: string; disabled?: boolean }) {
  if (item.disabled) {
    return;
  }

  const target = routesById.get(item.id);
  if (target) {
    await router.push(target);
  }

  emit("close");
}

watch(
  () => props.open,
  (open) => {
    if (open) {
      query.value = "";
    }
  }
);
</script>

<template>
  <CommandPalette
    :open="open"
    v-model:query="query"
    :sections="sections"
    placeholder="Tìm phòng khám, tên miền, thao tác..."
    empty-label="Không tìm thấy lệnh phù hợp."
    empty-helper="Thử tìm theo slug phòng khám hoặc thao tác cần làm."
    @close="$emit('close')"
    @select="selectCommand"
  />
</template>
