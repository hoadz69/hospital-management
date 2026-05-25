<script setup lang="ts">
import { createClinicOperationsApiClient } from "@clinic-saas/api-client";
import type { PatientMessageThread } from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import {
  appendPatientMessageToThread,
  createPatientMessageAttachmentDraft,
  createPatientMessageComposeAttachmentDraft,
  createPatientMessageConversationDraft,
  createPatientMessageNotificationOptionsDraft,
  markPatientMessageThreadRead,
  type PatientMessageAttachmentDraft,
  type PatientMessageComposeAttachmentDraft,
  type PatientMessageConversation,
  type PatientMessageNotificationOptionsDraft,
  patientMessageConversations,
  patientMessageSafetyNote
} from "../components/patientMessagesModel";
import { patientDashboardPrescriptionTarget } from "../components/patientDashboardModel";
import {
  bookingRoutePath,
  buildClinicAdminLogoutRedirect,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router";
import { logoutClinicAdminSession, readClinicAdminSession } from "../services/clinicAdminSession";

type PatientMessageActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const selectedThreadId = ref<string>(patientMessageConversations[0]?.id ?? "");
const draftMessage = ref("");
const messageStatus = ref("");
const conversations = ref(createPatientMessageConversationDraft(patientMessageConversations));
const attachmentDraft = ref<PatientMessageAttachmentDraft | null>(null);
const composeAttachmentDraft = ref<PatientMessageComposeAttachmentDraft | null>(null);
const notificationOptionsDraft = ref<PatientMessageNotificationOptionsDraft | null>(null);
const messageActionDraft = ref<PatientMessageActionDraft | null>(null);
const messageSource = ref<"api" | "local">("local");
const router = useRouter();

const selectedThread = computed(
  () => conversations.value.find((thread) => thread.id === selectedThreadId.value) ?? conversations.value[0]
);
const messageSourceLabel = computed(() => messageSource.value === "api" ? "API" : "local");

onMounted(() => {
  void loadPatientMessages();
});

async function loadPatientMessages() {
  const context = createPatientMessageApiContext();
  if (!context) {
    messageSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listPatientMessageThreads(context.patientId, 50);
    conversations.value = response.items.map(mapPatientMessageThread);
    selectedThreadId.value = conversations.value[0]?.id ?? "";
    messageSource.value = "api";
    messageStatus.value = "Da tai hoi thoai tu Patient messages API.";
  } catch {
    conversations.value = createPatientMessageConversationDraft(patientMessageConversations);
    selectedThreadId.value = conversations.value[0]?.id ?? "";
    messageSource.value = "local";
    messageStatus.value = "Chua tai duoc Patient messages API; dang dung snapshot local.";
  }
}

function createPatientMessageApiContext() {
  const session = readClinicAdminSession();
  const baseUrl = import.meta.env.VITE_API_BASE_URL ?? "";
  const tenantId = session?.tenantId ?? import.meta.env.VITE_PUBLIC_TENANT_ID ?? import.meta.env.VITE_CLINIC_TENANT_ID ?? "";
  const patientId = import.meta.env.VITE_PATIENT_PORTAL_PATIENT_ID ?? "";

  if (!baseUrl || !tenantId || !patientId) {
    return null;
  }

  return {
    patientId,
    client: createClinicOperationsApiClient({
      baseUrl,
      tenantId,
      headers: () => ({
        "X-Clinic-Role": "clinic.admin",
        Authorization: session ? `${session.tokenType} ${session.accessToken}` : undefined
      })
    })
  };
}

function mapPatientMessageThread(item: PatientMessageThread): PatientMessageConversation {
  return {
    id: item.id,
    doctorName: item.doctorName,
    specialty: item.specialty,
    lastMessage: item.lastMessage,
    timestamp: formatMessageTimestamp(item.lastMessageAtUtc),
    unreadCount: item.unreadCount,
    messages: item.messages.map((message) => ({
      id: message.id,
      sender: message.sender,
      body: message.body,
      timestamp: formatMessageTimestamp(message.sentAtUtc),
      attachment: message.attachmentName ?? undefined
    }))
  };
}

function formatMessageTimestamp(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    hour: "2-digit",
    minute: "2-digit"
  }).format(date);
}

