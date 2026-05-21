import {
  createPublicIdentityClient,
  type CompletePasswordSetupRequest,
  type CompletePasswordSetupResponse,
  type PublicIdentityClient
} from "@clinic-saas/api-client";
import { passwordSetupRoutePath } from "../router";
import { publicIdentityClient } from "../services/publicIdentityClient";

passwordSetupRoutePath satisfies "/password-setup";

const setupRequest = {
  tokenId: "00000000-0000-0000-0000-000000000001",
  token: "raw-token-from-email",
  newPassword: "StrongPassword!2026"
} satisfies CompletePasswordSetupRequest;

const client = createPublicIdentityClient({ baseUrl: "" });
client satisfies PublicIdentityClient;
publicIdentityClient satisfies PublicIdentityClient;

const setupResponse: Promise<CompletePasswordSetupResponse> =
  publicIdentityClient.completePasswordSetup(setupRequest);

setupResponse satisfies Promise<CompletePasswordSetupResponse>;
