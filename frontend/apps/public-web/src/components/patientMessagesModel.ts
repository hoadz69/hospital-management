export type PatientMessageSender = "patient" | "doctor";

export type PatientMessage = {
  id: string;
  sender: PatientMessageSender;
  body: string;
  timestamp: string;
  attachment?: string;
};

export type PatientMessageConversation = {
  id: string;
  doctorName: string;
  specialty: string;
  lastMessage: string;
  timestamp: string;
  unreadCount: number;
  messages: readonly PatientMessage[];
};

export type PatientMessageAttachmentDraft = {
  threadId: string;
  messageId: string;
  doctorName: string;
  fileName: string;
  openedAt: string;
};

export type PatientMessageComposeAttachmentDraft = {
  threadId: string;
  doctorName: string;
  specialty: string;
  acceptedTypes: readonly ["PDF", "JPG", "PNG"];
  maxSizeLabel: "10 MB";
  safetyNote: string;
};

export type PatientMessageNotificationOptionsDraft = {
  threadId: string;
  doctorName: string;
  specialty: string;
  channels: readonly ["Ứng dụng", "Email"];
  digestMode: "per-message";
  safetyNote: string;
};

export const patientMessageConversations = [
  {
    id: "thread-lan",
    doctorName: "BS.CKII Nguyễn Minh Khoa",
    specialty: "Nội Tổng Quát",
    lastMessage: "Nếu có biểu hiện đau bụng tăng hoặc sốt, vui lòng đặt lịch tái khám sớm nhé.",
    timestamp: "08:20",
    unreadCount: 2,
    messages: [
      {
        id: "lan-1",
        sender: "doctor",
        body: "Bác sĩ đã xem kết quả xét nghiệm mới của anh/chị. Chỉ số đường huyết cần theo dõi thêm trong 2 tuần tới.",
        timestamp: "08:12",
        attachment: undefined
      },
      {
        id: "lan-2",
        sender: "patient",
        body: "Em có cần điều chỉnh thực đơn hằng ngày hay uống thêm thuốc gì không ạ thưa bác sĩ?",
        timestamp: "08:16",
        attachment: undefined
      },
      {
        id: "lan-3",
        sender: "doctor",
        body: "Tạm thời giữ nguyên đơn thuốc hiện tại, hạn chế đồ ngọt và đặt lịch tái khám sau 2 tuần nhé.",
        timestamp: "08:20",
        attachment: "Hướng dẫn dinh dưỡng.pdf"
      }
    ]
  },
  {
    id: "thread-ha",
    doctorName: "ThS.BS Trần Bảo Ngọc",
    specialty: "Tim Mạch",
    lastMessage: "Kết quả xét nghiệm mỡ máu sẽ được cập nhật trong chiều nay.",
    timestamp: "Hôm qua",
    unreadCount: 0,
    messages: [
      {
        id: "ha-1",
        sender: "patient",
        body: "Bác sĩ cho em hỏi kết quả xét nghiệm mỡ máu sáng nay đã có chưa ạ?",
        timestamp: "14:05",
        attachment: undefined
      },
      {
        id: "ha-2",
        sender: "doctor",
        body: "Phòng xét nghiệm đang hoàn tất đối chiếu. Kết quả dự kiến sẽ hiển thị trên Sổ khám bệnh trong chiều nay.",
        timestamp: "14:18",
        attachment: undefined
      }
    ]
  },
  {
    id: "thread-minh",
    doctorName: "BS.CKI Võ Thanh Tùng",
    specialty: "Chẩn Đoán Hình Ảnh",
    lastMessage: "Bác sĩ đã gửi lại phiếu siêu âm để anh/chị lưu trong hồ sơ sức khỏe.",
    timestamp: "18/05",
    unreadCount: 1,
    messages: [
      {
        id: "minh-1",
        sender: "doctor",
        body: "Bác sĩ đã gửi lại phiếu siêu âm ổ bụng để anh/chị tiện lưu trữ và đối chiếu cho lần khám sau.",
        timestamp: "18/05",
        attachment: "Phiếu siêu âm bụng.pdf"
      }
    ]
  }
] as const;

export const patientMessageSafetyNote = "Tin nhắn được bảo mật riêng tư giữa bạn và bác sĩ. Với tình huống cấp cứu, vui lòng gọi 115 hoặc hotline phòng khám.";

export const patientMessageUnavailableStatus =
  "Đang hiển thị hội thoại gần nhất trong Sổ khám bệnh của bạn.";

function cloneConversation(thread: PatientMessageConversation): PatientMessageConversation {
  return {
    ...thread,
    messages: thread.messages.map((message) => ({ ...message }))
  };
}

export function createPatientMessageConversationDraft(
  conversations: readonly PatientMessageConversation[]
): PatientMessageConversation[] {
  return conversations.map(cloneConversation);
}

export function appendPatientMessageToThread(
  conversations: readonly PatientMessageConversation[],
  threadId: string,
  body: string
): PatientMessageConversation[] {
  const trimmedBody = body.trim();
  if (!trimmedBody) {
    return conversations as PatientMessageConversation[];
  }

  return conversations.map((thread) => {
    if (thread.id !== threadId) {
      return cloneConversation(thread);
    }

    const nextMessage: PatientMessage = {
      id: `${thread.id}-local-${thread.messages.length + 1}`,
      sender: "patient",
      body: trimmedBody,
      timestamp: "Vừa xong",
      attachment: undefined
    };

    return {
      ...cloneConversation(thread),
      lastMessage: trimmedBody,
      timestamp: "Vừa xong",
      unreadCount: 0,
      messages: [...thread.messages.map((message) => ({ ...message })), nextMessage]
    };
  });
}

export function createPatientMessageAttachmentDraft(
  thread: PatientMessageConversation | null | undefined,
  messageId: string
): PatientMessageAttachmentDraft | null {
  const message = thread?.messages.find((item) => item.id === messageId);
  if (!thread || !message?.attachment) {
    return null;
  }

  return {
    threadId: thread.id,
    messageId: message.id,
    doctorName: thread.doctorName,
    fileName: message.attachment,
    openedAt: "Vừa xong"
  };
}

export function createPatientMessageComposeAttachmentDraft(
  thread: PatientMessageConversation | null | undefined,
  safetyNote: string
): PatientMessageComposeAttachmentDraft | null {
  if (!thread) {
    return null;
  }

  return {
    threadId: thread.id,
    doctorName: thread.doctorName,
    specialty: thread.specialty,
    acceptedTypes: ["PDF", "JPG", "PNG"],
    maxSizeLabel: "10 MB",
    safetyNote
  };
}

export function createPatientMessageNotificationOptionsDraft(
  thread: PatientMessageConversation | null | undefined,
  safetyNote: string
): PatientMessageNotificationOptionsDraft | null {
  if (!thread) {
    return null;
  }

  return {
    threadId: thread.id,
    doctorName: thread.doctorName,
    specialty: thread.specialty,
    channels: ["Ứng dụng", "Email"],
    digestMode: "per-message",
    safetyNote
  };
}

export function markPatientMessageThreadRead(
  conversations: readonly PatientMessageConversation[],
  threadId: string
): PatientMessageConversation[] {
  return conversations.map((thread) => ({
    ...cloneConversation(thread),
    unreadCount: thread.id === threadId ? 0 : thread.unreadCount
  }));
}
