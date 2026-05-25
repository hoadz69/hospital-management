<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type {
  DomainDnsRecord,
  DomainDnsSslState,
  DomainResponse,
  RegisterDomainRequest
} from "@clinic-saas/shared-types";
import { domainSettingsClient, type DomainSettingsSource } from "../services/domainSettingsClient";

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

type DomainSlugDraft = {
  domainId: string;
  currentDomain: string;
  currentSlug: string;
  proposedSlug: string;
  statusMessage: string;
};

type DomainStateActionDraft = {
  action: string;
  target: string;
  description: string;
};

type VerifyStep = {
  key: string;
  order: string;
  title: string;
  label: string;
  icon: string;
  description: string;
  action: string;
  tone: DomainState | "ssl";
};

const verifySteps: VerifyStep[] = [
  {
    key: "pending",
    order: "1. PENDING TXT VERIFY",
    title: "Pending",
    label: "Pending",
    icon: "⏰",
    description: "Đang chờ TXT record xuất hiện. Vui lòng thêm record sau và bấm Verify.",
    action: "Hướng dẫn DNS provider",
    tone: "pending"
  },
  {
    key: "propagating",
    order: "2. DNS PROPAGATING",
    title: "Propagating",
    label: "Propagating",
    icon: "🌐",
    description: "DNS đã được phát hiện, đang lan truyền toàn cầu. ETA 5-30 phút tùy provider.",
    action: "Countdown 12:34",
    tone: "propagating"
  },
  {
    key: "ssl",
    order: "3. SSL ISSUING",
    title: "SSL Issuing",
    label: "SSL issuing",
    icon: "🔒",
    description: "Đang xin SSL certificate qua Let's Encrypt ACME challenge. ETA 1-3 phút.",
    action: "Loading...",
    tone: "ssl"
  },
  {
    key: "active",
    order: "4. ACTIVE",
    title: "Active",
    label: "Active",
    icon: "✓",
    description: "Domain hoạt động đầy đủ. SSL hợp lệ đến 12/08/2026. Auto-renew bật.",
    action: "View certificate",
    tone: "active"
  },
  {
    key: "error",
    order: "5. ERROR",
    title: "Error",
    label: "Error",
    icon: "✕",
    description: "TXT record mismatch. Expected: clinicos-tenant-verify=8a7f3e2c. Actual: chưa thấy record.",
    action: "Diagnostic + Retry",
    tone: "error"
  }
];

const loading = ref(false);
const loadingError = ref("");
const dataSource = ref<DomainSettingsSource>("mock");
const domainActionStatus = ref("");
const busyDomainId = ref("");
const addDomainOpen = ref(false);
const addDomainBusy = ref(false);
const newDomainName = ref("");
const domainStates = ref<DomainDnsSslState[]>([]);
const slugDraft = ref<DomainSlugDraft | null>(null);
const stateActionDraft = ref<DomainStateActionDraft | null>(null);

const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));
const primaryDomain = computed(() => domainStates.value.find((item) => item.sslStatus === "issued") ?? domainStates.value[0] ?? null);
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
  if (domain.dnsStatus === "failed" || domain.sslStatus === "failed") return "Error";
  if (domain.dnsStatus === "verified" && domain.sslStatus === "issued") return "Active";
  if (domain.sslStatus === "pending") return "SSL pending";
  if (domain.dnsStatus === "propagating") return "DNS propagating";
  return "Pending TXT verify";
}

function formatDnsSummary(domain: DomainDnsSslState): string {
  const records = domain.dnsRecords.map((record) => record.recordType).join(" + ");
  const retry = domain.retryCount > 0 ? ` · Retry ${domain.retryCount}` : "";
  return `${records || "DNS records"}${retry}`;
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
  const dnsRecords: DomainDnsRecord[] = domain.dnsTarget
    ? [
        {
          recordType: "CNAME",
          host: "@",
          expectedValue: domain.dnsTarget,
          actualValue: null,
          status: toDnsStatus(domain.status),
          message: "Trỏ domain về DNS target rồi bấm Verify sau khi DNS propagates."
        }
      ]
    : [];

  return {
    domainId: domain.id,
    domainName: domain.domainName,
    dnsStatus: toDnsStatus(domain.status),
    dnsRecords,
    lastCheckedAt: domain.lastCheckedAtUtc,
    retryCount: 0,
    nextRetryAt: null,
    sslStatus: toSslStatus(domain.sslState),
    sslIssuer: null,
    expiresAt: null,
    message: domain.lastErrorMessage ?? "Domain đã được đăng ký, đang chờ xác minh DNS."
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
    dataSource.value = result.source;
  } catch (error) {
    loadingError.value = error instanceof Error ? error.message : "Không tải được trạng thái domain.";
  } finally {
    loading.value = false;
  }
}

