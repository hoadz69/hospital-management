import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import {
  buildHomepageDoctorCards,
  buildHomepageSpecialtyCards,
  homepageBookingSteps,
  homepageFaqItems,
  homepagePaymentPartners,
  homepageTestimonials,
  homepageTrustPartners
} from "../components/publicHomepageV3Model";

declare const services: ClinicService[];
declare const staff: StaffMember[];
declare const settings: WebsiteSettings | undefined;

const specialties = buildHomepageSpecialtyCards(services);
const doctors = buildHomepageDoctorCards(staff, settings);

specialties satisfies ReadonlyArray<{
  id: string;
  icon: string;
  title: string;
  description: string;
  tone: string;
  href: string;
}>;

doctors satisfies ReadonlyArray<{
  id: string;
  name: string;
  specialty: string;
  availability: string;
  href: string;
  bookingHref: string;
}>;

homepageBookingSteps satisfies ReadonlyArray<{ number: string; icon: string; title: string; description: string }>;
homepageTestimonials satisfies ReadonlyArray<{ quote: string; author: string; context: string }>;
homepagePaymentPartners satisfies ReadonlyArray<string>;
homepageFaqItems satisfies ReadonlyArray<{ question: string; answer: string }>;
homepageTrustPartners satisfies ReadonlyArray<string>;
