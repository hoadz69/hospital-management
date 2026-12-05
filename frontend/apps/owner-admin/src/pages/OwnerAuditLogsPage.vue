<script setup lang="ts">
// Trang Nhật ký bảo mật cross-tenant (Owner Audit Logs) bám Figma V3 126:300.
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, ref } from "vue";

type AuditActionType =
  | "tenant.created"
  | "plan.changed"
  | "domain.dns_verified"
  | "billing.refund_intent"
  | "patient.pii_access";

type AuditSeverity = "info" | "warning" | "critical";

type SecurityAuditLogEntry = {
  id: string;
  occurredAt: string;
  action: AuditActionType;
  actionLabel: string;
  severity: AuditSeverity;
  tenantSlug: string;
  tenantName: string;
  actor: string;
  actorRole: string;
  correlationId: string;
  retentionPolicy: "90d-linear" | "6y-hipaa";
  summary: string;
  payload: Record<string, unknown>;
};

const auditEntries: SecurityAuditLogEntry[] = [
  {
    id: "aud-2026-9001",
    occurredAt: "10/05/2026 14:28:11",
    action: "tenant.created",
    actionLabel: "Tạo tenant",
    severity: "info",
    tenantSlug: "nhakhoa-anhduong",
    tenantName: "Nha khoa Ánh Dương",
    actor: "owner.linh@clinicos.vn",
    actorRole: "OwnerSuperAdmin",
    correlationId: "corr-9b42e10a",
    retentionPolicy: "90d-linear",
    summary: "Khởi tạo phòng khám mới gói Growth và cấp subdomain mặc định.",
    payload: {
      eventType: "tenant.created",
      tenantSlug: "nhakhoa-anhduong",
      planCode: "growth",
      defaultDomain: "nhakhoa-anhduong.clinicos.vn",
      enabledModules: ["website", "booking", "catalog", "notifications"],
      ownerEmail: "o***@anhduongdental.vn"
    }
  },
  {
    id: "aud-2026-9002",
    occurredAt: "10/05/2026 14:15:40",
    action: "plan.changed",
    actionLabel: "Đổi gói dịch vụ",
    severity: "warning",
    tenantSlug: "mat-saigon",
    tenantName: "Bệnh viện Mắt Sài Gòn Clinic",
    actor: "owner.hoang@clinicos.vn",
    actorRole: "OwnerSuperAdmin",
    correlationId: "corr-7d81c402",
    retentionPolicy: "90d-linear",
    summary: "Nâng cấp từ Growth lên Premium, hiệu lực chu kỳ gia hạn kế tiếp.",
    payload: {
      eventType: "plan.changed",
      tenantSlug: "mat-saigon",
      fromPlan: "growth",
      toPlan: "premium",
      mrrDeltaUsd: 70,
      effectiveAtUtc: "2026-06-01T00:00:00Z",
      auditReason: "Yêu cầu bổ sung module báo cáo & thanh toán nâng cao"
    }
  },
  {
    id: "aud-2026-9003",
    occurredAt: "10/05/2026 13:52:09",
    action: "domain.dns_verified",
    actionLabel: "Xác minh DNS",
    severity: "warning",
    tenantSlug: "clinic-saigon-q1",
    tenantName: "Phòng khám Sài Gòn Quận 1",
    actor: "system.dns-worker",
    actorRole: "PlatformWorker",
    correlationId: "corr-5a19f911",
    retentionPolicy: "90d-linear",
    summary: "Kiểm tra lại bản ghi TXT cho phongkham-q1.net trả về mismatch, tự động đẩy vào DNS retry queue.",
    payload: {
      eventType: "domain.dns_verified",
      domainName: "phongkham-q1.net",
      recordType: "TXT",
      host: "_clinicos.phongkham-q1.net",
      result: "failed",
      retryCount: 3,
      nextRetryMinutes: 15
    }
  },
  {
    id: "aud-2026-9004",
    occurredAt: "10/05/2026 13:20:33",
    action: "billing.refund_intent",
    actionLabel: "Yêu cầu hoàn tiền",
    severity: "critical",
    tenantSlug: "tamduc-derm",
    tenantName: "Phòng khám Da liễu Tâm Đức",
    actor: "finance.owner@clinicos.vn",
    actorRole: "OwnerBillingAdmin",
    correlationId: "corr-3c08a650",
    retentionPolicy: "6y-hipaa",
    summary: "Tạo refund intent $29 cho hóa đơn INV-2026-05-005 ở chế độ provider-free outbox.",
    payload: {
      eventType: "billing.refund_intent",
      invoiceCode: "INV-2026-05-005",
      refundAmountUsd: 29,
      providerMode: "provider-free-sandbox",
      outboxStatus: "queued-for-approval",
      maskedCardLast4: "****"
    }
  },
  {
    id: "aud-2026-9005",
    occurredAt: "10/05/2026 12:47:18",
    action: "patient.pii_access",
    actionLabel: "Truy cập dữ liệu PII",
    severity: "critical",
    tenantSlug: "medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    actor: "dr.minhtam@medicare-demo.vn",
    actorRole: "ClinicDoctor",
    correlationId: "corr-1e74d209",
    retentionPolicy: "6y-hipaa",
    summary: "Xem hồ sơ tiền sử bệnh lý & bảo hiểm bệnh nhân pat-001 (đã tự động che thông tin nhạy cảm trong log).",
    payload: {
      eventType: "patient.pii_access",
      tenantSlug: "medicare-demo",
      patientId: "pat-001",
      accessedFields: ["insuranceNumber", "medicalBackground", "emergencyContact"],
      redactedNationalId: "***-***-849",
      hipaaArchiveTier: "6-year-worm-encrypted"
    }
  }
];

