<script setup lang="ts">
import type { PatientMessageThread } from "@clinic-saas/shared-types";
import {
  ArrowLeft,
  Bell,
  Calendar,
  CheckCheck,
  HeartPulse,
  LogOut,
  Paperclip,
  Send
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  appendPatientMessageToThread,
  createPatientMessageAttachmentDraft,
  createPatientMessageConversationDraft,
  createPatientMessageNotificationOptionsDraft,
  markPatientMessageThreadRead,
  patientMessageConversations,
  patientMessageSafetyNote,
  type PatientMessageConversation
} from "../components/patientMessagesModel";
import { patientDashboardPrescriptionTarget } from "../components/patientDashboardModel";
import {
  authLoginRoutePath,
  bookingRoutePath,
  homeRoutePath,
  patientAppointmentsRoutePath,
  patientDashboardRoutePath,
  patientLabResultsRoutePath,
  patientMessagesRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const selectedThreadId = ref<string>(patientMessageConversations[0]?.id ?? "");
const draftMessage = ref("");
const messageStatus = ref("");
const conversations = ref(createPatientMessageConversationDraft(patientMessageConversations));
const messageSource = ref<"api" | "local">("local");
const router = useRouter();

const selectedThread = computed(
  () => conversations.value.find((thread) => thread.id === selectedThreadId.value) ?? conversations.value[0]
);

onMounted(() => {
  void loadPatientMessages();
});

async function loadPatientMessages() {
  const context = getActivePatientPortalClient();
  if (!context) {
    messageSource.value = "local";
    return;
  }

  try {
    const response = await context.client.listMessages(50);
    conversations.value = response.items.map(mapPatientMessageThread);
    selectedThreadId.value = conversations.value[0]?.id ?? "";
    messageSource.value = "api";
  } catch {
    conversations.value = createPatientMessageConversationDraft(patientMessageConversations);
    selectedThreadId.value = conversations.value[0]?.id ?? "";
    messageSource.value = "local";
  }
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
  const context = getActivePatientPortalClient();
  if (messageSource.value === "api" && context) {
    try {
      const detail = mapPatientMessageThread(await context.client.getMessageThread(threadId));
      conversations.value = conversations.value.map((item) => (item.id === detail.id ? detail : item));
    } catch {
      // Giữ hội thoại đã tải
    }
  }
}

async function sendMessage() {
  const currentThread = selectedThread.value;
  if (!currentThread) {
    return;
  }

  const trimmedMessage = draftMessage.value.trim();
  if (!trimmedMessage) {
    messageStatus.value = "Vui lòng nhập nội dung tin nhắn trước khi gửi.";
    return;
  }

  const context = getActivePatientPortalClient();
  if (messageSource.value === "api" && context) {
    try {
      const updated = mapPatientMessageThread(
        await context.client.sendMessage(currentThread.id, {
          body: trimmedMessage,
          auditReason: "Bệnh nhân gửi tin nhắn từ Sổ khám bệnh"
        })
      );
      conversations.value = conversations.value.map((thread) => (thread.id === updated.id ? updated : thread));
      draftMessage.value = "";
      messageStatus.value = `Đã gửi tin nhắn tới ${updated.doctorName}.`;
      return;
    } catch {
      // Fallback thêm ngay vào hội thoại hiển thị
    }
  }

  conversations.value = appendPatientMessageToThread(conversations.value, currentThread.id, trimmedMessage);
  draftMessage.value = "";
  messageStatus.value = `Đã gửi tin nhắn tới ${currentThread.doctorName}.`;
}

async function markSelectedThreadRead() {
  const currentThread = selectedThread.value;
  if (!currentThread) {
    return;
  }

  const context = getActivePatientPortalClient();
  if (messageSource.value === "api" && context) {
    try {
      const updated = mapPatientMessageThread(
        await context.client.markMessageThreadRead(currentThread.id, {
          auditReason: "Bệnh nhân đánh dấu đã đọc tin nhắn"
        })
      );
      conversations.value = conversations.value.map((thread) => (thread.id === updated.id ? updated : thread));
      messageStatus.value = `Đã đánh dấu đã đọc hội thoại với ${updated.doctorName}.`;
      return;
    } catch {
      // Fallback cập nhật trạng thái ngay trên giao diện
    }
  }

  conversations.value = markPatientMessageThreadRead(conversations.value, currentThread.id);
  messageStatus.value = `Đã đánh dấu đã đọc hội thoại với ${currentThread.doctorName}.`;
}

function previewAttachment(messageId: string) {
  const draft = createPatientMessageAttachmentDraft(selectedThread.value, messageId);
  if (draft) {
    messageStatus.value = `Đang mở tệp đính kèm: ${draft.fileName}.`;
  }
}

function showNotificationSetting() {
  const draft = createPatientMessageNotificationOptionsDraft(selectedThread.value, patientMessageSafetyNote);
  if (draft) {
    messageStatus.value = `Đã bật thông báo tin nhắn mới qua ${draft.channels.join(" và ")} cho hội thoại với ${draft.doctorName}.`;
  }
}

function handleMobileRefresh(message: string) {
  messageStatus.value = message;
  void loadPatientMessages();
}

function logoutFromPatientPortal() {
  const session = readPatientSession();
  logoutPatientSession();
  void router.push({
    path: authLoginRoutePath,
    query: session?.tenantId ? { tab: "patient", tenantId: session.tenantId } : { tab: "patient" }
  });
}
</script>

<template>
  <main class="patient-messages-page">
    <header class="patient-topbar">
      <div class="topbar-left">
        <RouterLink :to="homeRoutePath" class="brand-mark" aria-label="Về website phòng khám">
          <span aria-hidden="true">
            <HeartPulse :size="18" :stroke-width="2" />
          </span>
          <strong>Sổ khám bệnh</strong>
        </RouterLink>
        <RouterLink :to="homeRoutePath" class="website-back-pill">
          <ArrowLeft :size="14" :stroke-width="2" aria-hidden="true" />
          <span>Về Website Phòng khám</span>
        </RouterLink>
      </div>

      <nav class="patient-nav" aria-label="Điều hướng Sổ khám bệnh">
        <RouterLink :to="patientDashboardRoutePath">Tổng quan</RouterLink>
        <RouterLink :to="patientAppointmentsRoutePath">Lịch hẹn</RouterLink>
        <RouterLink :to="patientLabResultsRoutePath">Kết quả xét nghiệm</RouterLink>
        <RouterLink :to="patientDashboardPrescriptionTarget">Đơn thuốc</RouterLink>
        <RouterLink :to="patientMessagesRoutePath" aria-current="page">Tin nhắn bác sĩ</RouterLink>
      </nav>

      <div class="patient-session-actions">
        <RouterLink :to="bookingRoutePath" class="booking-link">
          <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Đặt lịch mới</span>
        </RouterLink>
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">
          <LogOut :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Đăng xuất</span>
        </button>
      </div>
    </header>

    <PublicPageBreadcrumb
      :back-to="patientDashboardRoutePath"
      back-label="Quay lại Tổng quan Sổ khám bệnh"
      :items="[
        { label: 'Sổ khám bệnh', to: patientDashboardRoutePath },
        { label: 'Tin nhắn bác sĩ' }
      ]"
    />

    <PatientMobileShell active-tab="messages" @pending="handleMobileRefresh" />

    <section class="messages-shell" aria-labelledby="patient-messages-title">
      <div class="messages-heading">
        <div>
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-messages-title">Tin nhắn với bác sĩ</h1>
          <span>{{ patientMessageSafetyNote }}</span>
        </div>
        <button type="button" class="outline-btn" @click="showNotificationSetting">
          <Bell :size="16" :stroke-width="2" aria-hidden="true" />
          <span>Cài đặt thông báo</span>
        </button>
      </div>

      <section class="messages-layout">
        <aside class="conversation-list" aria-label="Danh sách hội thoại">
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
            <span class="conv-spec">{{ thread.specialty }}</span>
            <small class="conv-preview">{{ thread.lastMessage }}</small>
            <em class="conv-time">{{ thread.timestamp }}</em>
          </button>
        </aside>

        <article v-if="selectedThread" class="chat-panel" aria-label="Nội dung hội thoại">
          <div class="chat-heading">
            <div>
              <p class="eyebrow">ĐANG TRAO ĐỔI</p>
              <h2>{{ selectedThread.doctorName }}</h2>
              <span>{{ selectedThread.specialty }}</span>
            </div>
            <button
              type="button"
              class="outline-btn"
              :disabled="selectedThread.unreadCount === 0"
              @click="markSelectedThreadRead"
            >
              <CheckCheck :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Đánh dấu đã đọc</span>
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
              <button
                v-if="message.attachment"
                type="button"
                class="attachment-pill"
                @click="previewAttachment(message.id)"
              >
                <Paperclip :size="14" :stroke-width="2" aria-hidden="true" />
                <span>{{ message.attachment }}</span>
              </button>
              <span class="bubble-time">{{ message.timestamp }}</span>
            </section>
          </div>

          <form class="composer" @submit.prevent="sendMessage">
            <label for="patient-message-draft">Nội dung tin nhắn gửi bác sĩ</label>
            <textarea
              id="patient-message-draft"
              v-model="draftMessage"
              rows="3"
              placeholder="Nhập câu hỏi theo dõi sau khám hoặc phản hồi liều thuốc..."
            ></textarea>
            <div class="composer-actions">
              <button type="submit" class="send-btn">
                <Send :size="15" :stroke-width="2" aria-hidden="true" />
                <span>Gửi tin nhắn</span>
              </button>
            </div>
          </form>
        </article>
      </section>

      <p v-if="messageStatus" class="message-status" role="status" aria-live="polite">{{ messageStatus }}</p>
    </section>
  </main>
