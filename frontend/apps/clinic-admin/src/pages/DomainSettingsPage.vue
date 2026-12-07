<script setup lang="ts">
import {
  AlertCircle,
  Check,
  CheckCircle2,
  Clock,
  Copy,
  ExternalLink,
  Globe,
  Lock,
  Plus,
  RefreshCw,
  ShieldCheck
} from "lucide-vue-next";
import { computed, onBeforeUnmount, onMounted, ref, type Component } from "vue";
import type {
  DomainDnsRecord,
  DomainDnsSslState,
  DomainResponse,
  RegisterDomainRequest
} from "@clinic-saas/shared-types";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import { publicWebsitePreviewUrl } from "../components/clinicNavigation";
import { domainSettingsClient } from "../services/domainSettingsClient";

type DomainState = "active" | "propagating" | "pending" | "error";
type DomainPrimaryAction = "verify-dns" | "request-ssl" | "check-ssl" | "recheck";

type CustomDomainRow = {
  id: string;
  domain: string;
  dnsSummary: string;
  state: DomainState;
  stateLabel: string;
  lastCheck: string;
  primaryAction: DomainPrimaryAction;
  primaryActionLabel: string;
};

type DnsRecordView = {
  key: string;
  type: DomainDnsRecord["recordType"];
  host: string;
  value: string;
  ttl: string;
};

type VerifyStep = {
  key: string;
  order: string;
  title: string;
  icon: Component;
  description: string;
  tone: DomainState | "ssl";
};

const verifySteps: VerifyStep[] = [
  {
    key: "pending",
    order: "Bước 1",
    title: "Cấu hình & xác minh DNS",
    icon: Clock,
    description: "Thêm bản ghi CNAME / TXT tại nhà cung cấp tên miền rồi nhấn Xác minh DNS.",
    tone: "pending"
  },
  {
    key: "propagating",
    order: "Bước 2",
    title: "Đồng bộ DNS toàn cầu",
    icon: Globe,
    description: "Hệ thống ghi nhận bản ghi hợp lệ và chờ lan truyền DNS (thường mất 5–30 phút).",
    tone: "propagating"
  },
  {
    key: "ssl",
    order: "Bước 3",
    title: "Cấp chứng chỉ SSL tự động",
    icon: Lock,
    description: "Chứng chỉ bảo mật HTTPS (SSL) được cấp phát tự động qua ACME trong 1–3 phút.",
    tone: "ssl"
  },
  {
    key: "active",
    order: "Bước 4",
    title: "Hoạt động an toàn HTTPS",
    icon: Check,
    description: "Tên miền chính thức hoạt động ổn định với chứng chỉ SSL tự động gia hạn.",
    tone: "active"
  }
];

const loading = ref(false);
const loadingError = ref("");
const domainActionStatus = ref("");
const domainActionTone = ref<"info" | "error">("info");
const busyDomainId = ref("");
const addDomainOpen = ref(false);
const addDomainBusy = ref(false);
const newDomainName = ref("");
const domainStates = ref<DomainDnsSslState[]>([]);
const selectedCustomDomainId = ref("");

const copiedKey = ref("");
let copyFeedbackTimer: ReturnType<typeof setTimeout> | null = null;

/**
 * Nhận diện tên miền phụ mặc định miễn phí do nền tảng cấp (*.clinicos.vn).
 */
function isDefaultSubdomain(domainName: string): boolean {
  return /\.clinicos\.vn$/i.test(domainName.trim());
}

/**
 * Định dạng ngày giờ chuẩn Việt Nam DD/MM/YYYY HH:mm.
 */
