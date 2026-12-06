<script setup lang="ts">
import {
  AlertCircle,
  Check,
  Clock,
  Copy,
  Globe,
  Lock,
  Plus,
  RefreshCw,
  ShieldCheck
} from "lucide-vue-next";
import { computed, onMounted, ref, type Component } from "vue";
import type {
  DomainDnsRecord,
  DomainDnsSslState,
  DomainResponse,
  RegisterDomainRequest
} from "@clinic-saas/shared-types";
import { domainSettingsClient } from "../services/domainSettingsClient";

type DomainState = "active" | "propagating" | "pending" | "error";

type CustomDomain = {
  id: string;
  domain: string;
  dnsSummary: string;
  state: DomainState;
  stateLabel: string;
  lastCheck: string;
};

type DnsRecord = {
  type: DomainDnsRecord["recordType"];
  host: string;
  value: string;
  ttl: string;
};

type VerifyStep = {
  key: string;
  order: string;
  title: string;
  label: string;
  icon: Component;
  description: string;
  tone: DomainState | "ssl";
};

const verifySteps: VerifyStep[] = [
  {
    key: "pending",
    order: "Bước 1",
    title: "Chờ xác minh bản ghi TXT",
    label: "Chờ xác minh DNS",
    icon: Clock,
    description: "Thêm bản ghi DNS theo hướng dẫn bên trên tại nhà cung cấp tên miền rồi nhấn Xác minh.",
    tone: "pending"
  },
  {
    key: "propagating",
    order: "Bước 2",
    title: "Đang cập nhật DNS toàn cầu",
    label: "Đang cập nhật DNS",
    icon: Globe,
    description: "Hệ thống đã nhận diện bản ghi DNS và đang chờ đồng bộ hoàn tất (thường mất 5–30 phút).",
    tone: "propagating"
  },
  {
    key: "ssl",
    order: "Bước 3",
    title: "Đang cấp chứng chỉ bảo mật SSL",
    label: "Đang cấp SSL",
    icon: Lock,
    description: "Chứng chỉ HTTPS (SSL) đang được cấp tự động qua giao thức ACME (dự kiến 1–3 phút).",
    tone: "ssl"
  },
  {
    key: "active",
    order: "Bước 4",
    title: "Đang hoạt động an toàn",
    label: "Đang hoạt động",
    icon: Check,
    description: "Tên miền hoạt động ổn định với chứng chỉ SSL hợp lệ và tự động gia hạn.",
    tone: "active"
  },
  {
    key: "error",
    order: "Lưu ý",
    title: "Lỗi cấu hình DNS",
    label: "Cần kiểm tra lại",
    icon: AlertCircle,
    description: "Bản ghi DNS chưa khớp hoặc chưa được công bố. Kiểm tra lại giá trị rồi nhấn Xác minh lại.",
    tone: "error"
  }
];

const loading = ref(false);
const loadingError = ref("");
const domainActionStatus = ref("");
const busyDomainId = ref("");
const addDomainOpen = ref(false);
const addDomainBusy = ref(false);
const newDomainName = ref("");
const domainStates = ref<DomainDnsSslState[]>([]);

const primaryDomain = computed(
  () => domainStates.value.find((item) => item.sslStatus === "issued") ?? domainStates.value[0] ?? null
);

const customDomains = computed<CustomDomain[]>(() =>
  domainStates.value.map((domain) => ({
    id: domain.domainId,
    domain: domain.domainName,
    dnsSummary: formatDnsSummary(domain),
    state: toDomainState(domain),
    stateLabel: toStateLabel(domain),
    lastCheck: formatLastCheck(domain.lastCheckedAt)
  }))
);

const dnsRecords = computed<DnsRecord[]>(() =>
  (primaryDomain.value?.dnsRecords ?? []).map((record) => ({
    type: record.recordType,
    host: record.host,
    value: record.expectedValue,
    ttl: record.status === "pending" ? "TTL 300" : "TTL 3600"
  }))
);

function toDomainState(domain: DomainDnsSslState): DomainState {
  if (domain.dnsStatus === "failed" || domain.sslStatus === "failed") return "error";
  if (domain.dnsStatus === "verified" && domain.sslStatus === "issued") return "active";
  if (domain.dnsStatus === "propagating") return "propagating";
  return "pending";
}