async function selectThread(threadId: string) {
  selectedThreadId.value = threadId;
  messageStatus.value = "";
  attachmentDraft.value = null;
  composeAttachmentDraft.value = null;
  notificationOptionsDraft.value = null;
  const context = createPatientMessageApiContext();
  if (messageSource.value === "api" && context) {
    try {
      const detail = mapPatientMessageThread(await context.client.getPatientMessageThread(context.patientId, threadId));
      conversations.value = conversations.value.map((item) => item.id === detail.id ? detail : item);
      messageActionDraft.value = {
        label: "API message thread",
        title: detail.doctorName,
        detail: `${detail.specialty} · ${detail.timestamp}.`,
        backendScope: "Thread detail lay tu Customer messages read-model; send/read-receipt/realtime van la slice sau."
      };
      return;
    } catch {
      messageStatus.value = "Chua tai duoc chi tiet hoi thoai qua API; dang giu snapshot hien tai.";
    }
  }

  const thread = conversations.value.find((item) => item.id === threadId);
  messageActionDraft.value = thread
    ? {
        label: messageSource.value === "api" ? "API message thread snapshot" : "Local message thread",
        title: thread.doctorName,
        detail: `${thread.specialty} · ${thread.timestamp}.`,
        backendScope: messageSource.value === "api"
          ? "List lay tu Customer messages read-model; send/read-receipt/realtime van la slice sau."
          : "Customer messages API can patient id runtime de thay snapshot local."
      }
    : null;
}

async function sendLocalMessage() {
  const currentThread = selectedThread.value;
  if (!currentThread) {
    return;
  }

  const trimmedMessage = draftMessage.value.trim();
  if (!trimmedMessage) {
    messageActionDraft.value = {
      label: "Local message validation",
      title: currentThread.doctorName,
      detail: "Noi dung tin nhan dang rong.",
      backendScope: "Notification-service validation va delivery API van la backend slice sau."
    };
    messageStatus.value = "Nhap noi dung tin nhan truoc khi gui.";
    return;
  }

  const context = createPatientMessageApiContext();
  if (messageSource.value === "api" && context) {
    try {
      const updated = mapPatientMessageThread(await context.client.sendPatientMessage(
        context.patientId,
        currentThread.id,
        {
          body: trimmedMessage,
          auditReason: "Patient portal sent message"
        }
      ));
      conversations.value = conversations.value.map((thread) => thread.id === updated.id ? updated : thread);
      draftMessage.value = "";
      messageActionDraft.value = {
        label: "API message sent",
        title: updated.doctorName,
        detail: trimmedMessage,
        backendScope: "Customer messages endpoint da ghi provider-free read-model/audit; realtime delivery va attachment provider van la slice sau."
      };
      messageStatus.value = `Da gui tin nhan qua API cho ${updated.doctorName}.`;
      return;
    } catch {
      messageStatus.value = "Chua gui duoc tin nhan qua API; dang giu local fallback.";
    }
  }

  const nextConversations = appendPatientMessageToThread(conversations.value, currentThread.id, draftMessage.value);
  if (nextConversations === conversations.value) {
    messageActionDraft.value = {
      label: "Local message validation",
      title: currentThread.doctorName,
      detail: "Noi dung tin nhan dang rong.",
      backendScope: "Notification-service validation va delivery API van la backend slice sau."
    };
    messageStatus.value = "Nhap noi dung tin nhan truoc khi gui.";
    return;
  }

  conversations.value = nextConversations;
  messageActionDraft.value = {
    label: "Local message draft",
    title: currentThread.doctorName,
    detail: draftMessage.value.trim(),
    backendScope: "Notification-service send API, realtime delivery va audit persistence van la backend slice sau."
  };
  draftMessage.value = "";
  messageStatus.value =
    `Da them tin nhan vao hoi thoai hien tai; notification-service/realtime delivery van la backend slice sau.`;
}

