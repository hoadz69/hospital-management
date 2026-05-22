import {
  createBuilderShellLayoutState,
  toggleBuilderShellPanel,
  type BuilderShellLayoutState
} from "../components/websiteBuilderShellModel";

const initialState = createBuilderShellLayoutState();
const collapsedSections = toggleBuilderShellPanel(initialState, "sections");
const collapsedProperties = toggleBuilderShellPanel(collapsedSections, "properties");
const expandedSections = toggleBuilderShellPanel(collapsedProperties, "sections");

initialState satisfies BuilderShellLayoutState;
collapsedSections.isSectionRailCollapsed satisfies boolean;
collapsedProperties.isPropertyPanelCollapsed satisfies boolean;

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