function toStateLabel(domain: DomainDnsSslState): string {
  if (domain.dnsStatus === "failed" || domain.sslStatus === "failed") return "Lỗi cấu hình";
  if (domain.dnsStatus === "verified" && domain.sslStatus === "issued") return "Đang hoạt động";
  if (domain.sslStatus === "pending") return "Đang cấp SSL";
  if (domain.dnsStatus === "propagating") return "Đang cập nhật DNS";
  return "Chờ xác minh DNS";
}

function formatDnsSummary(domain: DomainDnsSslState): string {
  const records = domain.dnsRecords.map((record) => record.recordType).join(" + ");
  const retry = domain.retryCount > 0 ? ` · Đã kiểm tra lại ${domain.retryCount} lần` : "";
  return `${records || "Bản ghi DNS"}${retry}`;
}

function formatLastCheck(value: string | null): string {
  if (!value) {
    return "Chưa kiểm tra";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit"
  }).format(new Date(value));
}

function replaceDomainState(updated: DomainDnsSslState) {
  domainStates.value = domainStates.value.map((item) => (item.domainId === updated.domainId ? updated : item));
}

function toDnsStatus(status: string): DomainDnsSslState["dnsStatus"] {
  const normalized = status.trim().toLowerCase();
  if (normalized === "verified") return "verified";
  if (normalized === "failed" || normalized === "suspended") return "failed";
  return "pending";
}

function toSslStatus(status: string): DomainDnsSslState["sslStatus"] {
  const normalized = status.trim().toLowerCase();
  if (normalized === "issued") return "issued";
  if (normalized === "pending") return "pending";
  if (normalized === "failed") return "failed";
  return "none";
}

function registeredDomainToState(domain: DomainResponse): DomainDnsSslState {
  const records: DomainDnsRecord[] = domain.dnsTarget
    ? [
        {
          recordType: "CNAME",
          host: "@",
          expectedValue: domain.dnsTarget,
          actualValue: null,
          status: toDnsStatus(domain.status),
          message: "Trỏ tên miền về địa chỉ DNS mục tiêu rồi nhấn Xác minh."
        }
      ]
    : [];

  return {
    domainId: domain.id,
    domainName: domain.domainName,
    dnsStatus: toDnsStatus(domain.status),
    dnsRecords: records,
    lastCheckedAt: domain.lastCheckedAtUtc,
    retryCount: 0,
    nextRetryAt: null,
    sslStatus: toSslStatus(domain.sslState),
    sslIssuer: null,
    expiresAt: null,
    message: domain.lastErrorMessage ?? "Tên miền đã được đăng ký, đang chờ xác minh DNS."
  };
}

function upsertRegisteredDomain(domain: DomainResponse) {
  const nextState = registeredDomainToState(domain);
  const existingIndex = domainStates.value.findIndex((item) => item.domainId === nextState.domainId);
  if (existingIndex >= 0) {
    domainStates.value = domainStates.value.map((item, index) => (index === existingIndex ? nextState : item));
    return;
  }

  domainStates.value = [nextState, ...domainStates.value];
}

function createRegisterDomainRequest(): RegisterDomainRequest {
  return {
    domainName: newDomainName.value.trim(),
    domainType: "CustomDomain",
    isPrimary: false
  };
}

async function loadDomainStates() {
  loading.value = true;
  loadingError.value = "";
  try {
    const result = await domainSettingsClient.listDomainStates();
    domainStates.value = result.items;
  } catch (error) {
    loadingError.value = error instanceof Error ? error.message : "Không thể tải danh sách tên miền.";
  } finally {
    loading.value = false;
  }
}

function openAddDomainForm() {
  addDomainOpen.value = true;
  domainActionStatus.value = "";
}

function cancelAddDomain() {
  addDomainOpen.value = false;
  newDomainName.value = "";
}

