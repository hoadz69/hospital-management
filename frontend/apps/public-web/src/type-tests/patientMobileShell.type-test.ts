import type { PatientMobileTabId } from "../components/patientMobileNavModel";
import {
  patientMobileRefreshStatus,
  patientMobileTabs,
  patientMobileUnavailableStatus
} from "../components/patientMobileNavModel";

patientMobileTabs satisfies ReadonlyArray<{
  id: PatientMobileTabId;
  label: string;
  target?: string;
}>;

patientMobileTabs[0].label satisfies "Trang chu";
patientMobileTabs[1].label satisfies "Lich hen";
patientMobileTabs[2].label satisfies "XN";
patientMobileTabs[3].label satisfies "Thuoc";
patientMobileTabs[4].label satisfies "Tai khoan";
patientMobileUnavailableStatus satisfies string;
patientMobileRefreshStatus satisfies string;
