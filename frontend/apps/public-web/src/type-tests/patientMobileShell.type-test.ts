import type { PatientMobileTabId } from "../components/patientMobileNavModel";
import { patientDashboardProfileTarget } from "../components/patientDashboardModel";
import {
  patientMobileRefreshStatus,
  patientMobileTabs,
  patientMobileUnavailableStatus
} from "../components/patientMobileNavModel";

patientMobileTabs satisfies ReadonlyArray<{
  id: PatientMobileTabId;
  label: string;
  target?: string;
}>;

patientMobileTabs[0].label satisfies "Trang chu";
patientMobileTabs[1].label satisfies "Lich hen";
patientMobileTabs[2].label satisfies "XN";
patientMobileTabs[3].label satisfies "Tin nhan";
patientMobileTabs[3].target satisfies "/patient/messages";
patientMobileTabs[4].label satisfies "Tai khoan";
patientMobileTabs[4].target satisfies "/patient/dashboard#profile-title";
patientMobileUnavailableStatus satisfies string;
patientMobileRefreshStatus satisfies string;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

const messagesTab = patientMobileTabs.find((tab) => tab.id === "messages");
const accountTab = patientMobileTabs.find((tab) => tab.id === "account");

assert(messagesTab?.target === "/patient/messages", "Patient mobile Messages tab should route to patient messages.");
assert(accountTab?.target === patientDashboardProfileTarget, "Patient mobile Account tab should route to dashboard profile.");
assert(
  patientMobileTabs.every((tab) => tab.target),
  "All patient mobile tabbar entries should route to existing patient portal surfaces."
);
