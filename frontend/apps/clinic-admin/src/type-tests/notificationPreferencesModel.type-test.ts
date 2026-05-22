import {
  createNotificationPreferenceDraft,
  createNotificationTestProbe,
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
const testProbe = createNotificationTestProbe(hourlyDigestDraft, "booking-created");
const missingProbe = createNotificationTestProbe(hourlyDigestDraft, "missing-event");

hourlyDigestDraft.digestMode satisfies "realtime" | "hourly" | "daily-summary";
hourlyDigestDraft.quietHours.enabled satisfies boolean;
hourlyDigestDraft.rows[0].enabledChannels satisfies readonly string[];
testProbe.channels[0] satisfies string;
testProbe.digestMode satisfies "realtime" | "hourly" | "daily-summary";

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
assert(testProbe.eventLabel === "Booking mới", "Test probe should resolve the selected event label.");
assert(!testProbe.channels.includes("email"), "Test probe should reflect the current channel draft.");
assert(testProbe.quietHoursEnabled === false, "Test probe should include quiet-hours state.");
assert(missingProbe.eventLabel === "Unknown event", "Missing event probe should use a stable fallback label.");
assert(missingProbe.channels.length === 0, "Missing event probe should not invent delivery channels.");
