import {
  getDefaultSupportedTemplateApplyMode,
  getSupportedTemplateApplyModes
} from "../components/templateApplyModesDialogModel";

const styleOnlyModes = getSupportedTemplateApplyModes(["style-only"]);
const contentOnlyModes = getSupportedTemplateApplyModes(["content-only"]);
const fallbackModes = getSupportedTemplateApplyModes(["unknown-mode"]);

styleOnlyModes[0].id satisfies "full" | "style" | "content";

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(styleOnlyModes.length === 1, "Style-only template should expose one supported mode.");
assert(styleOnlyModes[0].id === "style", "style-only registry mode should map to dialog style mode.");
assert(contentOnlyModes.length === 1, "Content-only template should expose one supported mode.");
assert(contentOnlyModes[0].id === "content", "content-only registry mode should map to dialog content mode.");
assert(fallbackModes.length === 1, "Unknown supportedModes should fall back to the safe style mode.");
assert(
  getDefaultSupportedTemplateApplyMode(["content-only"]) === "content",
  "Default selected mode should use the first supported mode for this template."
);