async function markSelectedThreadRead() {
  const currentThread = selectedThread.value;
  if (!currentThread) {
    return;
  }

  const context = createPatientMessageApiContext();
  if (messageSource.value === "api" && context) {
    try {
      const updated = mapPatientMessageThread(await context.client.markPatientMessageThreadRead(
        context.patientId,
        currentThread.id,
        { auditReason: "Patient portal marked message thread as read" }
      ));
      conversations.value = conversations.value.map((thread) => thread.id === updated.id ? updated : thread);
      messageActionDraft.value = {
        label: "API message read receipt",
        title: updated.doctorName,
        detail: `${currentThread.unreadCount} unread da clear qua messages read API.`,
        backendScope: "Read receipt da ghi qua Customer messages endpoint; realtime sync va notification fan-out van la slice sau."
      };
      messageStatus.value = `Da dong bo trang thai da doc qua API cho ${updated.doctorName}.`;
      return;
    } catch {
      messageStatus.value = "Chua dong bo duoc read receipt qua API; dang cap nhat local fallback.";
    }
  }

  conversations.value = markPatientMessageThreadRead(conversations.value, currentThread.id);
  messageActionDraft.value = {
    label: messageSource.value === "api" ? "Local read receipt fallback" : "Local read receipt",
    title: currentThread.doctorName,
    detail: `${currentThread.unreadCount} unread da clear trong draft UI.`,
    backendScope: "Messages read API can runtime patient id/API env de ghi read receipt that."
  };
  messageStatus.value =
    "Da danh dau hoi thoai hien tai la da doc trong UI fallback; API read receipt can runtime env de dong bo.";
}

function openLocalAttachment(messageId: string) {
  const draft = createPatientMessageAttachmentDraft(selectedThread.value, messageId);
  if (!draft) {
    return;
  }

  attachmentDraft.value = draft;
  messageActionDraft.value = {
    label: "Local attachment preview",
    title: draft.fileName,
    detail: `${draft.doctorName} · ${draft.openedAt}.`,
    backendScope: "Attachment download provider, virus scan va audit persistence van la backend/provider slice sau."
  };
  messageStatus.value =
    `Da mo preview dinh kem local ${draft.fileName}; attachment download/audit van la backend slice sau.`;
}

function openComposeAttachmentDraft() {
  const draft = createPatientMessageComposeAttachmentDraft(selectedThread.value, patientMessageSafetyNote);
  if (!draft) {
    return;
  }

  composeAttachmentDraft.value = draft;
  messageActionDraft.value = {
    label: "Local compose attachment",
    title: draft.doctorName,
    detail: `${draft.acceptedTypes.join(" / ")} · toi da ${draft.maxSizeLabel}.`,
    backendScope: "Upload/download provider, attachment persistence va scan pipeline van la backend/provider slice sau."
  };
  messageStatus.value =
    `Da mo draft dinh kem local cho ${draft.doctorName}; upload/download provider van la backend slice sau.`;
}

function openNotificationOptions() {
  const draft = createPatientMessageNotificationOptionsDraft(selectedThread.value, patientMessageSafetyNote);
  if (!draft) {
    return;
  }

  notificationOptionsDraft.value = draft;
  messageActionDraft.value = {
    label: "Local notification options",
    title: draft.doctorName,
    detail: `${draft.channels.join(" + ")} · ${draft.digestMode}.`,
    backendScope: "Notification preference API, provider delivery va realtime sync van la backend/provider slice sau."
  };
  messageStatus.value =
    `Da mo tuy chon thong bao local cho ${draft.doctorName}; notification-service delivery van la backend slice sau.`;
}

function recordMobilePending(message: string) {
  messageActionDraft.value = {
    label: "Local mobile refresh",
    title: "Patient messages mobile",
    detail: message,
    backendScope: "Notification-service API, realtime channel va offline cache van la backend/provider slice sau."
  };
  messageStatus.value = message;
}

function logoutFromPatientPortal() {
  const session = readClinicAdminSession();
  logoutClinicAdminSession();
  void router.push(buildClinicAdminLogoutRedirect(session?.tenantId));
}
</script>

