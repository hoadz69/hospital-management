import {
  appendPatientMessageToThread,
  createPatientMessageComposeAttachmentDraft,
  createPatientMessageAttachmentDraft,
  createPatientMessageConversationDraft,
  createPatientMessageNotificationOptionsDraft,
  markPatientMessageThreadRead,
  type PatientMessageAttachmentDraft,
  type PatientMessageComposeAttachmentDraft,
  type PatientMessageConversation,
  type PatientMessageNotificationOptionsDraft,
  patientMessageSafetyNote,
  patientMessageConversations
} from "../components/patientMessagesModel";

const draft = createPatientMessageConversationDraft(patientMessageConversations);
const updatedDraft = appendPatientMessageToThread(draft, "thread-ha", "  Em cam on bac si.  ");
const unchangedDraft = appendPatientMessageToThread(draft, "thread-ha", "   ");
const readDraft = markPatientMessageThreadRead(draft, "thread-lan");
const missingReadDraft = markPatientMessageThreadRead(draft, "thread-missing");
const attachmentDraft = createPatientMessageAttachmentDraft(draft[0], "lan-3");
const missingAttachmentDraft = createPatientMessageAttachmentDraft(draft[0], "lan-1");
const composeAttachmentDraft = createPatientMessageComposeAttachmentDraft(draft[0], patientMessageSafetyNote);
const missingComposeAttachmentDraft = createPatientMessageComposeAttachmentDraft(undefined, patientMessageSafetyNote);
const notificationOptionsDraft = createPatientMessageNotificationOptionsDraft(draft[0], patientMessageSafetyNote);
const missingNotificationOptionsDraft = createPatientMessageNotificationOptionsDraft(undefined, patientMessageSafetyNote);

updatedDraft[0].messages[0].sender satisfies "patient" | "doctor";
attachmentDraft satisfies PatientMessageAttachmentDraft | null;
composeAttachmentDraft satisfies PatientMessageComposeAttachmentDraft | null;
notificationOptionsDraft satisfies PatientMessageNotificationOptionsDraft | null;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

const updatedThread = updatedDraft.find((thread: PatientMessageConversation) => thread.id === "thread-ha");
const originalThread = draft.find((thread: PatientMessageConversation) => thread.id === "thread-ha");
const readThread = readDraft.find((thread: PatientMessageConversation) => thread.id === "thread-lan");
const originalUnreadThread = draft.find((thread: PatientMessageConversation) => thread.id === "thread-lan");

assert(!Object.is(draft, patientMessageConversations), "Conversation draft should clone the fixture array.");
assert(updatedThread?.messages.at(-1)?.sender === "patient", "Sent local message should be appended as patient.");
assert(updatedThread?.messages.at(-1)?.body === "Em cam on bac si.", "Sent local message should trim body.");
assert(updatedThread?.lastMessage === "Em cam on bac si.", "Thread preview should use the sent message body.");
assert(updatedThread?.unreadCount === 0, "Local sent message should not create unread count for patient sender.");
assert(originalThread?.messages.length === 2, "Appending a message must not mutate the original draft thread.");
assert(unchangedDraft === draft, "Blank local message should keep the current draft reference.");
assert(readThread?.unreadCount === 0, "Mark-read should clear unread count for the selected thread.");
assert(originalUnreadThread?.unreadCount === 2, "Mark-read must not mutate the original draft thread.");
assert(missingReadDraft !== draft, "Mark-read should still return cloned rows for unknown thread ids.");
assert(attachmentDraft?.threadId === "thread-lan", "Attachment draft should keep the thread id.");
assert(attachmentDraft?.messageId === "lan-3", "Attachment draft should keep the message id.");
assert(attachmentDraft?.fileName === "Huong dan an uong.pdf", "Attachment draft should keep the file name.");
assert(attachmentDraft?.doctorName === "BS. Nguyen Thanh Lan", "Attachment draft should include conversation doctor.");
assert(missingAttachmentDraft === null, "Message without attachment should not create an attachment draft.");
assert(composeAttachmentDraft?.threadId === "thread-lan", "Compose attachment draft should keep the thread id.");
assert(composeAttachmentDraft?.doctorName === "BS. Nguyen Thanh Lan", "Compose attachment draft should include doctor name.");
assert(
  composeAttachmentDraft?.acceptedTypes.join("/") === "PDF/JPG/PNG",
  "Compose attachment draft should expose accepted local file types."
);
assert(composeAttachmentDraft?.safetyNote === patientMessageSafetyNote, "Compose attachment draft should keep safety note.");
assert(missingComposeAttachmentDraft === null, "Missing thread should not create a compose attachment draft.");
assert(notificationOptionsDraft?.threadId === "thread-lan", "Notification options should keep the thread id.");
assert(notificationOptionsDraft?.doctorName === "BS. Nguyen Thanh Lan", "Notification options should include doctor name.");
assert(notificationOptionsDraft?.channels.join("/") === "App/Email", "Notification options should expose patient channels.");
assert(notificationOptionsDraft?.safetyNote === patientMessageSafetyNote, "Notification options should keep safety note.");
assert(missingNotificationOptionsDraft === null, "Missing thread should not create notification options.");