function recordDomainAction(action: string, target?: string) {
  stateActionDraft.value = {
    action,
    target: target ?? "Domain state",
    description:
      `${action}${target ? ` cho ${target}` : ""}: draft thao tac local; chua goi DNS provider, ACME, edge reload hay audit persistence.`
  };
  domainActionStatus.value = stateActionDraft.value.description;
}

function clearDomainActionDraft() {
  stateActionDraft.value = null;
}

function createDomainSlugDraft(domain: DomainDnsSslState | null): DomainSlugDraft | null {
  if (!domain) {
    return null;
  }

  const currentSlug = domain.domainName.split(".")[0] || domain.domainName;
  return {
    domainId: domain.domainId,
    currentDomain: domain.domainName,
    currentSlug,
    proposedSlug: `${currentSlug}-clinic`,
    statusMessage:
      `${domain.domainName}: draft rename slug local da san sang; chua goi tenant domain API, DNS rewrite hay SSL reissue.`
  };
}

function openSlugDraft() {
  slugDraft.value = createDomainSlugDraft(primaryDomain.value);
  domainActionStatus.value =
    slugDraft.value?.statusMessage ?? "Khong tao duoc draft rename slug vi chua co primary domain.";
}

function openAddDomainForm() {
  addDomainOpen.value = true;
  clearDomainActionDraft();
  domainActionStatus.value = "";
}

function cancelAddDomain() {
  addDomainOpen.value = false;
  newDomainName.value = "";
  clearDomainActionDraft();
}

async function registerDomain() {
  clearDomainActionDraft();
  const request = createRegisterDomainRequest();
  if (!request.domainName || !request.domainName.includes(".")) {
    domainActionStatus.value = "Vui lòng nhập domain hợp lệ, ví dụ clinic.example.vn.";
    return;
  }

  addDomainBusy.value = true;
  domainActionStatus.value = "";
  try {
    const registered = await domainSettingsClient.registerDomain(request);
    upsertRegisteredDomain(registered);
    addDomainOpen.value = false;
    newDomainName.value = "";
    domainActionStatus.value = `${dataSourceLabel.value}: đã đăng ký ${registered.domainName}, chờ xác minh DNS.`;

    const registeredId = registered.id;
    await loadDomainStates();
    if (!domainStates.value.some((item) => item.domainId === registeredId)) {
      upsertRegisteredDomain(registered);
    }
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không đăng ký được domain.";
  } finally {
    addDomainBusy.value = false;
  }
}

async function retryDomain(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  clearDomainActionDraft();
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.retryDns(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `${dataSourceLabel.value}: đã gửi retry DNS cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không retry DNS được.";
  } finally {
    busyDomainId.value = "";
  }
}

async function refreshSsl(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  clearDomainActionDraft();
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.refreshSslStatus(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `${dataSourceLabel.value}: đã tải lại SSL state cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không tải được SSL state.";
  } finally {
    busyDomainId.value = "";
  }
}

async function requestSsl(domain: CustomDomain) {
  busyDomainId.value = domain.id;
  clearDomainActionDraft();
  domainActionStatus.value = "";
  try {
    const updated = await domainSettingsClient.requestSsl(domain.id);
    replaceDomainState(updated);
    domainActionStatus.value = `${dataSourceLabel.value}: đã queue SSL pending state cho ${updated.domainName}.`;
  } catch (error) {
    domainActionStatus.value = error instanceof Error ? error.message : "Không queue SSL được.";
  } finally {
    busyDomainId.value = "";
  }
}