async function registerDomain() {
  const request = createRegisterDomainRequest();
  if (!request.domainName || !request.domainName.includes(".")) {
    domainActionStatus.value = "Vui lòng nhập tên miền hợp lệ, ví dụ: phongkhamantam.vn.";
    return;
  }

  addDomainBusy.value = true;
  domainActionStatus.value = "";
  try {
    const registered = await domainSettingsClient.registerDomain(request);
    upsertRegisteredDomain(registered);
    addDomainOpen.value = false;
    newDomainName.value = "";
    domainActionStatus.value = `Đã đăng ký tên miền ${registered.domainName}. Vui lòng cấu hình DNS và nhấn Xác minh.`;

    const registeredId = registered.id;
    await loadDomainStates();
    if (!domainStates.value.some((item) => item.domainId === registeredId)) {
      upsertRegisteredDomain(registered);
    }
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không thể đăng ký tên miền mới.";
  } finally {
    addDomainBusy.value = false;
  }
}

async function retryDomain(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.retryDns(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `Đã gửi yêu cầu xác minh DNS cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không thể xác minh DNS lúc này.";
  } finally {
    busyDomainId.value = "";
  }
}

async function refreshSsl(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.refreshSslStatus(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `Đã cập nhật trạng thái SSL mới nhất cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không thể kiểm tra trạng thái SSL.";
  } finally {
    busyDomainId.value = "";
  }
}

