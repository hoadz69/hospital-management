import {
  appendPatientMessageToThread,
  createPatientMessageConversationDraft,
  markPatientMessageThreadRead,
  type PatientMessageConversation,
  patientMessageConversations
} from "../components/patientMessagesModel";

const draft = createPatientMessageConversationDraft(patientMessageConversations);
const updatedDraft = appendPatientMessageToThread(draft, "thread-ha", "  Em cam on bac si.  ");
const unchangedDraft = appendPatientMessageToThread(draft, "thread-ha", "   ");
const readDraft = markPatientMessageThreadRead(draft, "thread-lan");
const missingReadDraft = markPatientMessageThreadRead(draft, "thread-missing");

updatedDraft[0].messages[0].sender satisfies "patient" | "doctor";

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