function formatDateTimeVi(value: string | null): string {
  if (!value) {
    return "Chưa kiểm tra";
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return "Chưa kiểm tra";
  }

  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  const hh = String(date.getHours()).padStart(2, "0");
  const min = String(date.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
}

const defaultSubdomainState = computed(
  () => domainStates.value.find((item) => isDefaultSubdomain(item.domainName)) ?? null
);

const defaultSubdomainName = computed(
  () => defaultSubdomainState.value?.domainName ?? "thucphamthuytrang.site"
);

const customOnlyDomainStates = computed(() =>
  domainStates.value.filter((item) => !isDefaultSubdomain(item.domainName))
);

const customOnlyDomains = computed<CustomDomainRow[]>(() =>
  customOnlyDomainStates.value.map((domain) => {
    const primaryAction = resolvePrimaryAction(domain);
    return {
      id: domain.domainId,
      domain: domain.domainName,
      dnsSummary: formatDnsSummary(domain),
      state: toDomainState(domain),
      stateLabel: toStateLabel(domain),
      lastCheck: formatDateTimeVi(domain.lastCheckedAt),
      primaryAction,
      primaryActionLabel: primaryActionLabel(primaryAction)
    };
  })
);

const activeCustomDomainState = computed<DomainDnsSslState | null>(() => {
  if (customOnlyDomainStates.value.length === 0) {
    return null;
  }

  const chosen = customOnlyDomainStates.value.find((item) => item.domainId === selectedCustomDomainId.value);
  if (chosen) {
    return chosen;
  }

  return (
    customOnlyDomainStates.value.find((item) => item.dnsStatus !== "verified" || item.sslStatus !== "issued")
    ?? customOnlyDomainStates.value[0]
    ?? null
  );
});

const dnsRecords = computed<DnsRecordView[]>(() =>
  (activeCustomDomainState.value?.dnsRecords ?? []).map((record, index) => ({
    key: `${record.recordType}-${record.host}-${index}`,
    type: record.recordType,
    host: record.host || "@",
    value: record.expectedValue,
    ttl: record.status === "pending" ? "300 giây" : "3600 giây"
  }))
);

function resolvePrimaryAction(domain: DomainDnsSslState): DomainPrimaryAction {
  if (domain.dnsStatus !== "verified") {
    return "verify-dns";
  }

  if (domain.sslStatus === "none" || domain.sslStatus === "failed") {
    return "request-ssl";
  }

  if (domain.sslStatus === "pending") {
    return "check-ssl";
  }

  return "recheck";
}

function primaryActionLabel(action: DomainPrimaryAction): string {
  if (action === "verify-dns") return "Xác minh DNS";
  if (action === "request-ssl") return "Cấp chứng chỉ SSL";
  if (action === "check-ssl") return "Kiểm tra SSL";
  return "Kiểm tra lại";
}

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
  if (domain.dnsStatus === "verified") return "Chờ cấp SSL";
  if (domain.dnsStatus === "propagating") return "Đang cập nhật DNS";
  return "Chờ xác minh DNS";
}

function formatDnsSummary(domain: DomainDnsSslState): string {
  const records = domain.dnsRecords.map((record) => record.recordType).join(" + ");
  const retry = domain.retryCount > 0 ? ` · Kiểm tra ${domain.retryCount} lần` : "";
  return `${records || "Bản ghi DNS"}${retry}`;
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
          message: "Trỏ tên miền về địa chỉ DNS mục tiêu rồi nhấn Xác minh DNS."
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
  } else {
    domainStates.value = [nextState, ...domainStates.value];
  }

  if (!isDefaultSubdomain(nextState.domainName)) {
    selectedCustomDomainId.value = nextState.domainId;
  }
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
    if (
      !selectedCustomDomainId.value
      || !customOnlyDomainStates.value.some((item) => item.domainId === selectedCustomDomainId.value)
    ) {
      selectedCustomDomainId.value = customOnlyDomainStates.value[0]?.domainId ?? "";
    }
  } catch (error) {
    loadingError.value = error instanceof Error ? error.message : "Không thể tải danh sách tên miền.";
  } finally {
    loading.value = false;
  }
}

function openAddDomainForm() {
  addDomainOpen.value = true;
  domainActionStatus.value = "";
  domainActionTone.value = "info";
}

function cancelAddDomain() {
  addDomainOpen.value = false;
  newDomainName.value = "";
}

function setStatusMessage(message: string, tone: "info" | "error" = "info") {
  domainActionTone.value = tone;
  domainActionStatus.value = message;
}

async function registerDomain() {
  const request = createRegisterDomainRequest();
  if (!request.domainName || !request.domainName.includes(".")) {
    setStatusMessage("Vui lòng nhập tên miền hợp lệ, ví dụ: thucphamthuytrang.site.", "error");
    return;
  }

  addDomainBusy.value = true;
  domainActionStatus.value = "";
  try {
    const registered = await domainSettingsClient.registerDomain(request);
    upsertRegisteredDomain(registered);
    addDomainOpen.value = false;
    newDomainName.value = "";
    setStatusMessage(`Đã đăng ký tên miền ${registered.domainName}. Hãy thêm bản ghi DNS bên dưới rồi nhấn Xác minh DNS.`);

    const registeredId = registered.id;
    await loadDomainStates();
    if (!domainStates.value.some((item) => item.domainId === registeredId)) {
      upsertRegisteredDomain(registered);
    }
  } catch (error) {
    setStatusMessage(error instanceof Error ? error.message : "Không thể đăng ký tên miền mới.", "error");
  } finally {
    addDomainBusy.value = false;
  }
}

