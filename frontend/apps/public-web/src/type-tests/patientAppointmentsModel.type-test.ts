import {
  findPatientAppointmentById,
  type PatientAppointmentRow,
  patientAppointmentRows
} from "../components/patientAppointmentsModel";

const upcomingAppointment = findPatientAppointmentById(patientAppointmentRows, "appt-upcoming-01");
const missingAppointment = findPatientAppointmentById(patientAppointmentRows, "appt-missing");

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

const row: PatientAppointmentRow = upcomingAppointment;
assert(row.doctorName === "BS. Nguyen Thanh Lan", "Cloned appointment should satisfy public row type.");
