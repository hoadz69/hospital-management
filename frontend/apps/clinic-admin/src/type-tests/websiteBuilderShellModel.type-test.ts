import {
  builderSections,
  createBuilderSectionVisibilityDraft,
  createBuilderShellLayoutState,
  getVisibleBuilderSectionIds,
  toggleBuilderSectionVisibility,
  toggleBuilderShellPanel,
  type BuilderSection,
  type BuilderSectionId,
  type BuilderShellLayoutState
} from "../components/websiteBuilderShellModel";

const initialState = createBuilderShellLayoutState();
const collapsedSections = toggleBuilderShellPanel(initialState, "sections");
const collapsedProperties = toggleBuilderShellPanel(collapsedSections, "properties");
const expandedSections = toggleBuilderShellPanel(collapsedProperties, "sections");

initialState satisfies BuilderShellLayoutState;
collapsedSections.isSectionRailCollapsed satisfies boolean;
collapsedProperties.isPropertyPanelCollapsed satisfies boolean;

const visibilityDraft = createBuilderSectionVisibilityDraft(builderSections);
const hiddenHeroSections = toggleBuilderSectionVisibility(visibilityDraft, "hero");
const unknownToggleSections = toggleBuilderSectionVisibility(visibilityDraft, "footer-missing" as never);
const visibleSectionIds = getVisibleBuilderSectionIds(hiddenHeroSections);

visibilityDraft satisfies BuilderSection[];
hiddenHeroSections satisfies BuilderSection[];
visibleSectionIds satisfies BuilderSectionId[];

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(initialState.isSectionRailCollapsed === false, "Sections rail should start expanded.");
assert(initialState.isPropertyPanelCollapsed === false, "Properties panel should start expanded.");
assert(collapsedSections !== initialState, "Toggling a panel should return a new layout state.");
assert(collapsedSections.isSectionRailCollapsed === true, "Sections rail toggle should collapse sections.");
assert(collapsedSections.isPropertyPanelCollapsed === false, "Sections rail toggle should not affect properties.");
assert(collapsedProperties.isPropertyPanelCollapsed === true, "Properties toggle should collapse properties.");
assert(expandedSections.isSectionRailCollapsed === false, "Second sections toggle should expand sections again.");
assert(visibilityDraft !== builderSections, "Visibility draft should clone the source sections.");
assert(visibilityDraft[0] !== builderSections[0], "Visibility draft should clone each section row.");
assert(builderSections[0].isVisible === true, "Source builder section fixture should remain visible.");
assert(hiddenHeroSections !== visibilityDraft, "Visibility toggle should return a new section draft.");
assert(hiddenHeroSections[0].isVisible === false, "Visibility toggle should hide the selected section.");
assert(visibilityDraft[0].isVisible === true, "Visibility toggle should not mutate the previous draft.");
assert(hiddenHeroSections[1].isVisible === visibilityDraft[1].isVisible, "Visibility toggle should not affect other sections.");
assert(unknownToggleSections.every((section, index) => section.isVisible === visibilityDraft[index].isVisible), "Unknown section id should leave visibility unchanged.");
assert(!visibleSectionIds.includes("hero"), "Hidden section should not be included in visible preview ids.");
assert(visibleSectionIds[0] === "slider", "Visible section ids should preserve source order after hiding the first section.");