async function runPrimaryDomainAction(domain: CustomDomainRow) {
  selectedCustomDomainId.value = domain.id;
  busyDomainId.value = domain.id;
  domainActionStatus.value = "";

  try {
    if (domain.primaryAction === "verify-dns") {
      const updated = await domainSettingsClient.retryDns(domain.id);
      replaceDomainState(updated);
      setStatusMessage(`Đã gửi yêu cầu xác minh DNS cho tên miền ${updated.domainName}.`);
      return;
    }

    if (domain.primaryAction === "request-ssl") {
      const updated = await domainSettingsClient.requestSsl(domain.id);
      replaceDomainState(updated);
      setStatusMessage(`Đã gửi yêu cầu cấp chứng chỉ SSL cho tên miền ${updated.domainName}.`);
      return;
    }

    const updated = await domainSettingsClient.refreshSslStatus(domain.id);
    replaceDomainState(updated);
    setStatusMessage(`Đã kiểm tra lại trạng thái hoạt động & SSL cho ${updated.domainName}.`);
  } catch (error) {
    setStatusMessage(
      error instanceof Error ? error.message : "Không thể thực hiện kiểm tra tên miền lúc này.",
      "error"
    );
  } finally {
    busyDomainId.value = "";
  }
}

async function copyText(key: string, text: string, feedbackMessage: string) {
  try {
    await navigator.clipboard.writeText(text);
    copiedKey.value = key;
    if (copyFeedbackTimer) {
      clearTimeout(copyFeedbackTimer);
    }
    copyFeedbackTimer = setTimeout(() => {
      if (copiedKey.value === key) {
        copiedKey.value = "";
      }
    }, 2000);
    setStatusMessage(feedbackMessage);
  } catch {
    setStatusMessage(`Vui lòng sao chép thủ công giá trị: ${text}`, "info");
  }
}

onMounted(loadDomainStates);

onBeforeUnmount(() => {
  if (copyFeedbackTimer) {
    clearTimeout(copyFeedbackTimer);
  }
});
</script>

