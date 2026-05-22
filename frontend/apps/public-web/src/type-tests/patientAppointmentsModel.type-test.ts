import {
  createPatientAppointmentRatingDraft,
  findPatientAppointmentById,
  recordPatientAppointmentRating,
  type PatientAppointmentRatingDraft,
  type PatientAppointmentRow,
  patientAppointmentRows
} from "../components/patientAppointmentsModel";

const upcomingAppointment = findPatientAppointmentById(patientAppointmentRows, "appt-upcoming-01");
const missingAppointment = findPatientAppointmentById(patientAppointmentRows, "appt-missing");
const ratingDraft = createPatientAppointmentRatingDraft(patientAppointmentRows, "appt-done-01");
const missingRatingDraft = createPatientAppointmentRatingDraft(patientAppointmentRows, "appt-missing");
const submittedRatingDraft = ratingDraft ? recordPatientAppointmentRating(ratingDraft, 4) : null;
const clampedRatingDraft = ratingDraft ? recordPatientAppointmentRating(ratingDraft, 9) : null;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(upcomingAppointment !== null, "Appointment detail lookup should return a row.");

upcomingAppointment.statusGroup satisfies "upcoming" | "done" | "cancelled";
upcomingAppointment.actions satisfies ReadonlyArray<"detail" | "rebook" | "rate">;

assert(upcomingAppointment?.id === "appt-upcoming-01", "Appointment detail lookup should find by id.");
assert(upcomingAppointment?.service === "Tai kham noi tong quat", "Appointment detail should preserve service.");
assert(upcomingAppointment !== patientAppointmentRows[0], "Appointment detail lookup should clone the source row.");
assert(upcomingAppointment?.actions !== patientAppointmentRows[0].actions, "Appointment detail actions should be cloned.");
assert(missingAppointment === null, "Unknown appointment id should return null.");
assert(ratingDraft !== null, "Rating draft should be created for an existing appointment.");
assert(ratingDraft?.appointmentId === "appt-done-01", "Rating draft should preserve appointment id.");
assert(ratingDraft?.score === 5, "Rating draft should default to five stars.");
assert(submittedRatingDraft?.score === 4, "Rating draft should record selected score.");
assert(submittedRatingDraft?.submitted === true, "Rating draft should mark local submit state.");
assert(clampedRatingDraft?.score === 5, "Rating score should be clamped to the supported range.");
assert(missingRatingDraft === null, "Unknown appointment id should not create a rating draft.");

const row: PatientAppointmentRow = upcomingAppointment;
assert(row.doctorName === "BS. Nguyen Thanh Lan", "Cloned appointment should satisfy public row type.");

const rating: PatientAppointmentRatingDraft = ratingDraft;
assert(rating.service === "Kham tong quat", "Rating draft should satisfy public rating draft type.");