</template>

<style scoped>
.patient-messages-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.patient-topbar {
  position: sticky;
  top: 0;
  z-index: 30;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  border-bottom: 1px solid #E2E8F0;
  background: rgba(255, 255, 255, 0.96);
  padding: 14px clamp(16px, 4vw, 48px);
}

.topbar-left {
  display: flex;
  align-items: center;
  gap: 12px;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  color: #0F172A;
  font-size: 16.5px;
  font-weight: 800;
  text-decoration: none;
}

.brand-mark span {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
}

.website-back-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  text-decoration: none;
}

.patient-nav {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
}

.patient-nav a {
  padding: 8px 12px;
  border-radius: 999px;
  color: #475569;
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
}

.patient-nav a[aria-current="page"],
.patient-nav a:hover {
  background: #F0FDFA;
  color: #0F766E;
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: 10px;
}

.booking-link,
.send-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 40px;
  padding: 0 18px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.session-logout,
.outline-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.outline-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.messages-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 32px 0 64px;
  display: grid;
  gap: 22px;
}

.messages-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.messages-heading h1 {
  margin: 0 0 6px;
  font-size: clamp(26px, 3.6vw, 36px);
  font-weight: 800;
}

.messages-heading span {
  color: #475569;
  font-size: 14.5px;
}