async function requestSsl(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.requestSsl(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `Đã gửi yêu cầu cấp chứng chỉ SSL cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không thể gửi yêu cầu cấp chứng chỉ SSL.";
  } finally {
    busyDomainId.value = "";
  }
}

async function copyDnsRecord(record: DnsRecord) {
  try {
    await navigator.clipboard.writeText(record.value);
    domainActionStatus.value = `Đã sao chép giá trị bản ghi ${record.type} (${record.host}) vào bộ nhớ tạm.`;
  } catch {
    domainActionStatus.value = `Vui lòng sao chép thủ công giá trị: ${record.value}`;
  }
}

onMounted(loadDomainStates);
</script>

<template>
  <section class="domain-settings-page" aria-labelledby="domain-settings-title">
    <section class="subdomain-panel" aria-labelledby="domain-settings-title">
      <div class="section-head">
        <h2 id="domain-settings-title">Tên miền phụ mặc định</h2>
        <p>Mỗi phòng khám có một tên miền phụ mặc định đi kèm chứng chỉ bảo mật HTTPS tự động.</p>
      </div>

      <div class="subdomain-row">
        <div class="subdomain-value">
          <Globe :size="18" class="globe-icon" aria-hidden="true" />
          <strong>{{ primaryDomain?.domainName ?? "Chưa thiết lập tên miền" }}</strong>
          <span class="ssl-badge" :data-issued="primaryDomain?.sslStatus === 'issued'">
            <ShieldCheck :size="14" aria-hidden="true" />
            <span>{{ primaryDomain?.sslStatus === "issued" ? "SSL đang hoạt động" : "Đang chờ cấp SSL" }}</span>
          </span>
        </div>
      </div>
    </section>

    <section class="custom-domain-panel" aria-labelledby="custom-domain-title">
      <header class="custom-domain-header">
        <div>
          <h2 id="custom-domain-title">Tên miền riêng của phòng khám</h2>
          <p>Liên kết tên miền thương hiệu riêng để bệnh nhân truy cập trực tiếp vào Website phòng khám.</p>
        </div>
        <button type="button" class="primary-btn" :disabled="addDomainBusy" @click="openAddDomainForm">
          <Plus :size="15" aria-hidden="true" />
          <span>Thêm tên miền</span>
        </button>
      </header>

      <form v-if="addDomainOpen" class="add-domain-form" @submit.prevent="registerDomain">
        <label for="custom-domain-input">
          <span>Tên miền mới</span>
          <input
            id="custom-domain-input"
            v-model.trim="newDomainName"
            type="text"
            inputmode="url"
            autocomplete="off"
            placeholder="Ví dụ: phongkhamantam.vn"
            :disabled="addDomainBusy"
          />
        </label>
        <div class="add-domain-actions">
          <button type="button" class="secondary-btn" :disabled="addDomainBusy" @click="cancelAddDomain">Hủy</button>
          <button type="submit" class="primary-btn" :disabled="addDomainBusy || !newDomainName.trim()">
            {{ addDomainBusy ? "Đang đăng ký..." : "Đăng ký tên miền" }}
          </button>
        </div>
      </form>

      <p v-if="loading" class="domain-action-status" role="status">Đang tải danh sách tên miền...</p>
      <p v-else-if="loadingError" class="domain-action-status domain-action-status--error" role="alert">
        {{ loadingError }}
      </p>

      <div v-else class="domain-table" role="table" aria-label="Danh sách tên miền riêng">
        <div class="domain-table__header" role="row">
          <span role="columnheader">Tên miền</span>
          <span role="columnheader">Trạng thái</span>
          <span role="columnheader">Kiểm tra gần nhất</span>
          <span role="columnheader">Thao tác</span>
        </div>

        <div v-for="domain in customDomains" :key="domain.id" class="domain-table__row" role="row">
          <div class="domain-cell" role="cell">
            <strong>{{ domain.domain }}</strong>
            <small>{{ domain.dnsSummary }}</small>
          </div>
          <div role="cell">
            <span class="state-pill" :data-state="domain.state">{{ domain.stateLabel }}</span>
          </div>
          <span role="cell" class="check-time">{{ domain.lastCheck }}</span>
          <div class="domain-actions" role="cell">
            <button type="button" class="mini-btn" :disabled="busyDomainId === domain.id" @click="retryDomain(domain)">
              Xác minh
            </button>
            <button type="button" class="mini-btn" :disabled="busyDomainId === domain.id" @click="refreshSsl(domain)">
              <RefreshCw :size="12" aria-hidden="true" />
              <span>Kiểm tra lại</span>
            </button>
            <button type="button" class="mini-btn" :disabled="busyDomainId === domain.id" @click="requestSsl(domain)">
              Cấp SSL
            </button>
          </div>
        </div>
      </div>

      <section class="dns-records-panel" aria-labelledby="dns-records-title">
        <header>
          <h3 id="dns-records-title">Bản ghi DNS cần cấu hình cho {{ primaryDomain?.domainName ?? "tên miền" }}</h3>
          <span>Tự động kiểm tra lại mỗi 5 phút</span>
        </header>

        <p v-if="dnsRecords.length === 0" class="dns-empty">
          Chưa có bản ghi DNS cần cấu hình thêm cho tên miền hiện tại.
        </p>
        <div v-for="record in dnsRecords" :key="`${record.type}-${record.host}`" class="dns-record-row">
          <strong>{{ record.type }}</strong>
          <span>{{ record.host }}</span>
          <code>{{ record.value }}</code>
          <small>{{ record.ttl }}</small>
          <button type="button" class="copy-btn" @click="copyDnsRecord(record)">
            <Copy :size="13" aria-hidden="true" />
            <span>Sao chép</span>
          </button>
        </div>
      </section>

      <p v-if="domainActionStatus" class="domain-action-status" role="status" aria-live="polite">
        {{ domainActionStatus }}
      </p>
    </section>

    <section class="dns-state-machine" aria-labelledby="dns-state-title">
      <div class="dns-state-intro">
        <h2 id="dns-state-title">Quy trình xác minh DNS & cấp chứng chỉ SSL</h2>
        <p>Chờ xác minh bản ghi TXT → Cập nhật DNS toàn cầu → Cấp chứng chỉ SSL → Hoạt động an toàn.</p>
      </div>

      <div class="dns-state-grid">
        <article v-for="step in verifySteps" :key="step.key" class="dns-state-card" :data-tone="step.tone">
          <span class="step-order">{{ step.order }}</span>
          <div class="step-icon" :data-tone="step.tone" aria-hidden="true">
            <component :is="step.icon" :size="18" />
          </div>
          <h3>{{ step.title }}</h3>
          <p>{{ step.description }}</p>
        </article>
      </div>
    </section>
  </section>
</template>

<style scoped>
.domain-settings-page {
  min-width: 0;
  display: grid;
  gap: 20px;
}

.subdomain-panel,
.custom-domain-panel,
.dns-state-machine {
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  padding: 22px 24px;
  display: grid;
  gap: 16px;
}

.section-head,
.custom-domain-header > div,
.dns-state-intro {
  display: grid;
  gap: 4px;
}

h2,
h3,
p {
  margin: 0;
}

h2 {
  color: #0f172a;
  font-size: 16px;
  font-weight: 800;
}

p {
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

.subdomain-value {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 16px 18px;
  background: #f8fafc;
}

.globe-icon {
  color: var(--color-brand-primary, #0d9488);
  flex-shrink: 0;
}

.subdomain-value strong {
  font-size: 15px;
  font-weight: 800;
  color: #0f172a;
}

.ssl-badge {
  margin-left: auto;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border-radius: 999px;
  padding: 5px 12px;
  background: #fef3c7;
  color: #b45309;
  font-size: 12px;
  font-weight: 700;
}

.ssl-badge[data-issued="true"] {
  background: #ecfdf5;
  color: #047857;
}

.custom-domain-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.primary-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.primary-btn:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.secondary-btn {
  min-height: 38px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 14px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.add-domain-form {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 14px;
  background: #f8fafc;
}

.add-domain-form label {
  display: grid;
  gap: 6px;
}

.add-domain-form span {
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
}

.add-domain-form input {
  min-height: 40px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
}

.add-domain-form input:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.add-domain-actions {
  display: flex;
  gap: 8px;
}

.domain-table {
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  overflow-x: auto;
}

.domain-table__header,
.domain-table__row {
  min-width: 640px;
  display: grid;
  grid-template-columns: minmax(200px, 1.4fr) 150px 130px auto;
  align-items: center;
  gap: 12px;
  padding: 12px 16px;
}

.domain-table__header {
  background: #f8fafc;
  border-bottom: 1px solid #e2e8f0;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
}

.domain-table__row {
  border-bottom: 1px solid #f1f5f9;
}

.domain-table__row:last-child {
  border-bottom: 0;
}

.domain-cell {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.domain-cell strong {
  font-size: 13px;
  font-weight: 800;
  color: #0f172a;
}

.domain-cell small,
.check-time {
  font-size: 12px;
  color: #64748b;
}

.state-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 4px 10px;
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.state-pill[data-state="active"] {
  background: #ecfdf5;
  color: #047857;
}

.state-pill[data-state="propagating"] {
  background: #eff6ff;
  color: #1d4ed8;
}

.state-pill[data-state="pending"] {
  background: #fef3c7;
  color: #b45309;
}

.state-pill[data-state="error"] {
  background: #fef2f2;
  color: #dc2626;
}

.domain-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.mini-btn,
.copy-btn {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 30px;
  border: 1px solid #cbd5e1;
  border-radius: 7px;
  padding: 0 10px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.mini-btn:hover:not(:disabled),
.copy-btn:hover {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.dns-records-panel {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 16px;
  background: #f8fafc;
}

.dns-records-panel header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.dns-records-panel h3 {
  font-size: 14px;
  font-weight: 800;
  color: #0f172a;
}

.dns-records-panel header span,
.dns-empty {
  font-size: 12px;
  color: #64748b;
}

.dns-record-row {
  display: grid;
  grid-template-columns: 64px 72px minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  padding: 10px 12px;
  background: #ffffff;
  font-size: 12px;
}

.dns-record-row code {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: #0f766e;
  font-weight: 600;
}

.domain-action-status {
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.domain-action-status--error {
  border-color: #fecaca;
  background: #fef2f2;
  color: #dc2626;
}

.dns-state-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 12px;
}

.dns-state-card {
  display: grid;
  align-content: start;
  gap: 8px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.step-order {
  font-size: 11px;
  font-weight: 800;
  color: #64748b;
  text-transform: uppercase;
}

.step-icon {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 9px;
  background: #e2e8f0;
  color: #0f172a;
}

.step-icon[data-tone="pending"] {
  background: #fef3c7;
  color: #b45309;
}

.step-icon[data-tone="propagating"],
.step-icon[data-tone="ssl"] {
  background: #ccfbf1;
  color: #0f766e;
}

.step-icon[data-tone="active"] {
  background: #ecfdf5;
  color: #047857;
}

.step-icon[data-tone="error"] {
  background: #fef2f2;
  color: #dc2626;
}

.dns-state-card h3 {
  font-size: 13px;
  font-weight: 800;
  color: #0f172a;
}

.dns-state-card p {
  font-size: 12px;
  line-height: 18px;
}

@media (max-width: 1100px) {
  .dns-state-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 720px) {
  .add-domain-form,
  .dns-record-row,
  .dns-state-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