const searchQuery = ref("");
const actionFilter = ref<"all" | AuditActionType>("all");
const severityFilter = ref<"all" | AuditSeverity>("all");
const selectedEntryId = ref<string>(auditEntries[0].id);
const copyNotice = ref<string | null>(null);

const filteredEntries = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return auditEntries.filter((entry) => {
    if (actionFilter.value !== "all" && entry.action !== actionFilter.value) {
      return false;
    }
    if (severityFilter.value !== "all" && entry.severity !== severityFilter.value) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return [entry.tenantName, entry.tenantSlug, entry.actor, entry.correlationId, entry.summary].some((field) =>
      field.toLowerCase().includes(keyword)
    );
  });
});

const selectedEntry = computed(
  () => filteredEntries.value.find((entry) => entry.id === selectedEntryId.value) ?? filteredEntries.value[0] ?? null
);

const criticalCount = computed(() => auditEntries.filter((entry) => entry.severity === "critical").length);
const piiCount = computed(() => auditEntries.filter((entry) => entry.action === "patient.pii_access").length);

const formattedJsonPayload = computed(() => {
  if (!selectedEntry.value) {
    return "{}";
  }

  return JSON.stringify(
    {
      id: selectedEntry.value.id,
      occurredAt: selectedEntry.value.occurredAt,
      correlationId: selectedEntry.value.correlationId,
      retentionPolicy: selectedEntry.value.retentionPolicy,
      actor: selectedEntry.value.actor,
      actorRole: selectedEntry.value.actorRole,
      sanitizedPayload: selectedEntry.value.payload
    },
    null,
    2
  );
});

function severityLabel(severity: AuditSeverity) {
  if (severity === "critical") return "Nghiêm trọng";
  if (severity === "warning") return "Cảnh báo";
  return "Thông tin";
}

function severityTone(severity: AuditSeverity) {
  if (severity === "critical") return "danger";
  if (severity === "warning") return "warning";
  return "info";
}

function resetFilters() {
  searchQuery.value = "";
  actionFilter.value = "all";
  severityFilter.value = "all";
}

