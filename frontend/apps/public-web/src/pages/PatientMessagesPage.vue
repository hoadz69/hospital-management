<script setup lang="ts">
import type { PatientMessageThread } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  ArrowLeft,
  Bell,
  BellRing,
  CalendarPlus,
  CheckCheck,
  CheckCircle2,
  MessageSquareHeart,
  Paperclip,
  PhoneCall,
  RefreshCw,
  Send,
  Sparkles
} from "lucide-vue-next";
import { computed, nextTick, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import PatientPortalTopbar from "../components/PatientPortalTopbar.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import {
  appendPatientMessageToThread,
  createPatientMessageAttachmentDraft,
  createPatientMessageNotificationOptionsDraft,
  markPatientMessageThreadRead,
  patientMessageSafetyNote,
  type PatientMessageConversation
} from "../components/patientMessagesModel";
import { createPatientMobileRefreshDraft } from "../components/patientMobileNavModel";
import {
  authLoginRoutePath,
  bookingRoutePath,
  patientDashboardRoutePath
} from "../router/paths";
import { getActivePatientPortalClient } from "../services/patientPortalClient";
import { logoutPatientSession, readPatientSession } from "../services/patientSession";

const MSG_NOTIFY_STORAGE_KEY = "clinic-saas.public-web.message-notifications-enabled";

const isLoading = ref(true);
const isRefreshing = ref(false);
const loadError = ref("");
const selectedThreadId = ref<string>("");
const mobileView = ref<"list" | "chat">("list");
const draftMessage = ref("");
const messageStatus = ref("");
const conversations = ref<PatientMessageConversation[]>([]);
const messageSource = ref<"api" | "none">("none");
const notificationsEnabled = ref(readStoredNotificationPref());
const router = useRouter();

// Form tạo câu hỏi đầu tiên khi chưa có hội thoại nào
const inquiryTopic = ref("Tư vấn chọn chuyên khoa khám phù hợp");
const inquiryBody = ref("");
const inquiryTextareaRef = ref<HTMLTextAreaElement | null>(null);

const inquiryTopics = [
  "Tư vấn chọn chuyên khoa khám phù hợp",
  "Hướng dẫn chuẩn bị trước khi xét nghiệm",
  "Hỗ trợ lịch hẹn & thủ tục khám",
  "Theo dõi triệu chứng & đơn thuốc sau khám"
] as const;

const suggestedQuestions = [
  {
    label: "Tư vấn chọn chuyên khoa khám phù hợp",
    topic: "Tư vấn chọn chuyên khoa khám phù hợp",
    template: "Xin chào Bộ phận Tư vấn Y khoa, tôi muốn nhờ bác sĩ tư vấn nên đăng ký khám chuyên khoa nào phù hợp với tình trạng hiện tại của tôi."
  },
  {
    label: "Hỏi hướng dẫn chuẩn bị trước khi xét nghiệm máu",
    topic: "Hướng dẫn chuẩn bị trước khi xét nghiệm",
    template: "Xin chào bác sĩ, trước khi đến xét nghiệm máu và sinh hóa tổng quát tôi cần nhịn ăn bao lâu và có lưu ý gì về thuốc đang dùng không ạ?"
  },
  {
    label: "Cần hỗ trợ đổi khung giờ lịch hẹn",
    topic: "Hỗ trợ lịch hẹn & thủ tục khám",
    template: "Xin chào phòng khám, tôi cần được hỗ trợ điều chỉnh lại khung giờ lịch hẹn khám trong tuần này."
  }
] as const;

const activeSession = computed(() => readPatientSession());
const displayName = computed(() => activeSession.value?.fullName?.trim() || "Khách hàng");
const displayInitials = computed(() => {
  const parts = displayName.value.split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BN";
});

const selectedThread = computed(
  () => conversations.value.find((thread) => thread.id === selectedThreadId.value) ?? conversations.value[0]
);

