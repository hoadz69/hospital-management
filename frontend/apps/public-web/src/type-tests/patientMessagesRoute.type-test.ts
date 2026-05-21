import { patientMessagesRoutePath } from "../router";
import {
  patientMessageConversations,
  patientMessageSafetyNote,
  patientMessageUnavailableStatus
} from "../components/patientMessagesModel";

patientMessagesRoutePath satisfies "/patient/messages";

patientMessageConversations satisfies ReadonlyArray<{
  id: string;
  doctorName: string;
  specialty: string;
  lastMessage: string;
  timestamp: string;
  unreadCount: number;
  messages: ReadonlyArray<{
    id: string;
    sender: "patient" | "doctor";
    body: string;
    timestamp: string;
    attachment?: string;
  }>;
}>;
patientMessageSafetyNote satisfies string;
patientMessageUnavailableStatus satisfies string;
