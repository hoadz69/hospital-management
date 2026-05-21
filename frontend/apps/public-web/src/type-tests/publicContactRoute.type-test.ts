import type { WebsiteSettings } from "@clinic-saas/shared-types";
import { contactRoutePath } from "../router";
import {
  buildPublicContactInfo,
  publicContactFormFields,
  publicContactHours,
  publicContactParkingNote
} from "../components/publicContactV3Model";

declare const settings: WebsiteSettings | undefined;

contactRoutePath satisfies "/contact";

const info = buildPublicContactInfo(settings);

info satisfies {
  address: string;
  phone: string;
  email: string;
  mapUrl: string;
};

publicContactHours satisfies ReadonlyArray<{ label: string; value: string }>;
publicContactFormFields satisfies ReadonlyArray<{ id: string; label: string; placeholder: string; required: boolean }>;
publicContactParkingNote satisfies string;