<template>
  <main class="patient-messages-page">
    <header class="patient-topbar">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <nav class="patient-nav" aria-label="Patient portal">
        <RouterLink :to="patientDashboardRoutePath">Tong quan</RouterLink>
        <RouterLink :to="patientAppointmentsRoutePath">Lich hen</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath">Ket qua XN</RouterLink>
        <RouterLink :to="patientDashboardPrescriptionTarget">Don thuoc</RouterLink>
        <RouterLink :to="patientMessagesRoutePath" aria-current="page">Tin nhan</RouterLink>
      </nav>

      <div class="patient-session-actions">
        <RouterLink :to="bookingRoutePath" class="booking-link">Dat lich</RouterLink>
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">Dang xuat</button>
      </div>
    </header>

    <PatientMobileShell active-tab="messages" @pending="recordMobilePending" />

    <section class="messages-shell" aria-labelledby="patient-messages-title">
      <div class="messages-heading">
        <div>
          <p>Patient Portal</p>
          <h1 id="patient-messages-title">Tin nhan voi bac si</h1>
          <span>{{ patientMessageSafetyNote }} · Nguon {{ messageSourceLabel }}</span>
        </div>
        <button type="button" @click="openNotificationOptions">Tuy chon thong bao</button>
      </div>

      <section class="messages-layout">
        <aside class="conversation-list" aria-label="Danh sach hoi thoai">
          <button
            v-for="thread in conversations"
            :key="thread.id"
            type="button"
            class="conversation-row"
            :class="{ active: selectedThread?.id === thread.id }"
            @click="selectThread(thread.id)"
          >
            <span class="conversation-title">
              <strong>{{ thread.doctorName }}</strong>
              <mark v-if="thread.unreadCount">{{ thread.unreadCount }}</mark>
            </span>
            <span>{{ thread.specialty }}</span>
            <small>{{ thread.lastMessage }}</small>
            <em>{{ thread.timestamp }}</em>
          </button>
        </aside>

        <article v-if="selectedThread" class="chat-panel" aria-label="Noi dung hoi thoai">
          <div class="chat-heading">
            <div>
              <p>Dang trao doi</p>
              <h2>{{ selectedThread.doctorName }}</h2>
              <span>{{ selectedThread.specialty }}</span>
            </div>
            <button type="button" :disabled="selectedThread.unreadCount === 0" @click="markSelectedThreadRead">
              Danh dau da doc
            </button>
          </div>

          <div class="message-list">
            <section
              v-for="message in selectedThread.messages"
              :key="message.id"
              class="message-bubble"
              :class="`from-${message.sender}`"
            >
              <p>{{ message.body }}</p>
              <a v-if="message.attachment" href="#" @click.prevent="openLocalAttachment(message.id)">
                {{ message.attachment }}
              </a>
              <span>{{ message.timestamp }}</span>
            </section>
          </div>

          <section
            v-if="attachmentDraft && attachmentDraft.threadId === selectedThread.id"
            class="message-draft-panel"
            aria-label="Attachment preview local"
          >
            <p>Attachment preview local</p>
            <strong>{{ attachmentDraft.fileName }}</strong>
            <span>{{ attachmentDraft.doctorName }} · {{ attachmentDraft.openedAt }}</span>
          </section>

          <section
            v-if="composeAttachmentDraft && composeAttachmentDraft.threadId === selectedThread.id"
            class="message-draft-panel"
            aria-label="Draft dinh kem local"
          >
            <p>Draft dinh kem local</p>
            <strong>{{ composeAttachmentDraft.doctorName }}</strong>
            <span>
              {{ composeAttachmentDraft.acceptedTypes.join(" / ") }} · toi da {{ composeAttachmentDraft.maxSizeLabel }}
            </span>
          </section>

          <section
            v-if="notificationOptionsDraft && notificationOptionsDraft.threadId === selectedThread.id"
            class="message-draft-panel"
            aria-label="Tuy chon thong bao local"
          >
            <p>Tuy chon thong bao local</p>
            <strong>{{ notificationOptionsDraft.doctorName }}</strong>
            <span>{{ notificationOptionsDraft.channels.join(" + ") }} · {{ notificationOptionsDraft.digestMode }}</span>
          </section>

          <form class="composer" @submit.prevent="sendLocalMessage">
            <label for="patient-message-draft">Noi dung tin nhan</label>
            <textarea
              id="patient-message-draft"
              v-model="draftMessage"
              rows="3"
              placeholder="Nhap tin nhan cho phong kham"
            ></textarea>
            <div class="composer-actions">
              <button type="button" @click="openComposeAttachmentDraft">Dinh kem</button>
              <button type="submit">Gui</button>
            </div>
          </form>
        </article>
      </section>

      <p v-if="messageStatus" class="message-status" role="status" aria-live="polite">{{ messageStatus }}</p>

      <section v-if="messageActionDraft" class="message-action-draft-card" aria-labelledby="message-action-draft-title">
        <p>{{ messageActionDraft.label }}</p>
        <h2 id="message-action-draft-title">{{ messageActionDraft.title }}</h2>
        <span>{{ messageActionDraft.detail }}</span>
        <small>{{ messageActionDraft.backendScope }}</small>
      </section>
    </section>
  </main>
