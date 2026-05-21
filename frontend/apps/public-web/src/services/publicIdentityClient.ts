import { createPublicIdentityClient } from "@clinic-saas/api-client";

export const publicIdentityClient = createPublicIdentityClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL ?? ""
});
