import BillingPage from "../pages/BillingPage.vue";
import { billingRoutePath, clinicAdminChildRoutes } from "../router";

BillingPage satisfies object;
billingRoutePath satisfies "/billing";

type BillingChildRoute = Extract<(typeof clinicAdminChildRoutes)[number], { path: "billing" }>;

declare const billingRoute: BillingChildRoute;

billingRoute.component satisfies typeof BillingPage;
billingRoute.meta.title satisfies string;
billingRoute.meta.subtitle satisfies string;