</template>

<style scoped>
.patient-messages-page {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.patient-topbar,
.messages-shell,
.messages-heading,
.messages-layout,
.conversation-list,
.conversation-row,
.chat-panel,
.chat-heading,
.message-list,
.composer {
  display: grid;
}

.patient-topbar {
  position: sticky;
  top: 0;
  z-index: 10;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-5);
  border-bottom: 1px solid var(--color-border-subtle);
  background: color-mix(in srgb, var(--color-surface-elevated) 94%, transparent);
  padding: var(--space-4) clamp(20px, 5vw, 56px);
}

.brand-mark,
.patient-nav a,
.booking-link,
.message-bubble a {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: var(--space-3);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
}

.brand-mark span {
  width: 36px;
  height: 36px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
}

.patient-nav {
  display: flex;
  min-width: 0;
  justify-content: center;
  gap: var(--space-2);
  overflow-x: auto;
}

.patient-nav a,
.patient-nav button,
.booking-link,
.session-logout,
.messages-heading button,
.conversation-row,
.chat-heading button,
.composer-actions button {
  box-sizing: border-box;
  min-height: 40px;
  border-radius: var(--radius-pill);
  font: inherit;
  font-weight: 850;
}

.patient-nav a,
.patient-nav button {
  border: 0;
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  padding: 0 var(--space-3);
  white-space: nowrap;
}

.patient-nav a {
  display: inline-flex;
  align-items: center;
}

.patient-nav a[aria-current="page"] {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.booking-link,
.composer-actions button[type="submit"] {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  padding: 0 var(--space-4);
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.session-logout {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  cursor: pointer;
  padding: 0 var(--space-3);
}

.messages-shell {
  width: min(1180px, calc(100% - 40px));
  margin: 0 auto;
  gap: var(--space-5);
  padding: clamp(28px, 5vw, 56px) 0;
}

.messages-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: var(--space-5);
}

.messages-heading p,
.messages-heading h1,
.messages-heading span,
.chat-heading p,
.chat-heading h2,
.chat-heading span,
.message-bubble p,
.message-bubble span,
.message-status {
  margin: 0;
}

.messages-heading p,
.chat-heading p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.messages-heading h1 {
  margin: var(--space-2) 0;
  font-size: clamp(32px, 5vw, 48px);
  line-height: 1.05;
}

.messages-heading span,
.conversation-row span,
.conversation-row small,
.conversation-row em,
.chat-heading span,
.message-bubble span,
.message-status {
  color: var(--color-text-secondary);
}

.messages-heading button,
.conversation-row,
.chat-heading button,
.composer-actions button {
  border: 1px solid var(--color-border-subtle);
  cursor: pointer;
}

.messages-heading button,
.chat-heading button,
.composer-actions button[type="button"] {
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  padding: 0 var(--space-4);
}

.messages-layout {
  grid-template-columns: minmax(280px, 360px) minmax(0, 1fr);
  gap: var(--space-5);
  align-items: start;
}

.conversation-list,
.chat-panel,
.message-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
}

.conversation-list {
  gap: var(--space-3);
  padding: var(--space-3);
}

