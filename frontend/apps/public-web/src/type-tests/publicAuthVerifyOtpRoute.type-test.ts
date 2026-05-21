import { authVerifyOtpRoutePath } from "../router";
import {
  publicAuthVerifyOtpActions,
  publicAuthVerifyOtpDigits,
  publicAuthVerifyOtpRecipient,
  publicAuthVerifyOtpStatusMessages
} from "../components/publicAuthVerifyOtpModel";

authVerifyOtpRoutePath satisfies "/auth/verify-otp";

publicAuthVerifyOtpRecipient satisfies string;
publicAuthVerifyOtpDigits satisfies readonly [string, string, string, string, string, string];
publicAuthVerifyOtpActions satisfies ReadonlyArray<{
  id: string;
  label: string;
  helper: string;
}>;
publicAuthVerifyOtpStatusMessages satisfies {
  confirm: string;
  resend: string;
  email: string;
};
