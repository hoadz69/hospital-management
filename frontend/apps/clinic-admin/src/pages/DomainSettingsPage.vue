<script setup lang="ts">
import { ref } from "vue";

type DomainState = "active" | "propagating" | "pending" | "error";

type CustomDomain = {
  domain: string;
  dnsSummary: string;
  state: DomainState;
  stateLabel: string;
  lastCheck: string;
};

type DnsRecord = {
  type: "A" | "CNAME" | "TXT";
  host: string;
  value: string;
  ttl: string;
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

const customDomains: CustomDomain[] = [
  {
    domain: "clinic-saigon.vn",
    dnsSummary: "Type: A + CNAME · TTL 3600",
    state: "active",
    stateLabel: "✓ Active",
    lastCheck: "2 phút trước"
  },
  {
    domain: "saigon-clinic.com",
    dnsSummary: "Type: A + CNAME · TTL 3600",
    state: "propagating",
    stateLabel: "⏳ DNS propagating",
    lastCheck: "30 giây trước"
  },
  {
    domain: "tamducclinic.com.vn",
    dnsSummary: "Type: A + CNAME · TTL 3600",
    state: "pending",
    stateLabel: "⏰ Pending TXT verify",
    lastCheck: "5 phút trước"
  },
  {
    domain: "phongkham-q1.net",
    dnsSummary: "Type: A + CNAME · TTL 3600",
    state: "error",
    stateLabel: "✕ Error: TXT mismatch",
    lastCheck: "1 giờ trước"
  }
];

const dnsRecords: DnsRecord[] = [
  { type: "A", host: "@", value: "76.76.21.21", ttl: "TTL 3600" },
  { type: "CNAME", host: "www", value: "cname.clinicos.vn", ttl: "TTL 3600" },
  { type: "TXT", host: "_clinicos-verify", value: "clinicos-tenant-verify=8a7f3e2c", ttl: "TTL 300" }
];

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

const domainActionStatus = ref("");

function recordDomainAction(action: string, target?: string) {
  domainActionStatus.value =
    `UI-only: ${action}${target ? ` cho ${target}` : ""} chờ domain management/DNS/SSL API; chưa gọi persistence.`;
}

async function copyDnsRecord(record: DnsRecord) {
  try {
    await navigator.clipboard.writeText(record.value);
    domainActionStatus.value = `Đã copy ${record.type} ${record.host} value vào clipboard.`;
  } catch {
    domainActionStatus.value = `Không copy được ${record.type} ${record.host}; vui lòng copy thủ công từ DNS record.`;
  }
}
</script>

<template>
  <section class="domain-settings-page" aria-labelledby="domain-settings-title">
    <section class="subdomain-panel" aria-labelledby="domain-settings-title">
      <h2 id="domain-settings-title">Subdomain mặc định</h2>
      <p>Mỗi tenant có 1 subdomain mặc định không thể xóa, chỉ rename.</p>

      <div class="subdomain-row">
        <div class="subdomain-value">
          <strong>clinic-saigon-q1</strong>
          <span>.clinicos.vn</span>
          <small>🔒 SSL Active</small>
        </div>
        <button type="button" @click="recordDomainAction('Rename slug', 'clinic-saigon-q1.clinicos.vn')">
          Rename slug
        </button>
      </div>
    </section>

    <section class="custom-domain-panel" aria-labelledby="custom-domain-title">
      <header class="custom-domain-header">
        <div>
          <h2 id="custom-domain-title">Custom domain</h2>
          <p>Liên kết tên miền riêng. Pattern: Vercel 4-state DNS verify.</p>
        </div>
        <button type="button" @click="recordDomainAction('Thêm domain')">+ Thêm domain</button>
      </header>

      <div class="domain-table" role="table" aria-label="Custom domains">
        <div class="domain-table__header" role="row">
          <span role="columnheader">Domain</span>
          <span role="columnheader">State</span>
          <span role="columnheader">Last check</span>
          <span role="columnheader">Action</span>
        </div>

        <div v-for="domain in customDomains" :key="domain.domain" class="domain-table__row" role="row">
          <div class="domain-cell" role="cell">
            <strong>{{ domain.domain }}</strong>
            <small>{{ domain.dnsSummary }}</small>
          </div>
          <div role="cell">
            <span class="state-pill" :data-state="domain.state">{{ domain.stateLabel }}</span>
          </div>
          <span role="cell">{{ domain.lastCheck }}</span>
          <div class="domain-actions" role="cell">
            <button type="button" @click="recordDomainAction('Verify DNS', domain.domain)">Verify</button>
            <button type="button" @click="recordDomainAction('Recheck DNS', domain.domain)">Recheck</button>
            <button type="button" aria-label="More domain actions" @click="recordDomainAction('More actions', domain.domain)">
              ...
            </button>
          </div>
        </div>
      </div>

      <section class="dns-records-panel" aria-labelledby="dns-records-title">
        <header>
          <h3 id="dns-records-title">DNS records cần cấu hình cho clinic-saigon.vn</h3>
          <span>🔄 Auto-recheck mỗi 5 phút</span>
        </header>

        <div v-for="record in dnsRecords" :key="`${record.type}-${record.host}`" class="dns-record-row">
          <strong>{{ record.type }}</strong>
          <span>{{ record.host }}</span>
          <code>{{ record.value }}</code>
          <small>{{ record.ttl }}</small>
          <button type="button" @click="copyDnsRecord(record)">📋 Copy</button>
        </div>
      </section>

      <p v-if="domainActionStatus" class="domain-action-status" role="status" aria-live="polite">
        {{ domainActionStatus }}
      </p>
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
  .dns-records-panel header,
  .dns-record-row {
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