.conversation-row {
  justify-items: stretch;
  gap: var(--space-2);
  border-radius: var(--radius-card);
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  padding: var(--space-4);
  text-align: left;
}

.conversation-row.active {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.conversation-title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.conversation-title mark {
  min-width: 24px;
  border-radius: var(--radius-pill);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 12px;
  font-weight: 950;
  padding: var(--space-1) var(--space-2);
  text-align: center;
}

.conversation-row em {
  font-style: normal;
  font-weight: 850;
}

.chat-panel {
  gap: var(--space-5);
  padding: clamp(18px, 3vw, 28px);
}

.chat-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  gap: var(--space-4);
  align-items: start;
}

.chat-heading h2 {
  margin: var(--space-2) 0;
  font-size: 28px;
  line-height: 34px;
}

.message-list {
  gap: var(--space-3);
}

.message-bubble {
  max-width: min(78%, 520px);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4);
}

.message-bubble p {
  line-height: 24px;
}

.message-bubble a {
  display: inline-flex;
  width: max-content;
  max-width: 100%;
  margin-top: var(--space-3);
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  font-weight: 850;
  padding: var(--space-2) var(--space-3);
}

.message-bubble span {
  display: block;
  margin-top: var(--space-2);
  font-size: 13px;
}

.message-draft-panel {
  display: grid;
  gap: var(--space-1);
  width: min(100%, 420px);
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 22%, var(--color-border-subtle));
  border-radius: var(--radius-card);
  background: color-mix(in srgb, var(--color-brand-primary) 7%, var(--color-surface-elevated));
  padding: var(--space-4);
}

.message-draft-panel p,
.message-draft-panel strong,
.message-draft-panel span {
  margin: 0;
}

.message-draft-panel p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.message-draft-panel span {
  color: var(--color-text-secondary);
}

.from-doctor {
  justify-self: start;
  background: var(--color-surface-muted);
}

.from-patient {
  justify-self: end;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
}

.composer {
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-4);
}

.composer label {
  font-weight: 900;
}

.composer textarea {
  box-sizing: border-box;
  width: 100%;
  resize: vertical;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  line-height: 24px;
  padding: var(--space-3);
}

.composer-actions {
  display: flex;
  justify-content: flex-end;
  gap: var(--space-3);
}

.message-status {
  padding: var(--space-3) var(--space-4);
}

.message-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.message-action-draft-card p,
.message-action-draft-card h2,
.message-action-draft-card span,
.message-action-draft-card small {
  margin: 0;
}

.message-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.message-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.message-action-draft-card span,
.message-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.patient-nav a:hover,
.patient-nav button:hover,
.session-logout:hover,
.messages-heading button:hover,
.conversation-row:hover,
.chat-heading button:hover,
.composer-actions button:hover,
.message-bubble a:hover {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.brand-mark:focus-visible,
.patient-nav a:focus-visible,
.patient-nav button:focus-visible,
.booking-link:focus-visible,
.session-logout:focus-visible,
.messages-heading button:focus-visible,
.conversation-row:focus-visible,
.chat-heading button:focus-visible,
.composer textarea:focus-visible,
.composer-actions button:focus-visible,
.message-bubble a:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 980px) {
  .patient-topbar,
  .messages-heading,
  .messages-layout,
  .chat-heading {
    grid-template-columns: 1fr;
  }

  .patient-topbar {
    justify-items: start;
  }

  .patient-nav {
    width: 100%;
    justify-content: flex-start;
  }

  .patient-session-actions {
    width: 100%;
    justify-content: flex-start;
  }

  .message-bubble {
    max-width: 100%;
  }
}

@media (max-width: 620px) {
  .messages-shell {
    width: min(100% - 28px, 1180px);
  }

  .patient-topbar {
    padding: var(--space-3) 14px;
  }

  .booking-link,
  .session-logout,
  .messages-heading button,
  .chat-heading button,
  .composer-actions,
  .composer-actions button {
    width: 100%;
  }

  .patient-session-actions {
    flex-direction: column;
    align-items: stretch;
  }

  .composer-actions {
    flex-direction: column;
  }
}
</style>
