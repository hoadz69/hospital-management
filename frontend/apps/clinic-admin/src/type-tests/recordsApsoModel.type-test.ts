import {
  buildRecordsApsoSections,
  createRecordsApsoDraft,
  expandRecordsApsoSection,
  type RecordsApsoSection
} from "../components/recordsApsoModel";

const sourceSections = buildRecordsApsoSections();
const draftSections = createRecordsApsoDraft(sourceSections);
const expandedSubjective = expandRecordsApsoSection(draftSections, "subjective");
const unknownExpanded = expandRecordsApsoSection(draftSections, "missing" as never);

draftSections satisfies RecordsApsoSection[];
expandedSubjective satisfies RecordsApsoSection[];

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
