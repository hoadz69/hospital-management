import { authForgotPasswordRoutePath } from "../router";
import {
  publicAuthForgotPasswordField,
  publicAuthForgotPasswordSecurityNotes,
  publicAuthForgotPasswordStatusMessage
} from "../components/publicAuthForgotPasswordModel";

authForgotPasswordRoutePath satisfies "/auth/forgot-password";

publicAuthForgotPasswordField satisfies {
  id: string;
  label: string;
  type: "email";
  autocomplete: string;
  placeholder: string;
};

publicAuthForgotPasswordSecurityNotes satisfies ReadonlyArray<string>;
publicAuthForgotPasswordStatusMessage satisfies string;
