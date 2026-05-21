import type { StaffMember } from "@clinic-saas/shared-types";
import { doctorProfileRoutePath } from "../router";
import {
  buildPublicDoctorProfile,
  findPublicDoctorById,
  publicDoctorProfileTabs,
  publicDoctorScheduleDays
} from "../components/publicDoctorProfileModel";

declare const staff: StaffMember[];
declare const doctor: StaffMember;

doctorProfileRoutePath satisfies "/doctors/:doctorId";

const found = findPublicDoctorById(staff, "doctor-id");
found satisfies StaffMember | null;

const profile = buildPublicDoctorProfile(doctor);
profile satisfies {
  id: string;
  name: string;
  title: string;
  specialty: string;
  rating: string;
  reviewCount: number;
  bookingHref: string;
  bio: string;
  facts: ReadonlyArray<{ label: string; value: string }>;
  focusAreas: ReadonlyArray<string>;
};

publicDoctorProfileTabs satisfies ReadonlyArray<string>;
publicDoctorScheduleDays satisfies ReadonlyArray<{ label: string; date: string; slots: ReadonlyArray<string> }>;