<template>
  <section class="domain-settings-page" aria-labelledby="domain-settings-title">
    <WebsiteSubpageHeader current-label="Cài đặt Tên miền" />

    <!-- Khối 1: Tên miền phụ miễn phí mặc định -->
    <section class="subdomain-card" aria-labelledby="domain-settings-title">
      <div class="subdomain-card__head">
        <div>
          <span class="section-eyebrow">TÊN MIỀN PHỤ MIỄN PHÍ MẶC ĐỊNH</span>
          <h2 id="domain-settings-title">Địa chỉ truy cập sẵn sàng ngay cho phòng khám</h2>
          <p>Đi kèm chứng chỉ bảo mật HTTPS tự động, hoạt động ổn định ngay cả khi chưa gắn tên miền riêng.</p>
        </div>
        <span class="ssl-active-badge">
          <ShieldCheck :size="14" aria-hidden="true" />
          <span>Đang hoạt động · HTTPS</span>
        </span>
      </div>

      <div class="subdomain-bar">
        <div class="subdomain-address">
          <span class="subdomain-icon" aria-hidden="true">
            <Globe :size="18" />
          </span>
          <code class="mono-domain">{{ defaultSubdomainName }}</code>
        </div>

        <div class="subdomain-actions">
          <button
            type="button"
            class="action-outline-btn"
            :class="{ 'is-copied': copiedKey === 'default-subdomain' }"
            @click="
              copyText(
                'default-subdomain',
                `https://${defaultSubdomainName}`,
                `Đã sao chép địa chỉ https://${defaultSubdomainName} vào bộ nhớ tạm.`
              )
            "
          >
            <Check v-if="copiedKey === 'default-subdomain'" :size="14" aria-hidden="true" />
            <Copy v-else :size="14" aria-hidden="true" />
            <span>{{ copiedKey === "default-subdomain" ? "Đã sao chép" : "Sao chép" }}</span>
          </button>

          <a
            class="action-teal-btn"
            :href="publicWebsitePreviewUrl"
            target="_blank"
            rel="noopener noreferrer"
          >
            <ExternalLink :size="14" aria-hidden="true" />
            <span>Mở website</span>
          </a>
        </div>
      </div>
    </section>

    <!-- Khối 2: Tên miền riêng của phòng khám -->
    <section class="surface-card" aria-labelledby="custom-domain-title">
      <header class="custom-domain-header">
        <div>
          <h2 id="custom-domain-title">Tên miền riêng của phòng khám</h2>
          <p>Kết nối tên miền thương hiệu riêng (ví dụ: thucphamthuytrang.site) để tăng uy tín và nhận diện với bệnh nhân.</p>
        </div>
        <button
          v-if="customOnlyDomains.length > 0 && !addDomainOpen"
          type="button"
          class="primary-btn"
          :disabled="addDomainBusy"
          @click="openAddDomainForm"
        >
          <Plus :size="15" aria-hidden="true" />
          <span>Thêm tên miền</span>
        </button>
      </header>

      <form v-if="addDomainOpen" class="add-domain-form" @submit.prevent="registerDomain">
        <label for="custom-domain-input">
          <span>Tên miền riêng cần kết nối</span>
          <input
            id="custom-domain-input"
            v-model.trim="newDomainName"
            type="text"
            inputmode="url"
            autocomplete="off"
            placeholder="Ví dụ: thucphamthuytrang.site"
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

      <!-- Trạng thái trống khi chưa có tên miền riêng -->
      <div v-else-if="customOnlyDomains.length === 0" class="custom-empty-state">
        <div class="empty-halo" aria-hidden="true">
          <Globe :size="28" :stroke-width="1.8" />
        </div>
        <h3>Chưa kết nối tên miền riêng</h3>
        <p>
          Website phòng khám hiện đang hoạt động qua tên miền phụ <code>{{ defaultSubdomainName }}</code>.
          Bạn có thể gắn thêm tên miền riêng bất cứ lúc nào — hệ thống sẽ hướng dẫn bản ghi DNS và tự động cấp SSL miễn phí.
        </p>
        <button type="button" class="primary-btn" @click="openAddDomainForm">
          <Plus :size="15" aria-hidden="true" />
          <span>Kết nối tên miền đầu tiên</span>
        </button>
      </div>

      <!-- Danh sách tên miền riêng + Bảng DNS -->
      <template v-else>
        <!-- Desktop Table (> 768px) -->
        <div class="domain-table-wrap">
          <div class="domain-table" role="table" aria-label="Danh sách tên miền riêng">
            <div class="domain-table__header" role="row">
              <span role="columnheader">Tên miền</span>
              <span role="columnheader">Trạng thái</span>
              <span role="columnheader">Kiểm tra gần nhất</span>
              <span role="columnheader">Thao tác</span>
            </div>

            <div
              v-for="domain in customOnlyDomains"
              :key="domain.id"
              class="domain-table__row"
              :class="{ 'is-selected': activeCustomDomainState?.domainId === domain.id }"
              role="row"
              @click="selectedCustomDomainId = domain.id"
            >
              <div class="domain-cell" role="cell">
                <strong class="mono-text">{{ domain.domain }}</strong>
                <small>{{ domain.dnsSummary }}</small>
              </div>
              <div role="cell">
                <span class="state-pill" :data-state="domain.state">{{ domain.stateLabel }}</span>
              </div>
              <span role="cell" class="check-time">{{ domain.lastCheck }}</span>
              <div class="domain-actions" role="cell" @click.stop>
                <button
                  type="button"
                  class="domain-primary-action"
                  :data-action="domain.primaryAction"
                  :disabled="busyDomainId === domain.id"
                  @click="runPrimaryDomainAction(domain)"
                >
                  <CheckCircle2 v-if="domain.primaryAction === 'verify-dns'" :size="13" aria-hidden="true" />
                  <Lock v-else-if="domain.primaryAction === 'request-ssl'" :size="13" aria-hidden="true" />
                  <RefreshCw v-else :size="13" aria-hidden="true" />
                  <span>{{ busyDomainId === domain.id ? "Đang xử lý..." : domain.primaryActionLabel }}</span>
                </button>
              </div>
            </div>
          </div>
        </div>

        <!-- Mobile Cards (<= 768px) -->
        <div class="domain-mobile-cards" aria-label="Danh sách tên miền riêng">
          <article
            v-for="domain in customOnlyDomains"
            :key="`mobile-${domain.id}`"
            class="domain-mobile-card"
            :class="{ 'is-selected': activeCustomDomainState?.domainId === domain.id }"
            @click="selectedCustomDomainId = domain.id"
          >
            <div class="mobile-card-top">
              <div class="domain-cell">
                <strong class="mono-text">{{ domain.domain }}</strong>
                <small>{{ domain.dnsSummary }}</small>
              </div>
              <span class="state-pill" :data-state="domain.state">{{ domain.stateLabel }}</span>
            </div>
            <div class="mobile-card-meta">
              <span>Kiểm tra gần nhất</span>
              <strong class="check-time">{{ domain.lastCheck }}</strong>
            </div>
            <button
              type="button"
              class="domain-primary-action domain-primary-action--full"
              :data-action="domain.primaryAction"
              :disabled="busyDomainId === domain.id"
              @click.stop="runPrimaryDomainAction(domain)"
            >
              <CheckCircle2 v-if="domain.primaryAction === 'verify-dns'" :size="14" aria-hidden="true" />
              <Lock v-else-if="domain.primaryAction === 'request-ssl'" :size="14" aria-hidden="true" />
              <RefreshCw v-else :size="14" aria-hidden="true" />
              <span>{{ busyDomainId === domain.id ? "Đang xử lý..." : domain.primaryActionLabel }}</span>
            </button>
          </article>
        </div>

        <!-- Bảng bản ghi DNS cho tên miền riêng đang chọn -->
        <section v-if="activeCustomDomainState" class="dns-records-panel" aria-labelledby="dns-records-title">
          <header class="dns-panel-head">
            <div>
              <h3 id="dns-records-title">
                Bản ghi DNS cần cấu hình cho
                <code class="mono-inline">{{ activeCustomDomainState.domainName }}</code>
              </h3>
              <p>Hệ thống tự động kiểm tra đồng bộ DNS mỗi 5 phút sau khi bạn lưu bản ghi.</p>
            </div>
          </header>

          <ol class="dns-guide-steps">
            <li>Đăng nhập trang quản trị DNS tại nhà cung cấp tên miền của phòng khám (Mắt Bão, PA Việt Nam, Cloudflare...).</li>
            <li>Tạo các bản ghi DNS khớp chính xác theo cột <strong>Loại</strong>, <strong>Tên / Host</strong> và <strong>Giá trị đích</strong> bên dưới.</li>
            <li>Quay lại đây và nhấn <strong>Xác minh DNS</strong> (thời gian đồng bộ thông thường từ 5–30 phút).</li>
          </ol>

          <p v-if="dnsRecords.length === 0" class="dns-empty">
            Chưa có bản ghi DNS nào cần thêm cho tên miền này.
          </p>

          <template v-else>
            <!-- Desktop DNS Table (> 768px) -->
            <div class="dns-desktop-table">
              <div class="dns-table-head">
                <span>Loại</span>
                <span>Tên / Host</span>
                <span>Giá trị đích</span>
                <span>TTL</span>
              </div>

              <div v-for="record in dnsRecords" :key="record.key" class="dns-table-row">
                <div class="dns-type-cell">
                  <span class="dns-type-badge">{{ record.type }}</span>
                </div>

                <div class="dns-copyable-cell">
                  <code class="dns-code">{{ record.host }}</code>
                  <button
                    type="button"
                    class="inline-copy-btn"
                    :class="{ 'is-copied': copiedKey === `${record.key}-host` }"
                    :aria-label="`Sao chép tên host ${record.host}`"
                    @click="
                      copyText(
                        `${record.key}-host`,
                        record.host,
                        `Đã sao chép Tên / Host (${record.host}) vào bộ nhớ tạm.`
                      )
                    "
                  >
                    <Check v-if="copiedKey === `${record.key}-host`" :size="13" aria-hidden="true" />
                    <Copy v-else :size="13" aria-hidden="true" />
                    <span>{{ copiedKey === `${record.key}-host` ? "Đã sao chép" : "Sao chép" }}</span>
                  </button>
                </div>

                <div class="dns-copyable-cell">
                  <code class="dns-code dns-code--target">{{ record.value }}</code>
                  <button
                    type="button"
                    class="inline-copy-btn"
                    :class="{ 'is-copied': copiedKey === `${record.key}-value` }"
                    :aria-label="`Sao chép giá trị đích ${record.value}`"
                    @click="
                      copyText(
                        `${record.key}-value`,
                        record.value,
                        `Đã sao chép Giá trị đích (${record.type}) vào bộ nhớ tạm.`
                      )
                    "
                  >
                    <Check v-if="copiedKey === `${record.key}-value`" :size="13" aria-hidden="true" />
                    <Copy v-else :size="13" aria-hidden="true" />
                    <span>{{ copiedKey === `${record.key}-value` ? "Đã sao chép" : "Sao chép" }}</span>
                  </button>
                </div>

                <span class="dns-ttl">{{ record.ttl }}</span>
              </div>
            </div>

            <!-- Mobile DNS Cards (<= 768px) -->
            <div class="dns-mobile-cards">
              <article v-for="record in dnsRecords" :key="`mobile-${record.key}`" class="dns-mobile-card">
                <div class="dns-mobile-head">
                  <span class="dns-type-badge">{{ record.type }}</span>
                  <span class="dns-ttl">TTL: {{ record.ttl }}</span>
                </div>

                <div class="dns-mobile-field">
                  <span class="dns-mobile-label">Tên / Host</span>
                  <div class="dns-mobile-value-row">
                    <code class="dns-code">{{ record.host }}</code>
                    <button
                      type="button"
                      class="inline-copy-btn inline-copy-btn--touch"
                      :class="{ 'is-copied': copiedKey === `${record.key}-host` }"
                      @click="
                        copyText(
                          `${record.key}-host`,
                          record.host,
                          `Đã sao chép Tên / Host (${record.host}) vào bộ nhớ tạm.`
                        )
                      "
                    >
                      <Check v-if="copiedKey === `${record.key}-host`" :size="13" aria-hidden="true" />
                      <Copy v-else :size="13" aria-hidden="true" />
                      <span>{{ copiedKey === `${record.key}-host` ? "Đã sao chép" : "Sao chép" }}</span>
                    </button>
                  </div>
                </div>

                <div class="dns-mobile-field">
                  <span class="dns-mobile-label">Giá trị đích</span>
                  <div class="dns-mobile-value-row">
                    <code class="dns-code dns-code--target">{{ record.value }}</code>
                    <button
                      type="button"
                      class="inline-copy-btn inline-copy-btn--touch"
                      :class="{ 'is-copied': copiedKey === `${record.key}-value` }"
                      @click="
                        copyText(
                          `${record.key}-value`,
                          record.value,
                          `Đã sao chép Giá trị đích (${record.type}) vào bộ nhớ tạm.`
                        )
                      "
                    >
                      <Check v-if="copiedKey === `${record.key}-value`" :size="13" aria-hidden="true" />
                      <Copy v-else :size="13" aria-hidden="true" />
                      <span>{{ copiedKey === `${record.key}-value` ? "Đã sao chép" : "Sao chép" }}</span>
                    </button>
                  </div>
                </div>
              </article>
            </div>
          </template>
        </section>
      </template>

      <p
        v-if="domainActionStatus"
        class="domain-action-status"
        :class="{ 'domain-action-status--error': domainActionTone === 'error' }"
        role="status"
        aria-live="polite"
      >
        {{ domainActionStatus }}
      </p>
    </section>

    <!-- Khối 3: Quy trình xác minh DNS & cấp SSL (4 bước cân đối + 1 dải lưu ý) -->
    <section class="surface-card" aria-labelledby="dns-state-title">
      <div class="dns-state-intro">
        <h2 id="dns-state-title">Quy trình xác minh DNS &amp; cấp chứng chỉ SSL</h2>
        <p>4 bước tự động đưa tên miền riêng của phòng khám vào hoạt động an toàn với HTTPS.</p>
      </div>

      <div class="dns-state-grid">
        <article v-for="step in verifySteps" :key="step.key" class="dns-state-card" :data-tone="step.tone">
          <div class="step-top">
            <div class="step-icon" :data-tone="step.tone" aria-hidden="true">
              <component :is="step.icon" :size="17" />
            </div>
            <span class="step-order">{{ step.order }}</span>
          </div>
          <h3>{{ step.title }}</h3>
          <p>{{ step.description }}</p>
        </article>
      </div>

      <div class="dns-troubleshoot-strip" role="note">
        <AlertCircle :size="16" class="troubleshoot-icon" aria-hidden="true" />
        <p>
          <strong>Lưu ý khi gặp lỗi cấu hình DNS:</strong>
          Nếu trạng thái báo lỗi sau 30 phút, hãy kiểm tra xem có bản ghi A/CNAME cũ đang xung đột hay không, tắt chế độ Proxy tạm thời (nếu dùng Cloudflare) rồi nhấn <strong>Xác minh DNS</strong> lại.
        </p>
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

