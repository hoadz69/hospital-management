import { patientAppointmentsRoutePath } from "../router";
import {
  patientAppointmentFilters,
  patientAppointmentRebookTarget,
  patientAppointmentRows,
  patientAppointmentUnavailableStatus
} from "../components/patientAppointmentsModel";

patientAppointmentsRoutePath satisfies "/patient/appointments";
patientAppointmentRebookTarget satisfies "/booking";

patientAppointmentFilters satisfies ReadonlyArray<{ id: string; label: string }>;
patientAppointmentRows satisfies ReadonlyArray<{
  id: string;
  date: string;
  time: string;
  doctorName: string;
  doctorInitials: string;
  service: string;
  status: string;
  statusGroup: "upcoming" | "done" | "cancelled";
  actions: ReadonlyArray<"detail" | "rebook" | "rate">;
}>;
patientAppointmentUnavailableStatus satisfies string;
