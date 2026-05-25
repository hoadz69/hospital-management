import {
  buildRecordsApsoSections,
  createRecordsAttachmentPreviewDraft,
  createRecordsEprescribeDraft,
  createRecordsApsoDraft,
  expandRecordsApsoSection,
  recordsApsoAttachments,
  visitContext,
  type RecordsAttachmentPreviewDraft,
  type RecordsEprescribeDraft,
  type RecordsApsoSection
} from "../components/recordsApsoModel";

const sourceSections = buildRecordsApsoSections();
const draftSections = createRecordsApsoDraft(sourceSections);
const expandedSubjective = expandRecordsApsoSection(draftSections, "subjective");
const unknownExpanded = expandRecordsApsoSection(draftSections, "missing" as never);
const planSection = draftSections.find((section) => section.key === "plan");
const eprescribeDraft = createRecordsEprescribeDraft(planSection, recordsApsoAttachments, visitContext);
const attachmentPreviewDraft = createRecordsAttachmentPreviewDraft("ecg", recordsApsoAttachments, visitContext);

draftSections satisfies RecordsApsoSection[];
expandedSubjective satisfies RecordsApsoSection[];
eprescribeDraft satisfies RecordsEprescribeDraft | null;
attachmentPreviewDraft satisfies RecordsAttachmentPreviewDraft | null;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

const sourceSubjective = sourceSections.find((section) => section.key === "subjective");
const draftSubjective = draftSections.find((section) => section.key === "subjective");
const expandedSubjectiveSection = expandedSubjective.find((section) => section.key === "subjective");

assert(draftSections !== sourceSections, "APSO draft should clone the source section array.");
assert(draftSections[0] !== sourceSections[0], "APSO draft should clone each section row.");
assert(sourceSubjective?.collapsed === true, "Source subjective section should start collapsed.");
assert(draftSubjective?.collapsed === true, "Draft subjective section should start collapsed.");
assert(expandedSubjective !== draftSections, "Expanding APSO section should return a new draft array.");
assert(expandedSubjectiveSection?.collapsed === false, "Expanded subjective section should become visible.");
assert(expandedSubjectiveSection?.body && expandedSubjectiveSection.body.length > 0, "Expanded subjective section should carry local body copy.");
assert(draftSubjective?.collapsed === true, "Expanding APSO section should not mutate the previous draft.");
assert(
  unknownExpanded.every((section, index) => section.collapsed === draftSections[index].collapsed),
  "Unknown APSO section key should keep collapsed state unchanged."
);
assert(eprescribeDraft !== null, "Plan section should create an e-Prescribe local draft.");
assert(eprescribeDraft.sourceSectionKey === "plan", "e-Prescribe draft should point to the Plan section.");
assert(eprescribeDraft.patient === visitContext.patient, "e-Prescribe draft should keep patient context.");
assert(eprescribeDraft.attachmentCount === recordsApsoAttachments.length, "e-Prescribe draft should summarize attached evidence.");
assert(
  eprescribeDraft.statusMessage.includes("chua goi EMR/e-prescribe API"),
  "e-Prescribe draft should keep backend handoff explicit."
);
assert(
  createRecordsEprescribeDraft(undefined, recordsApsoAttachments, visitContext) === null,
  "Missing plan section should not invent an e-Prescribe draft."
);
assert(attachmentPreviewDraft !== null, "Known APSO attachment should create a preview draft.");
assert(attachmentPreviewDraft.attachmentId === "ecg", "Attachment preview draft should keep selected attachment id.");
assert(attachmentPreviewDraft.fileName === "ECG_2026-05-10.pdf", "Attachment preview draft should expose the selected file name.");
assert(attachmentPreviewDraft.patient === visitContext.patient, "Attachment preview draft should keep patient context.");
assert(
  attachmentPreviewDraft.statusMessage.includes("chua goi file download API"),
  "Attachment preview draft should keep download/audit backend handoff explicit."
);
assert(
  createRecordsAttachmentPreviewDraft("missing", recordsApsoAttachments, visitContext) === null,
  "Unknown APSO attachment should not invent a preview draft."
);
