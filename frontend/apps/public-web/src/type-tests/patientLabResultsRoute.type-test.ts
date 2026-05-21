import { patientLabResultsRoutePath } from "../router";
import {
  patientLabResultRows,
  patientLabResultStatusLabels,
  patientLabResultUnavailableStatus,
  patientLabResultsNotificationNote
} from "../components/patientLabResultsModel";

patientLabResultsRoutePath satisfies "/patient/lab-results";

patientLabResultRows satisfies ReadonlyArray<{
  id: string;
  name: string;
  date: string;
  orderingDoctor: string;
  status: "normal" | "abnormal" | "pending";
  unread: boolean;
  values: ReadonlyArray<{ label: string; value: string; reference: string }>;
  notes: string;
}>;
patientLabResultStatusLabels satisfies Record<"normal" | "abnormal" | "pending", string>;
patientLabResultsNotificationNote satisfies string;
patientLabResultUnavailableStatus satisfies string;
