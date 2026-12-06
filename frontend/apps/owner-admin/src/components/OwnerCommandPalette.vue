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
  to: string;
};

const router = useRouter();
const query = ref("");

const recentClinics: OwnerCommandItem[] = [
  { id: "clinic-an-tam", label: "Phòng khám Đa khoa An Tâm", meta: "Phòng khám", to: "/clinics" },
  { id: "clinic-mat-saigon", label: "Bệnh viện Mắt Sài Gòn Clinic", meta: "Phòng khám", to: "/clinics" }
];

// Danh sách lệnh điều hướng nhanh (Ctrl+K) cho toàn bộ phân hệ Quản trị Nền tảng.
const actions: OwnerCommandItem[] = [
  { id: "platform-overview", label: "Toàn cảnh dự án & Trung tâm Điều khiển", meta: "Toàn cảnh", hint: "G O", to: "/overview" },
  { id: "dashboard", label: "Tổng quan vận hành nền tảng", meta: "Tổng quan", hint: "G D", to: "/dashboard" },
  { id: "create-clinic", label: "Tạo phòng khám mới (5 bước)", meta: "Khởi tạo", hint: "Ctrl N", to: "/owner/tenants/onboard" },
  { id: "plan-catalog", label: "Quản lý gói dịch vụ & tính năng", meta: "Gói cước", hint: "Ctrl P", to: "/plans" },
  { id: "domains-ssl", label: "Quản lý tên miền & chứng chỉ SSL", meta: "DNS/SSL", hint: "Ctrl D", to: "/domains" },
  { id: "templates-library", label: "Kho giao diện mẫu chuyên khoa (6 mẫu)", meta: "Giao diện", hint: "G T", to: "/templates" },
  { id: "billing-overview", label: "Thanh toán & doanh thu nền tảng", meta: "Thanh toán", hint: "G B", to: "/billing" },
  { id: "monitoring-health", label: "Báo cáo & giám sát 13 dịch vụ hệ thống", meta: "Giám sát", hint: "G M", to: "/monitoring" },
  { id: "audit-log", label: "Xem nhật ký bảo mật đa phòng khám", meta: "Bảo mật", hint: "Ctrl L", to: "/audit-logs" },
  { id: "platform-settings", label: "Cài đặt cấu hình nền tảng", meta: "Cài đặt", hint: "G S", to: "/settings" }
];

const routesById = new Map<string, string>(
  [...recentClinics, ...actions].map((item) => [item.id, item.to])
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
      label: "Phòng khám truy cập gần đây",
      items: recentClinics.filter(matchesQuery)
    },
    {
      id: "actions",
      label: "Thao tác & điều hướng nhanh",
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
    placeholder="Tìm phòng khám, tên miền hoặc thao tác..."
    empty-label="Không tìm thấy lệnh phù hợp."
    empty-helper="Thử tìm theo tên phòng khám, mã định danh hoặc chức năng cần mở."
    close-label="ESC"
    @close="emit('close')"
    @select="selectCommand"
  />
</template>