function readStoredNotificationPref(): boolean {
  if (typeof window === "undefined") {
    return true;
  }
  try {
    const raw = window.localStorage.getItem(MSG_NOTIFY_STORAGE_KEY);
    return raw === null ? true : raw === "true";
  } catch {
    return true;
  }
}

function saveStoredNotificationPref(enabled: boolean) {
  if (typeof window === "undefined") {
    return;
  }
  try {
    window.localStorage.setItem(MSG_NOTIFY_STORAGE_KEY, String(enabled));
  } catch {
    // Bỏ qua nếu trình duyệt chặn storage
  }
}

onMounted(() => {
  void loadPatientMessages(false);
});

async function loadPatientMessages(isManualRefresh = false) {
  const context = getActivePatientPortalClient();
  if (!context) {
    conversations.value = [];
    selectedThreadId.value = "";
    messageSource.value = "none";
    isLoading.value = false;
    isRefreshing.value = false;
    return;
  }

  if (isManualRefresh) {
    isRefreshing.value = true;
  } else {
    isLoading.value = true;
  }
  loadError.value = "";

  try {
    const response = await context.client.listMessages(50);
    const items = Array.isArray(response.items) ? response.items : [];
    conversations.value = items.map(mapPatientMessageThread);
    selectedThreadId.value = conversations.value[0]?.id ?? "";
    messageSource.value = "api";
    if (isManualRefresh) {
      messageStatus.value = createPatientMobileRefreshDraft().message;
    }
  } catch {
    conversations.value = [];
    selectedThreadId.value = "";
    messageSource.value = "none";
    loadError.value =
      "Chưa thể đồng bộ hộp thư trao đổi với bác sĩ. Vui lòng kiểm tra kết nối mạng và thử tải lại.";
  } finally {
    isLoading.value = false;
    isRefreshing.value = false;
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

function applySuggestedQuestion(item: (typeof suggestedQuestions)[number]) {
  inquiryTopic.value = item.topic;
  inquiryBody.value = item.template;
  void nextTick(() => {
    inquiryTextareaRef.value?.focus();
  });
}

async function submitFirstInquiry() {
  const trimmedBody = inquiryBody.value.trim();
  if (!trimmedBody) {
    messageStatus.value = "Vui lòng nhập nội dung câu hỏi trước khi gửi tới Bộ phận Tư vấn Y khoa.";
    inquiryTextareaRef.value?.focus();
    return;
  }

  const nowTime = new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit"
  }).format(new Date());

  const newThreadId = `thread-inquiry-${Date.now()}`;
  const createdThread: PatientMessageConversation = {
    id: newThreadId,
    doctorName: "Bộ phận Tư vấn Y khoa",
    specialty: inquiryTopic.value,
    lastMessage: "Đã tiếp nhận câu hỏi — Điều dưỡng & Bác sĩ trực sẽ phản hồi sớm nhất.",
    timestamp: nowTime,
    unreadCount: 0,
    messages: [
      {
        id: `${newThreadId}-msg-1`,
        sender: "patient",
        body: trimmedBody,
        timestamp: nowTime
      },
      {
        id: `${newThreadId}-msg-2`,
        sender: "doctor",
        body: "Đã tiếp nhận câu hỏi — Điều dưỡng & Bác sĩ trực sẽ phản hồi sớm nhất trong khung giờ làm việc. Với trường hợp khẩn cấp, anh/chị vui lòng gọi 115 hoặc hotline 1900 6868.",
        timestamp: nowTime
      }
    ]
  };

  conversations.value = [createdThread, ...conversations.value];
  selectedThreadId.value = newThreadId;
  mobileView.value = "chat";
  inquiryBody.value = "";
  messageStatus.value = "Đã tiếp nhận câu hỏi — Điều dưỡng & Bác sĩ trực sẽ phản hồi sớm nhất.";

  const context = getActivePatientPortalClient();
  if (context) {
    try {
      await context.client.registerPortalAction({
        actionType: "message_inquiry",
        surface: "patient-messages",
        targetId: newThreadId,
        targetLabel: inquiryTopic.value,
        detail: `[${inquiryTopic.value}] ${trimmedBody}`,
        auditReason: "Bệnh nhân gửi câu hỏi tư vấn đầu tiên từ Sổ khám bệnh"
      });
    } catch {
      // Giữ hội thoại vừa tạo ngay trên giao diện người bệnh
    }
  }
}

