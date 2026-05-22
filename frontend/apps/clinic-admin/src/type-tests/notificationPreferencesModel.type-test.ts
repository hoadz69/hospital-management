import {
  createNotificationPreferenceDraft,
  defaultDigestMode,
  notificationPreferenceRows,
  quietHoursPreference,
  selectDigestMode,
  toggleNotificationChannel,
  toggleQuietHours
} from "../components/notificationPreferencesModel";

const draft = createNotificationPreferenceDraft(
  notificationPreferenceRows,
  quietHoursPreference,
  defaultDigestMode
);
const toggledDraft = toggleNotificationChannel(draft, "booking-created", "email");
const quietHoursDraft = toggleQuietHours(toggledDraft);
const hourlyDigestDraft = selectDigestMode(quietHoursDraft, "hourly");

hourlyDigestDraft.digestMode satisfies "realtime" | "hourly" | "daily-summary";
hourlyDigestDraft.quietHours.enabled satisfies boolean;
hourlyDigestDraft.rows[0].enabledChannels satisfies readonly string[];

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(
  draft.rows[0].enabledChannels.includes("email"),
  "Fixture should start with email enabled for booking-created."
);
assert(
  !toggledDraft.rows[0].enabledChannels.includes("email"),
  "Toggling an enabled channel should remove it from the row."
);
assert(
  draft.rows[0].enabledChannels.includes("email"),
  "Toggling a channel must not mutate the original draft."
);
assert(quietHoursDraft.quietHours.enabled === false, "Quiet hours toggle should flip enabled state.");
assert(hourlyDigestDraft.digestMode === "hourly", "Digest selection should update the current mode.");