async function copyPayload() {
  try {
    if (typeof navigator !== "undefined" && navigator.clipboard) {
      await navigator.clipboard.writeText(formattedJsonPayload.value);
    }
    copyNotice.value = `Đã sao chép payload JSON đã làm sạch của sự kiện ${selectedEntry.value?.id}.`;
  } catch {
    copyNotice.value = "Không thể truy cập clipboard trình duyệt. Bạn có thể chọn trực tiếp nội dung JSON bên dưới.";
  }
}
</script>

<template>
  <div class="audit-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Owner Admin · Figma V3 126:300</p>
        <h2>Nhật ký bảo mật & Kiểm toán Cross-Tenant</h2>
        <p class="heading-copy">
          Theo dõi toàn bộ sự kiện nhạy cảm xuyên tenant: tạo phòng khám, đổi gói, xác minh DNS, refund intent và kiểm toán truy cập dữ liệu PII.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill label="Bản xem trước · dữ liệu mẫu, chưa nối API owner" tone="warning" />
        <StatusPill label="Tự động che PII / Secret trong payload" tone="success" />
      </div>
    </section>

    <section class="kpi-grid" aria-label="Tổng hợp nhật ký bảo mật">
      <KPITile label="Sự kiện kiểm toán" :value="auditEntries.length" meta="Mẫu nhật ký cross-tenant" tone="info" />
      <KPITile label="Mức nghiêm trọng" :value="criticalCount" meta="Refund intent & PII access" tone="danger" />
      <KPITile label="Truy cập PII" :value="piiCount" meta="Lưu trữ lạnh HIPAA 6 năm" tone="warning" />
      <KPITile label="Chính sách lưu trữ" value="90d / 6y" meta="90 ngày Linear · 6 năm HIPAA" tone="specialty" />
    </section>

    <AppCard>
      <div class="filter-bar">
        <input
          v-model="searchQuery"
          type="search"
          class="filter-input"
          placeholder="Tìm theo tenant, actor, correlationId hoặc nội dung..."
          aria-label="Tìm nhật ký bảo mật"
        />

        <select v-model="actionFilter" class="filter-select" aria-label="Lọc theo hành động">
          <option value="all">Tất cả hành động</option>
          <option value="tenant.created">Tạo tenant</option>
          <option value="plan.changed">Đổi gói dịch vụ</option>
          <option value="domain.dns_verified">Xác minh DNS</option>
          <option value="billing.refund_intent">Yêu cầu hoàn tiền</option>
          <option value="patient.pii_access">Truy cập dữ liệu PII</option>
        </select>

        <select v-model="severityFilter" class="filter-select" aria-label="Lọc theo mức độ">
          <option value="all">Mọi mức độ</option>
          <option value="info">Thông tin</option>
          <option value="warning">Cảnh báo</option>
          <option value="critical">Nghiêm trọng</option>
        </select>

        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <EmptyState
        v-if="filteredEntries.length === 0"
        label="Không có bản ghi nhật ký phù hợp."
        helper="Thử đổi loại hành động hoặc mức độ cảnh báo để xem lại toàn bộ nhật ký."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else class="audit-layout">
        <div class="audit-list" role="table" aria-label="Danh sách nhật ký bảo mật cross-tenant">
          <article
            v-for="entry in filteredEntries"
            :key="entry.id"
            class="audit-row"
            :class="{ 'audit-row--active': selectedEntry?.id === entry.id }"
            role="row"
            @click="selectedEntryId = entry.id"
          >
            <div class="audit-row-top">
              <div class="audit-badges">
                <StatusPill :label="entry.actionLabel" tone="neutral" />
                <StatusPill :label="severityLabel(entry.severity)" :tone="severityTone(entry.severity)" />
              </div>
              <span class="audit-time">{{ entry.occurredAt }}</span>
            </div>

            <p class="audit-summary">{{ entry.summary }}</p>

            <div class="audit-meta">
              <span>Tenant: <strong>{{ entry.tenantSlug }}</strong></span>
              <span>Actor: <code>{{ entry.actor }}</code></span>
              <span>Trace: <code>{{ entry.correlationId }}</code></span>
            </div>
          </article>
        </div>

        <aside v-if="selectedEntry" class="payload-panel" aria-label="Chi tiết payload JSON an toàn">
          <div class="payload-header">
            <div>
              <p class="eyebrow">Sanitized JSON Payload</p>
              <h3>{{ selectedEntry.actionLabel }} · {{ selectedEntry.id }}</h3>
            </div>
            <AppButton label="Sao chép JSON" variant="secondary" @click="copyPayload" />
          </div>

          <StatePanel
            v-if="copyNotice"
            title="Thao tác sao chép"
            :description="copyNotice"
            tone="success"
          />

          <div class="payload-meta-grid">
            <div>
              <span>Tenant</span>
              <strong>{{ selectedEntry.tenantName }}</strong>
            </div>
            <div>
              <span>Lưu trữ</span>
              <strong>{{ selectedEntry.retentionPolicy === "6y-hipaa" ? "6 năm HIPAA WORM" : "90 ngày Linear" }}</strong>
            </div>
          </div>

          <pre class="json-viewer"><code>{{ formattedJsonPayload }}</code></pre>
        </aside>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.audit-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-status-warning));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-status-warning) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading h2,