h2,
h3,
p {
  margin: 0;
}

h2 {
  color: #0f172a;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.35;
}

p {
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

/* Khối 1: Mint Card Tên miền phụ mặc định */
.subdomain-card {
  border: 1px solid #99f6e4;
  border-radius: 16px;
  background: #f0fdfa;
  box-shadow: 0 2px 8px rgba(13, 148, 136, 0.06);
  padding: 20px 22px;
  display: grid;
  gap: 16px;
}

.subdomain-card__head {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.section-eyebrow {
  display: inline-block;
  margin-bottom: 4px;
  color: #0f766e;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.ssl-active-badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border-radius: 999px;
  padding: 5px 12px;
  background: #ecfdf5;
  border: 1px solid #a7f3d0;
  color: #047857;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.subdomain-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #ccfbf1;
  border-radius: 12px;
  padding: 12px 14px;
  background: #ffffff;
}

.subdomain-address {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
}

.subdomain-icon {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: #ccfbf1;
  color: #0f766e;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.mono-domain {
  font-family: "JetBrains Mono", monospace;
  font-size: 15px;
  font-weight: 700;
  color: #0f172a;
  overflow-wrap: anywhere;
}

.subdomain-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.action-outline-btn,
.action-teal-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  text-decoration: none;
  cursor: pointer;
  transition: all 140ms ease;
}

.action-outline-btn {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.action-outline-btn:hover {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.action-outline-btn.is-copied {
  border-color: #10b981;
  background: #ecfdf5;
  color: #047857;
}

.action-teal-btn {
  border: 0;
  background: #0d9488;
  color: #ffffff;
}

.action-teal-btn:hover {
  background: #0f766e;
}

/* Card chung */
.surface-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 16px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
  padding: 22px 24px;
  display: grid;
  gap: 16px;
}

.custom-domain-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.custom-domain-header > div,
.dns-state-intro {
  display: grid;
  gap: 4px;
}

.primary-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease;
}

.primary-btn:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.secondary-btn {
  min-height: 40px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 14px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.add-domain-form {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 16px;
  background: #f8fafc;
}

.add-domain-form label {
  display: grid;
  gap: 6px;
}

.add-domain-form span {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.add-domain-form input {
  min-height: 42px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13.5px;
}

.add-domain-form input:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.add-domain-actions {
  display: flex;
  gap: 8px;
}

/* Empty state cho tên miền riêng */
.custom-empty-state {
  border: 1px dashed #cbd5e1;
  border-radius: 16px;
  padding: 32px 24px;
  background: #f8fafc;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.empty-halo {
  width: 60px;
  height: 60px;
  border-radius: 999px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0d9488;
  display: grid;
  place-items: center;
}

.custom-empty-state h3 {
  color: #0f172a;
  font-size: 16px;
  font-weight: 700;
}

.custom-empty-state p {
  max-width: 520px;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.6;
}

.custom-empty-state code {
  font-family: "JetBrains Mono", monospace;
  font-size: 12.5px;
  color: #0f766e;
  font-weight: 600;
}

/* Desktop Domain Table */
.domain-table-wrap {
  min-width: 0;
  overflow-x: auto;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
}

.domain-table__header,
.domain-table__row {
  min-width: 640px;
  display: grid;
  grid-template-columns: minmax(210px, 1.4fr) 160px 150px 175px;
  align-items: center;
  gap: 12px 16px;
  padding: 13px 16px;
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
  cursor: pointer;
  transition: background-color 130ms ease;
}

.domain-table__row:hover {
  background: #f8fafc;
}

.domain-table__row.is-selected {
  background: #f0fdfa;
}

.domain-table__row:last-child {
  border-bottom: 0;
}

.domain-cell {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.mono-text {
  font-family: "JetBrains Mono", monospace;
  font-size: 13px;
  font-weight: 700;
  color: #0f172a;
  overflow-wrap: anywhere;
}

.domain-cell small {
  font-size: 12px;
  color: #64748b;
}

.check-time {
  font-size: 12.5px;
  color: #475569;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.state-pill {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 4px 10px;
  font-size: 11.5px;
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
  justify-content: flex-end;
}

.domain-primary-action {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: all 140ms ease;
}

.domain-primary-action[data-action="verify-dns"],
.domain-primary-action[data-action="request-ssl"] {
  border-color: #0d9488;
  background: #0d9488;
  color: #ffffff;
}

.domain-primary-action[data-action="verify-dns"]:hover:not(:disabled),
.domain-primary-action[data-action="request-ssl"]:hover:not(:disabled) {
  background: #0f766e;
  border-color: #0f766e;
}

.domain-primary-action[data-action="check-ssl"]:hover:not(:disabled),
.domain-primary-action[data-action="recheck"]:hover:not(:disabled) {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.domain-mobile-cards {
  display: none;
}

/* Bảng bản ghi DNS */
.dns-records-panel {
  min-width: 0;
  display: grid;
  gap: 14px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 18px;
  background: #f8fafc;
}

.dns-panel-head h3 {
  font-size: 14.5px;
  font-weight: 700;
  color: #0f172a;
}

.mono-inline {
  font-family: "JetBrains Mono", monospace;
  color: #0f766e;
  font-size: 13.5px;
}

.dns-guide-steps {
  margin: 0;
  padding: 12px 16px 12px 32px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  background: #ffffff;
  display: grid;
  gap: 6px;
  color: #334155;
  font-size: 12.5px;
  line-height: 19px;
}

.dns-empty {
  color: #64748b;
  font-size: 13px;
}

.dns-desktop-table {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  background: #ffffff;
  overflow-x: auto;
}

.dns-table-head,
.dns-table-row {
  display: grid;
  grid-template-columns: 80px minmax(170px, 0.9fr) minmax(240px, 1.5fr) 90px;
  align-items: center;
  gap: 12px 16px;
  padding: 11px 14px;
}

.dns-table-head {
  background: #f8fafc;
  border-bottom: 1px solid #e2e8f0;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.dns-table-row {
  border-bottom: 1px solid #f1f5f9;
}

.dns-table-row:last-child {
  border-bottom: 0;
}

.dns-type-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 3px 9px;
  border-radius: 6px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
  font-family: "JetBrains Mono", monospace;
  font-size: 11.5px;
  font-weight: 700;
}

.dns-copyable-cell {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.dns-code {
  min-width: 0;
  flex: 1;
  font-family: "JetBrains Mono", monospace;
  font-size: 12px;
  color: #0f172a;
  font-weight: 600;
  overflow-wrap: anywhere;
  word-break: break-word;
}

.dns-code--target {
  color: #0f766e;
}

.inline-copy-btn {
  flex-shrink: 0;
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #cbd5e1;
  border-radius: 7px;
  padding: 0 9px;
  background: #ffffff;
  color: #475569;
  font: inherit;
  font-size: 11.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: all 140ms ease;
}

.inline-copy-btn:hover {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.inline-copy-btn.is-copied {
  border-color: #10b981;
  background: #ecfdf5;
  color: #047857;
}

.dns-ttl {
  color: #64748b;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.dns-mobile-cards {
  display: none;
}

.domain-action-status {
  border: 1px solid #99f6e4;
  border-radius: 10px;
  padding: 11px 14px;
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

/* Khối 3: 4 bước quy trình + 1 dải lưu ý */
.dns-state-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
}

.dns-state-card {
  display: grid;
  align-content: start;
  gap: 8px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 15px;
  background: #f8fafc;
}

.step-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.step-order {
  font-size: 11px;
  font-weight: 700;
  color: #64748b;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.step-icon {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 10px;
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

.dns-state-card h3 {
  font-size: 13.5px;
  font-weight: 700;
  color: #0f172a;
}

.dns-state-card p {
  font-size: 12.5px;
  line-height: 18px;
}

.dns-troubleshoot-strip {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  border: 1px solid #fde68a;
  border-radius: 12px;
  padding: 12px 14px;
  background: #fffbeb;
}

.troubleshoot-icon {
  color: #d97706;
  flex-shrink: 0;
  margin-top: 2px;
}

.dns-troubleshoot-strip p {
  color: #92400e;
  font-size: 12.5px;
  line-height: 19px;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

@media (max-width: 1080px) {
  .dns-state-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 768px) {
  .subdomain-card,
  .surface-card {
    padding: 16px;
  }

  .subdomain-actions {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .action-outline-btn,
  .action-teal-btn,
  .primary-btn,
  .secondary-btn {
    min-height: 44px;
  }

  .add-domain-form {
    grid-template-columns: minmax(0, 1fr);
  }

  .add-domain-actions {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  /* Ẩn bảng desktop, hiện thẻ dọc mobile */
  .domain-table-wrap,
  .dns-desktop-table {
    display: none;
  }

  .domain-mobile-cards {
    display: grid;
    gap: 12px;
  }

  .domain-mobile-card {
    border: 1px solid #e2e8f0;
    border-radius: 14px;
    padding: 14px;
    background: #ffffff;
    display: grid;
    gap: 12px;
  }

  .domain-mobile-card.is-selected {
    border-color: #99f6e4;
    background: #f0fdfa;
  }

  .mobile-card-top {
    display: flex;
    flex-wrap: wrap;
    align-items: flex-start;
    justify-content: space-between;
    gap: 8px;
  }

  .mobile-card-meta {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
    padding-top: 8px;
    border-top: 1px solid #f1f5f9;
    font-size: 12px;
    color: #64748b;
  }

  .domain-primary-action--full {
    width: 100%;
    min-height: 44px;
  }

  .dns-mobile-cards {
    display: grid;
    gap: 10px;
  }

  .dns-mobile-card {
    border: 1px solid #e2e8f0;
    border-radius: 12px;
    padding: 12px;
    background: #ffffff;
    display: grid;
    gap: 10px;
  }

  .dns-mobile-head {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
  }

  .dns-mobile-field {
    display: grid;
    gap: 4px;
  }

  .dns-mobile-label {
    color: #64748b;
    font-size: 11px;
    font-weight: 700;
    text-transform: uppercase;
  }

  .dns-mobile-value-row {
    display: grid;
    grid-template-columns: minmax(0, 1fr) auto;
    align-items: center;
    gap: 8px;
    border: 1px solid #f1f5f9;
    border-radius: 8px;
    padding: 8px 10px;
    background: #f8fafc;
  }

  .inline-copy-btn--touch {
    min-height: 36px;
    padding: 0 10px;
  }
}

@media (max-width: 640px) {
  .dns-state-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
