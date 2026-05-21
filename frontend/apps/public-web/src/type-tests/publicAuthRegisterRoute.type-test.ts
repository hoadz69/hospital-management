import { authRegisterRoutePath } from "../router";
import {
  publicAuthRegisterFields,
  publicAuthRegisterPlanChip,
  publicAuthRegisterTrustNotes
} from "../components/publicAuthRegisterModel";

authRegisterRoutePath satisfies "/auth/register";

publicAuthRegisterFields satisfies ReadonlyArray<{
  id: string;
  label: string;
  type: "text" | "email" | "tel" | "password";
  required: boolean;
  autocomplete: string;
}>;

publicAuthRegisterPlanChip satisfies string;
publicAuthRegisterTrustNotes satisfies ReadonlyArray<string>;