.page-heading p,
.payload-header h3,
.payload-header p,
.audit-summary {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

.heading-copy {
  margin-top: var(--space-2);
  max-width: 720px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.heading-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.filter-bar {
  display: grid;
  grid-template-columns: minmax(220px, 1.4fr) repeat(2, minmax(160px, 0.7fr)) auto;
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.filter-input,
.filter-select {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.audit-layout {
  display: grid;
  grid-template-columns: minmax(0, 1.25fr) minmax(320px, 0.95fr);
  gap: var(--space-4);
  align-items: start;
}

.audit-list {
  display: grid;
  gap: var(--space-3);
}

.audit-row {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  cursor: pointer;
  transition: border-color var(--motion-duration-xs) var(--motion-ease-standard);
}

.audit-row:hover {
  border-color: color-mix(in srgb, var(--color-brand-primary) 40%, var(--color-border-subtle));
}

.audit-row--active {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.audit-row-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.audit-badges {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}

.audit-time {
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-muted);
}

.audit-summary {
  font-size: 13px;
  line-height: 19px;
  color: var(--color-text-primary);
}

.audit-meta {
  display: flex;
  gap: var(--space-3);
  flex-wrap: wrap;
  font-size: 11px;
  color: var(--color-text-secondary);
}

.audit-meta code {
  font-family: var(--font-family-mono);
  color: var(--color-brand-primary);
}

.payload-panel {
  display: grid;
  gap: var(--space-3);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-page);
}

.payload-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.payload-header h3 {
  margin-top: 4px;
  font-size: 15px;
  color: var(--color-text-primary);
}

.payload-meta-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-2);
}

.payload-meta-grid div {
  padding: var(--space-3);
  border-radius: var(--radius-input);
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
}

.payload-meta-grid span,
.payload-meta-grid strong {
  display: block;
}

.payload-meta-grid span {
  font-size: 11px;
  color: var(--color-text-muted);
}

.payload-meta-grid strong {
  margin-top: 2px;
  font-size: 12px;
  color: var(--color-text-primary);
}

.json-viewer {
  margin: 0;
  padding: var(--space-4);
  border-radius: var(--radius-input);
  background: var(--color-admin-sidebar);
  color: var(--color-surface-elevated);
  font-family: var(--font-family-mono);
  font-size: 12px;
  line-height: 19px;
  overflow-x: auto;
}

@media (max-width: 1120px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .filter-bar {
    grid-template-columns: 1fr 1fr;
  }

  .audit-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .filter-bar,
  .payload-meta-grid {
    grid-template-columns: 1fr;
  }
}
</style>