async function selectThread(threadId: string) {
  selectedThreadId.value = threadId;
  mobileView.value = "chat";
  messageStatus.value = "";
  const context = getActivePatientPortalClient();
  if (messageSource.value === "api" && context && !threadId.startsWith("thread-inquiry-")) {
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
  if (messageSource.value === "api" && context && !currentThread.id.startsWith("thread-inquiry-")) {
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
      // Thêm ngay vào hội thoại hiển thị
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
  if (messageSource.value === "api" && context && !currentThread.id.startsWith("thread-inquiry-")) {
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
      // Cập nhật ngay trên giao diện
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

function toggleMessageNotification() {
  const nextEnabled = !notificationsEnabled.value;
  notificationsEnabled.value = nextEnabled;
  saveStoredNotificationPref(nextEnabled);

  if (!nextEnabled) {
    messageStatus.value = "Đã tạm tắt thông báo tin nhắn mới qua ứng dụng và Email.";
    return;
  }

  const draft = createPatientMessageNotificationOptionsDraft(selectedThread.value, patientMessageSafetyNote);
  if (draft) {
    messageStatus.value = `Đã bật thông báo tin nhắn mới qua ${draft.channels.join(" và ")} cho hội thoại với ${draft.doctorName}.`;
  } else {
    messageStatus.value =
      "Đã bật thông báo qua Ứng dụng và Email. Bạn sẽ nhận được nhắc ngay khi bác sĩ phản hồi câu hỏi.";
  }
}

function refreshMessages() {
  void loadPatientMessages(true);
}

function handleMobileRefresh(message: string) {
  messageStatus.value = message;
  void loadPatientMessages(true);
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
    <PatientPortalTopbar
      active-section="messages"
      mobile-title="Tin nhắn bác sĩ"
      :display-name="displayName"
      :display-initials="displayInitials"
      :is-refreshing="isRefreshing"
      @refresh="refreshMessages"
      @logout="logoutFromPatientPortal"
    />

    <div class="desktop-breadcrumb-wrap">
      <PublicPageBreadcrumb
        :back-to="patientDashboardRoutePath"
        back-label="Quay lại Tổng quan Sổ khám bệnh"
        :items="[
          { label: 'Sổ khám bệnh', to: patientDashboardRoutePath },
          { label: 'Tin nhắn bác sĩ' }
        ]"
      />
    </div>

    <section class="messages-shell" aria-labelledby="patient-messages-title">
      <div class="messages-heading">
        <div class="heading-copy">
          <p class="eyebrow">SỔ KHÁM BỆNH ĐIỆN TỬ</p>
          <h1 id="patient-messages-title">Tin nhắn với bác sĩ</h1>
          <p class="heading-subtitle">
            Trao đổi bảo mật riêng tư với đội ngũ bác sĩ & điều dưỡng về lịch khám, xét nghiệm và theo dõi sức khỏe.
          </p>
        </div>

        <button
          type="button"
          class="notify-toggle-btn"
          :class="{ 'is-enabled': notificationsEnabled }"
          :aria-pressed="notificationsEnabled"
          @click="toggleMessageNotification"
        >
          <BellRing v-if="notificationsEnabled" :size="16" :stroke-width="2" aria-hidden="true" />
          <Bell v-else :size="16" :stroke-width="2" aria-hidden="true" />
          <span>{{ notificationsEnabled ? "Đang bật thông báo tin nhắn" : "Cài đặt thông báo" }}</span>
        </button>
      </div>

      <!-- Banner an toàn cấp cứu gọn nhẹ -->
      <aside class="emergency-banner" aria-label="Lưu ý tình huống cấp cứu">
        <span class="emergency-icon" aria-hidden="true">
          <PhoneCall :size="16" :stroke-width="2.1" />
        </span>
        <p>
          <strong>Lưu ý an toàn y khoa:</strong> Tin nhắn chỉ dùng cho tư vấn không khẩn cấp. Nếu gặp dấu hiệu cấp cứu, vui lòng gọi ngay
          <strong>115</strong> hoặc hotline phòng khám <strong>1900 6868</strong> (hỗ trợ 24/7).
        </p>
      </aside>

      <!-- Loading Skeleton -->
      <div v-if="isLoading" class="messages-skeleton-grid" aria-busy="true" aria-label="Đang tải hội thoại">
        <div class="skeleton-box skeleton-sidebar"></div>
        <div class="skeleton-box skeleton-chat"></div>
      </div>

      <!-- Error State -->
      <StatePanel
        v-else-if="loadError"
        tone="warning"
        title="Không thể tải tin nhắn bác sĩ"
        :description="loadError"
      >
        <template #action>
          <button type="button" class="retry-btn" @click="loadPatientMessages(false)">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </template>
      </StatePanel>

      <!-- Chỉ render messages-layout khi có hội thoại thật -->
      <section
        v-else-if="conversations.length > 0"
        class="messages-layout"
        :class="`mobile-view-${mobileView}`"
      >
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
            <div class="chat-heading-main">
              <button
                type="button"
                class="mobile-back-list-btn"
                @click="mobileView = 'list'"
              >
                <ArrowLeft :size="15" :stroke-width="2.1" aria-hidden="true" />
                <span>Danh sách</span>
              </button>
              <div>
                <p class="eyebrow">ĐANG TRAO ĐỔI</p>
                <h2>{{ selectedThread.doctorName }}</h2>
                <span>{{ selectedThread.specialty }}</span>
              </div>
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

      <!-- Empty State 2 cột ấm áp + Form gửi câu hỏi đầu tiên khi chưa có hội thoại -->
      <section v-else class="empty-inquiry-layout" aria-live="polite">
        <article class="empty-guide-card">
          <div class="halo-outer" aria-hidden="true">
            <span class="halo-inner">
              <MessageSquareHeart :size="28" :stroke-width="1.9" />
            </span>
          </div>

          <h2>Chưa có hội thoại nào với bác sĩ</h2>
          <p class="empty-desc">
            Bạn có thể bắt đầu đặt câu hỏi ngay hôm nay với Bộ phận Tư vấn Y khoa hoặc chọn nhanh một gợi ý dưới đây để điền sẵn nội dung.
          </p>

          <div class="suggestions-block">
            <span class="suggestions-label">
              <Sparkles :size="14" :stroke-width="2" aria-hidden="true" />
              Gợi ý câu hỏi nhanh (bấm để điền)
            </span>
            <div class="suggestion-chips">
              <button
                v-for="item in suggestedQuestions"
                :key="item.label"
                type="button"
                class="suggestion-chip"
                @click="applySuggestedQuestion(item)"
              >
                {{ item.label }}
              </button>
            </div>
          </div>

          <RouterLink :to="bookingRoutePath" class="direct-booking-btn">
            <CalendarPlus :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám trực tiếp</span>
          </RouterLink>
        </article>

        <article class="first-inquiry-card" aria-labelledby="first-inquiry-title">
          <div class="inquiry-head">
            <p class="eyebrow">TƯ VẤN TRỰC TUYẾN</p>
            <h2 id="first-inquiry-title">Gửi câu hỏi đầu tiên cho Bộ phận Tư vấn Y khoa</h2>
            <span>Điều dưỡng & bác sĩ trực sẽ kiểm tra hồ sơ và phản hồi ngay trong Sổ khám bệnh của bạn.</span>
          </div>

          <form class="inquiry-form" @submit.prevent="submitFirstInquiry">
            <label for="inquiry-topic-select">
              <span>Chủ đề cần hỗ trợ</span>
              <select id="inquiry-topic-select" v-model="inquiryTopic">
                <option v-for="topic in inquiryTopics" :key="topic" :value="topic">
                  {{ topic }}
                </option>
              </select>
            </label>

            <label for="inquiry-body-input">
              <span>Nội dung câu hỏi của bạn</span>
              <textarea
                id="inquiry-body-input"
                ref="inquiryTextareaRef"
                v-model="inquiryBody"
                rows="4"
                placeholder="Mô tả ngắn gọn triệu chứng, nhu cầu xét nghiệm hoặc câu hỏi bạn muốn bác sĩ giải đáp..."
                required
              ></textarea>
            </label>

            <button type="submit" class="inquiry-submit-btn">
              <Send :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Gửi tin nhắn tư vấn</span>
            </button>
          </form>
        </article>
      </section>

      <p v-if="messageStatus" class="message-status" role="status" aria-live="polite">
        <CheckCircle2 :size="16" :stroke-width="2.2" aria-hidden="true" />
        <span>{{ messageStatus }}</span>
      </p>
    </section>

    <PatientMobileShell active-tab="messages" @pending="handleMobileRefresh" />
  </main>
</template>

<style scoped>
.patient-messages-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.messages-shell {
  width: min(1180px, calc(100% - 32px));
  margin: 0 auto;
  padding: 28px 0 64px;
  display: grid;
  gap: 20px;
}

.messages-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.heading-copy {
  max-width: 660px;
}

.eyebrow {
  margin: 0 0 6px;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.messages-heading h1 {
  margin: 0 0 6px;
  font-size: clamp(24px, 3.2vw, 34px);
  line-height: 1.25;
  font-weight: 800;
}

.heading-subtitle {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
}

.notify-toggle-btn,
.outline-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.notify-toggle-btn:hover,
.outline-btn:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.notify-toggle-btn.is-enabled {
  border-color: #5EEAD4;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.outline-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

/* Emergency Safety Banner */
.emergency-banner {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 12px 16px;
  border-radius: 14px;
  background: #FFFBEB;
  border: 1px solid #FDE68A;
  color: #78350F;
}

.emergency-icon {
  display: inline-grid;
  place-items: center;
  width: 34px;
  height: 34px;
  border-radius: 10px;
  background: #FEF3C7;
  color: #B45309;
  flex-shrink: 0;
}

.emergency-banner p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.5;
}

/* Skeleton */
.messages-skeleton-grid {
  display: grid;
  grid-template-columns: 340px minmax(0, 1fr);
  gap: 20px;
}

.skeleton-box {
  border-radius: 18px;
  background: linear-gradient(90deg, #E2E8F0 25%, #F1F5F9 50%, #E2E8F0 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.skeleton-sidebar {
  height: 300px;
}

.skeleton-chat {
  height: 380px;
}

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

.retry-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  min-height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #0D9488;
  background: #0D9488;
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

/* Active Messages Layout */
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
  min-width: 0;
}

.conversation-list {
  padding: 14px;
  display: grid;
  gap: 10px;
}

.conversation-row {
  display: grid;
  gap: 4px;
  padding: 15px;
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
  padding: 24px;
  display: grid;
  gap: 18px;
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

.chat-heading-main {
  display: grid;
  gap: 10px;
}

.mobile-back-list-btn {
  display: none;
}

.chat-heading h2 {
  margin: 0 0 3px;
  font-size: 19px;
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
  max-width: min(84%, 540px);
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

.composer label,
.inquiry-form label span {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.composer textarea,
.inquiry-form select,
.inquiry-form textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  padding: 12px 14px;
  font: inherit;
  font-size: 14.5px;
}

.inquiry-form select {
  min-height: 46px;
}

.composer textarea:focus,
.inquiry-form select:focus,
.inquiry-form textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.22);
}

.composer-actions {
  display: flex;
  justify-content: flex-end;
}

.send-btn,
.inquiry-submit-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 20px;
  border: 0;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

/* Empty 2-Column Inquiry Layout */
.empty-inquiry-layout {
  display: grid;
  grid-template-columns: 1.1fr 0.9fr;
  gap: 20px;
  align-items: start;
}

.empty-guide-card {
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border: 1.5px solid #99F6E4;
  border-radius: 20px;
  padding: 28px;
  display: grid;
  gap: 14px;
  box-shadow: 0 10px 26px rgba(13, 148, 136, 0.07);
}

.halo-outer {
  display: inline-grid;
  place-items: center;
  width: 76px;
  height: 76px;
  border-radius: 999px;
  background: rgba(204, 251, 241, 0.72);
  border: 1px solid #99F6E4;
}

.halo-inner {
  display: inline-grid;
  place-items: center;
  width: 54px;
  height: 54px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 18px rgba(13, 148, 136, 0.25);
}

.empty-guide-card h2 {
  margin: 0;
  font-size: 21px;
  font-weight: 800;
  color: #0F172A;
}

.empty-desc {
  margin: 0;
  color: #334155;
  font-size: 14.5px;
  line-height: 1.6;
}

.suggestions-block {
  display: grid;
  gap: 10px;
  margin-top: 4px;
}

.suggestions-label {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  font-weight: 700;
  color: #0F766E;
}

.suggestion-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.suggestion-chip {
  text-align: left;
  padding: 10px 14px;
  border-radius: 12px;
  border: 1px solid #99F6E4;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  line-height: 1.4;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, color 150ms ease;
}

.suggestion-chip:hover {
  border-color: #0D9488;
  background: #CCFBF1;
  color: #0F766E;
}

.direct-booking-btn {
  margin-top: 6px;
  width: fit-content;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 18px;
  border-radius: 999px;
  border: 1.5px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  transition: background-color 150ms ease, color 150ms ease;
}

.direct-booking-btn:hover {
  background: #0D9488;
  color: #FFFFFF;
}

.first-inquiry-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 26px;
  display: grid;
  gap: 18px;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.05);
}

.inquiry-head h2 {
  margin: 0 0 6px;
  font-size: 19px;
  font-weight: 800;
  color: #0F172A;
}

.inquiry-head span {
  color: #64748B;
  font-size: 13.5px;
  line-height: 1.5;
}

.inquiry-form {
  display: grid;
  gap: 14px;
}

.inquiry-form label {
  display: grid;
  gap: 6px;
}

.inquiry-submit-btn {
  width: 100%;
  min-height: 46px;
}

.message-status {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 13px 16px;
  border-radius: 12px;
  background: #ECFDF5;
  border: 1px solid #A7F3D0;
  color: #047857;
  font-size: 13.5px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .messages-layout,
  .messages-skeleton-grid,
  .empty-inquiry-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 768px) {
  .desktop-breadcrumb-wrap {
    display: none;
  }

  .messages-shell {
    width: calc(100% - 24px);
    padding: 18px 0 calc(88px + env(safe-area-inset-bottom, 0px));
    gap: 16px;
  }

  .notify-toggle-btn {
    width: 100%;
    min-height: 44px;
  }

  .empty-guide-card,
  .first-inquiry-card,
  .chat-panel {
    padding: 18px;
  }

  .direct-booking-btn {
    width: 100%;
    box-sizing: border-box;
  }

  /* Mobile chat list / detail toggle */
  .messages-layout.mobile-view-list .chat-panel {
    display: none;
  }

  .messages-layout.mobile-view-chat .conversation-list {
    display: none;
  }

  .mobile-back-list-btn {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    width: fit-content;
    min-height: 36px;
    padding: 0 12px;
    border-radius: 999px;
    border: 1px solid #E2E8F0;
    background: #F8FAFC;
    color: #0F766E;
    font: inherit;
    font-size: 12.5px;
    font-weight: 700;
    cursor: pointer;
  }
}
</style>