async function copyDnsRecord(record: DnsRecord) {
  const target = `${record.type} ${record.host}`;
  try {
    await navigator.clipboard.writeText(record.value);
    stateActionDraft.value = {
      action: "Copy DNS record",
      target,
      description:
        `${target}: da copy value vao clipboard; day la thao tac local, chua goi DNS provider, ACME hay audit persistence.`
    };
  } catch {
    stateActionDraft.value = {
      action: "Copy DNS record",
      target,
      description:
        `${target}: khong copy duoc bang Clipboard API; vui long copy thu cong, chua goi DNS provider, ACME hay audit persistence.`
    };
  }
  domainActionStatus.value = stateActionDraft.value.description;
}

onMounted(loadDomainStates);
</script>

<template>
  <section class="domain-settings-page" aria-labelledby="domain-settings-title">
    <section class="subdomain-panel" aria-labelledby="domain-settings-title">
      <h2 id="domain-settings-title">Subdomain mặc định</h2>
      <p>Mỗi tenant có 1 subdomain mặc định không thể xóa, chỉ rename.</p>

      <div class="subdomain-row">
        <div class="subdomain-value">
          <strong>{{ primaryDomain?.domainName ?? "Chưa có domain" }}</strong>
          <span>{{ dataSourceLabel }}</span>
          <small>{{ primaryDomain?.sslStatus === "issued" ? "SSL Active" : "SSL pending" }}</small>
        </div>
        <button type="button" @click="openSlugDraft">
          Rename slug
        </button>
      </div>

      <section v-if="slugDraft" class="slug-draft-card" aria-labelledby="slug-draft-title">
        <p>Local slug draft</p>
        <h3 id="slug-draft-title">{{ slugDraft.currentDomain }}</h3>
        <div>
          <span>{{ slugDraft.currentSlug }}</span>
          <strong>{{ slugDraft.proposedSlug }}</strong>
        </div>
        <small>Tenant domain rename API, DNS rewrite và SSL reissue vẫn là backend/provider slice sau.</small>
      </section>
    </section>

    <section class="custom-domain-panel" aria-labelledby="custom-domain-title">
      <header class="custom-domain-header">
        <div>
          <h2 id="custom-domain-title">Custom domain</h2>
          <p>Liên kết tên miền riêng. Pattern: Vercel 4-state DNS verify.</p>
        </div>
        <button type="button" :disabled="addDomainBusy" @click="openAddDomainForm">+ Thêm domain</button>
      </header>

      <form v-if="addDomainOpen" class="add-domain-form" @submit.prevent="registerDomain">
        <label for="custom-domain-input">
          <span>Domain mới</span>
          <input
            id="custom-domain-input"
            v-model.trim="newDomainName"
            type="text"
            inputmode="url"
            autocomplete="off"
            placeholder="clinic.example.vn"
            :disabled="addDomainBusy"
          />
        </label>
        <div class="add-domain-actions">
          <button type="button" :disabled="addDomainBusy" @click="cancelAddDomain">Hủy</button>
          <button type="submit" :disabled="addDomainBusy || !newDomainName.trim()">
            {{ addDomainBusy ? "Đang đăng ký..." : "Đăng ký domain" }}
          </button>
        </div>
      </form>

      <p v-if="loading" class="domain-action-status" role="status">Đang tải domain từ Gateway...</p>
      <p v-else-if="loadingError" class="domain-action-status" role="alert">{{ loadingError }}</p>

      <div v-else class="domain-table" role="table" aria-label="Custom domains">
        <div class="domain-table__header" role="row">
          <span role="columnheader">Domain</span>
          <span role="columnheader">State</span>
          <span role="columnheader">Last check</span>
          <span role="columnheader">Action</span>
        </div>

        <div v-for="domain in customDomains" :key="domain.id" class="domain-table__row" role="row">
          <div class="domain-cell" role="cell">
            <strong>{{ domain.domain }}</strong>
            <small>{{ domain.dnsSummary }}</small>
          </div>
          <div role="cell">
            <span class="state-pill" :data-state="domain.state">{{ domain.stateLabel }}</span>
          </div>
          <span role="cell">{{ domain.lastCheck }}</span>
          <div class="domain-actions" role="cell">
            <button type="button" :disabled="busyDomainId === domain.id" @click="retryDomain(domain)">Verify</button>
            <button type="button" :disabled="busyDomainId === domain.id" @click="refreshSsl(domain)">Recheck</button>
            <button type="button" :disabled="busyDomainId === domain.id" @click="requestSsl(domain)">
              SSL
            </button>
          </div>
        </div>
      </div>

      <section class="dns-records-panel" aria-labelledby="dns-records-title">
        <header>
          <h3 id="dns-records-title">DNS records cần cấu hình cho {{ primaryDomain?.domainName ?? "domain" }}</h3>
          <span>Auto-recheck mỗi 5 phút</span>
        </header>

        <p v-if="dnsRecords.length === 0" class="domain-action-status">Chưa có DNS record từ API.</p>
        <div v-for="record in dnsRecords" :key="`${record.type}-${record.host}`" class="dns-record-row">
          <strong>{{ record.type }}</strong>
          <span>{{ record.host }}</span>
          <code>{{ record.value }}</code>
          <small>{{ record.ttl }}</small>
          <button type="button" @click="copyDnsRecord(record)">Copy</button>
        </div>
      </section>

      <p v-if="domainActionStatus" class="domain-action-status" role="status" aria-live="polite">
        {{ domainActionStatus }}
      </p>

      <section v-if="stateActionDraft" class="domain-local-draft-card" aria-labelledby="domain-local-draft-title">
        <p>Local domain action</p>
        <h3 id="domain-local-draft-title">{{ stateActionDraft.action }}</h3>
        <span>{{ stateActionDraft.target }}</span>
        <small>{{ stateActionDraft.description }}</small>
      </section>
    </section>

    <section class="dns-state-machine" aria-labelledby="dns-state-title">
      <div class="dns-state-intro">
        <h2 id="dns-state-title">5 trạng thái DNS — Vercel pattern</h2>
        <p>
          Pending TXT verify → DNS propagating → SSL issuing → Active. Error có thể xảy ra ở bất kỳ bước, có retry.
        </p>
      </div>

      <div class="dns-state-grid">
        <article v-for="step in verifySteps" :key="step.key" class="dns-state-card" :data-tone="step.tone">
          <span>{{ step.order }}</span>
          <div aria-hidden="true">{{ step.icon }}</div>
          <h3>{{ step.title }}</h3>
          <p>{{ step.description }}</p>
          <button type="button" @click="recordDomainAction(step.action, step.title)">{{ step.action }}</button>
        </article>
      </div>

      <section class="state-flow" aria-labelledby="state-flow-title">
        <h3 id="state-flow-title">State machine flow</h3>
        <div class="state-flow-row">
          <template v-for="(step, index) in verifySteps.filter((item) => item.tone !== 'error')" :key="step.key">
            <span :data-tone="step.tone">{{ index === 0 ? "Add domain" : step.label }}</span>
            <i v-if="index < 4" aria-hidden="true"></i>
          </template>
        </div>
      </section>
    </section>
  </section>
