import {
  notificationPreferenceChannels,
  notificationPreferenceRows,
  notificationDigestOptions,
  quietHoursPreference,
  defaultDigestMode
} from "../components/notificationPreferencesModel";
import NotificationPreferencesPage from "../pages/NotificationPreferencesPage.vue";
import { clinicAdminChildRoutes, notificationPreferencesRoutePath } from "../router";

notificationPreferencesRoutePath satisfies "/settings/notifications";
NotificationPreferencesPage satisfies object;
notificationPreferenceRows[0].label satisfies string;
notificationPreferenceChannels[0].label satisfies string;
notificationDigestOptions[0].value satisfies string;
defaultDigestMode satisfies "realtime";
quietHoursPreference.start satisfies "22:00";
quietHoursPreference.end satisfies "07:00";

type NotificationPreferencesRoute = Extract<
  (typeof clinicAdminChildRoutes)[number],
  { path: "settings/notifications" }
>;

declare const route: NotificationPreferencesRoute;

route.component satisfies typeof NotificationPreferencesPage;
route.meta.title satisfies string;
route.meta.subtitle satisfies string;