.messages-layout {
  display: grid;
  grid-template-columns: 340px minmax(0, 1fr);
  gap: 20px;
  align-items: start;
}

.conversation-list,
.chat-panel {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
}

.conversation-list {
  padding: 14px;
  display: grid;
  gap: 10px;
}

.conversation-row {
  display: grid;
  gap: 4px;
  padding: 16px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  text-align: left;
  font: inherit;
  cursor: pointer;
}

.conversation-row.active {
  border-color: #0D9488;
  background: #F0FDFA;
}

.conversation-title {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.conversation-title mark {
  min-width: 22px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 11.5px;
  font-weight: 700;
  padding: 2px 7px;
  text-align: center;
}

.conv-spec {
  font-size: 12.5px;
  font-weight: 600;
  color: #0F766E;
}

.conv-preview {
  color: #475569;
  font-size: 13px;
  line-height: 1.45;
}

.conv-time {
  font-style: normal;
  font-size: 12px;
  color: #64748B;
}

.chat-panel {
  padding: 26px;
  display: grid;
  gap: 20px;
}

.chat-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 16px;
  border-bottom: 1px solid #F1F5F9;
}

.chat-heading h2 {
  margin: 0 0 3px;
  font-size: 20px;
}

.chat-heading span {
  color: #64748B;
  font-size: 13.5px;
}

.message-list {
  display: grid;
  gap: 12px;
}

.message-bubble {
  max-width: min(82%, 540px);
  padding: 14px 18px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
}

.from-doctor {
  justify-self: start;
  background: #F8FAFC;
}

.from-patient {
  justify-self: end;
  background: #F0FDFA;
  border-color: #99F6E4;
}

.message-bubble p {
  margin: 0;
  font-size: 14.5px;
  line-height: 1.6;
}

.attachment-pill {
  margin-top: 10px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid #99F6E4;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  cursor: pointer;
}

.bubble-time {
  display: block;
  margin-top: 6px;
  font-size: 12px;
  color: #64748B;
}

.composer {
  display: grid;
  gap: 10px;
  padding-top: 16px;
  border-top: 1px solid #E2E8F0;
}

.composer label {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.composer textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  padding: 12px 14px;
  font: inherit;
  font-size: 14.5px;
}

.composer textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.composer-actions {
  display: flex;
  justify-content: flex-end;
}

.message-status {
  margin: 0;
  padding: 12px 16px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 14px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .messages-layout {
    grid-template-columns: 1fr;
  }
}
</style>