</template>

<style scoped>
.domain-settings-page {
  min-width: 0;
  display: grid;
  gap: 24px;
}

.subdomain-panel,
.custom-domain-panel,
.dns-state-machine,
.state-flow {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
}

.subdomain-panel,
.custom-domain-panel {
  display: grid;
  gap: 16px;
  padding: 24px 28px;
}

.subdomain-panel h2,
.subdomain-panel p,
.custom-domain-panel h2,
.custom-domain-panel p,
.dns-records-panel h3,
.dns-state-intro h2,
.dns-state-intro p,
.dns-state-card h3,
.dns-state-card p,
.state-flow h3 {
  margin: 0;
}

.subdomain-panel h2,
.custom-domain-panel h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.subdomain-panel p,
.custom-domain-panel p,
.dns-state-intro p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 18px;
}

.subdomain-row {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  padding-top: 8px;
}

.subdomain-value {
  min-width: 0;
  min-height: 92px;
  display: flex;
  align-items: center;
  gap: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 16px;
  background: var(--color-surface-muted);
}

.subdomain-value strong,
.subdomain-value span {
  overflow: hidden;
  font-size: 16px;
  line-height: 20px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.subdomain-value strong {
  color: var(--color-text-primary);
}

.subdomain-value span {
  color: var(--color-text-secondary);
}

.subdomain-value small {
  margin-left: auto;
  border-radius: 6px;
  padding: 4px 8px;
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
  color: var(--color-status-success);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.subdomain-row > button,
.custom-domain-header > button {
  min-height: 44px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 20px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
}

.slug-draft-card {
  display: grid;
  gap: 10px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 34%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.slug-draft-card p,
.slug-draft-card h3,
.slug-draft-card small {
  margin: 0;
}

.slug-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.slug-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.slug-draft-card div {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.slug-draft-card span,
.slug-draft-card strong {
  border-radius: 6px;
  padding: 5px 8px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 16px;
}

.slug-draft-card strong {
  color: var(--color-status-info);
}

.slug-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.custom-domain-header {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
}

.custom-domain-header > div {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.custom-domain-header > button {
  border: 0;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.add-domain-form {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 14px;
  background: var(--color-surface-muted);
}

.add-domain-form label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.add-domain-form span {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0;
}

.add-domain-form input {
  min-width: 0;
  min-height: 42px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
}

.add-domain-actions {
  display: flex;
  gap: 8px;
}

.add-domain-actions button {
  min-height: 42px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 14px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
}

.add-domain-actions button[type="submit"] {
  border-color: transparent;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.custom-domain-header > button:disabled,
.add-domain-actions button:disabled,
.add-domain-form input:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.domain-table {
  min-width: 0;
  display: grid;
}

.domain-table__header,
.domain-table__row {
  min-width: 0;
  display: grid;
  grid-template-columns: 2fr 1fr 1fr 1fr;
  align-items: center;
  gap: 16px;
}

.domain-table__header {
  border-radius: 8px;
  padding: 12px 16px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0;
}

.domain-table__row {
  border: 1px solid var(--color-border-subtle);
  border-top: 0;
  padding: 14px 16px;
  color: var(--color-text-secondary);
  font-size: 12px;
}

.domain-table__row:nth-child(2) {
  border-top: 1px solid var(--color-border-subtle);
  margin-top: 12px;
}

.domain-cell {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.domain-cell strong {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 16px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.domain-cell small {
  overflow: hidden;
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 14px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.state-pill {
  display: inline-flex;
  min-height: 24px;
  align-items: center;
  border-radius: 999px;
  padding: 0 10px;
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.state-pill[data-state="active"] {
  background: var(--color-status-success);
}

.state-pill[data-state="propagating"] {
  background: var(--color-status-info);
}

.state-pill[data-state="pending"] {
  background: var(--color-status-warning);
}

.state-pill[data-state="error"] {
  background: var(--color-status-danger);
}

.domain-actions {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.domain-actions button {
  min-height: 28px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 0 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 700;
}

.dns-records-panel {
  display: grid;
  gap: 10px;
  border-radius: 12px;
  padding: 18px 20px;
  background: var(--color-admin-sidebar);
}

.dns-records-panel header {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
}

.dns-records-panel h3 {
  color: var(--color-on-brand);
  font-size: 13px;
  line-height: 17px;
}

.dns-records-panel header span {
  border-radius: 6px;
  padding: 4px 8px;
  background: color-mix(in srgb, var(--color-surface-elevated) 9%, var(--color-admin-sidebar));
  color: color-mix(in srgb, var(--color-on-brand) 70%, var(--color-text-muted));
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.dns-record-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 60px minmax(70px, auto) minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 12px;
  border-radius: 6px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-surface-elevated) 5%, var(--color-admin-sidebar));
}

.dns-record-row strong {
  display: grid;
  place-items: center;
  min-height: 20px;
  border-radius: 4px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 10px;
}

.dns-record-row span,
.dns-record-row small {
  color: color-mix(in srgb, var(--color-on-brand) 68%, var(--color-text-muted));
  font-size: 11px;
  white-space: nowrap;
}

.dns-record-row code {
  min-width: 0;
  overflow: hidden;
  color: var(--color-on-brand);
  font-family: var(--font-family-mono);
  font-size: 12px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.dns-record-row button {
  min-height: 24px;
  border: 0;
  border-radius: 4px;
  padding: 0 6px;
  background: color-mix(in srgb, var(--color-surface-elevated) 9%, var(--color-admin-sidebar));
  color: var(--color-on-brand);
  font-size: 10px;
  font-weight: 700;
}

.domain-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.domain-local-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-warning) 34%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-warning) 8%, var(--color-surface-elevated));
}

.domain-local-draft-card p,
.domain-local-draft-card h3,
.domain-local-draft-card span,
.domain-local-draft-card small {
  margin: 0;
}

.domain-local-draft-card p {
  color: var(--color-status-warning);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.domain-local-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.domain-local-draft-card span,
.domain-local-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.dns-state-machine {
  display: grid;
  gap: 16px;
  padding: 24px 0 0;
  background: transparent;
  border: 0;
}

.dns-state-intro {
  display: grid;
  gap: 8px;
}

.dns-state-intro h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  line-height: 24px;
}

.dns-state-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 16px;
}

.dns-state-card {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 12px;
  border: 2px solid var(--step-color);
  border-radius: 12px;
  padding: 20px;
  background: var(--color-surface-elevated);
}

.dns-state-card[data-tone="pending"] {
  --step-color: var(--color-status-warning);
}

.dns-state-card[data-tone="propagating"] {
  --step-color: var(--color-status-info);
}

.dns-state-card[data-tone="ssl"] {
  --step-color: var(--color-status-specialty);
}

.dns-state-card[data-tone="active"] {
  --step-color: var(--color-status-success);
}

.dns-state-card[data-tone="error"] {
  --step-color: var(--color-status-danger);
}

.dns-state-card > span {
  justify-self: start;
  border-radius: 4px;
  padding: 2px 6px;
  background: var(--step-color);
  color: var(--color-on-brand);
  font-size: 9px;
  line-height: 12px;
  font-weight: 800;
  letter-spacing: 0;
  white-space: nowrap;
}

.dns-state-card > div {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: var(--step-color);
  color: var(--color-on-brand);
  font-size: 16px;
  font-weight: 800;
}

.dns-state-card h3 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.dns-state-card p {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.dns-state-card button {
  min-height: 30px;
  border: 0;
  border-radius: 6px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 700;
}

.state-flow {
  display: grid;
  gap: 16px;
  padding: 24px;
}

.state-flow h3 {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 17px;
}

.state-flow-row {
  display: grid;
  grid-template-columns: auto minmax(24px, 1fr) auto minmax(24px, 1fr) auto minmax(24px, 1fr) auto minmax(24px, 1fr) auto;
  align-items: center;
}

.state-flow-row span {
  border-radius: 999px;
  padding: 8px 12px;
  background: var(--step-color, var(--color-status-draft));
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.state-flow-row span[data-tone="pending"] {
  --step-color: var(--color-status-warning);
}

.state-flow-row span[data-tone="propagating"] {
  --step-color: var(--color-status-info);
}

.state-flow-row span[data-tone="ssl"] {
  --step-color: var(--color-status-specialty);
}

.state-flow-row span[data-tone="active"] {
  --step-color: var(--color-status-success);
}

.state-flow-row i {
  height: 2px;
  background: var(--color-text-muted);
}

@media (max-width: 1180px) {
  .domain-table__header {
    display: none;
  }

  .domain-table__row {
    grid-template-columns: minmax(0, 1fr);
    align-items: start;
    gap: 10px;
    border-top: 1px solid var(--color-border-subtle);
    margin-top: 10px;
  }

  .dns-state-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .state-flow-row {
    grid-template-columns: 1fr;
    gap: 8px;
  }

  .state-flow-row i {
    width: 2px;
    height: 18px;
    justify-self: center;
  }
}

@media (max-width: 760px) {
  .subdomain-panel,
  .custom-domain-panel {
    padding: 20px;
  }

  .subdomain-row,
  .custom-domain-header,
  .add-domain-form,
  .dns-records-panel header,
  .dns-record-row {
    grid-template-columns: 1fr;
  }

  .add-domain-actions {
    display: grid;
    grid-template-columns: 1fr;
  }

  .subdomain-value {
    min-height: 0;
    display: grid;
    gap: 4px;
    padding: 16px;
  }

  .subdomain-value small {
    margin-left: 0;
    justify-self: start;
  }

  .subdomain-row > button,
  .custom-domain-header > button {
    width: 100%;
  }

  .dns-record-row strong {
    width: 60px;
  }

  .dns-state-grid {
    grid-template-columns: 1fr;
  }
}
</style>
