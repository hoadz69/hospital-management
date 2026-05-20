import { createPublicWebsiteClient, type PublicWebsiteClientOptions } from "../services/publicWebsiteClient";
import DoctorsPage from "../pages/DoctorsPage.vue";
import { doctorsRoutePath, router } from "../router";

const doctorsPath: "/doctors" = doctorsRoutePath;
const routeExists = router.getRoutes().some((route) => route.path === doctorsPath);

const client = createPublicWebsiteClient({
  baseUrl: "http://localhost:5173",
  tenantDomain: "0123456789abcdef0123456789abcdef.clinicos.local",
  mode: "real",
  fallbackToMock: false
} satisfies PublicWebsiteClientOptions);

const staffResult = client.listStaff();

void DoctorsPage;
void routeExists;
void staffResult;
