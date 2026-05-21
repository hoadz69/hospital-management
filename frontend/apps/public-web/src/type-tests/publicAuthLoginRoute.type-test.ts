import { authLoginRoutePath } from "../router";
import {
  publicAuthLoginFormFields,
  publicAuthLoginTrustMetrics,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";

authLoginRoutePath satisfies "/auth/login";

publicAuthLoginFormFields satisfies ReadonlyArray<{
  id: string;
  label: string;
  type: "email" | "password";
  autocomplete: string;
}>;

publicAuthLoginTrustMetrics satisfies ReadonlyArray<{ label: string; value: string }>;
publicAuthRoleRedirectNote satisfies string;
