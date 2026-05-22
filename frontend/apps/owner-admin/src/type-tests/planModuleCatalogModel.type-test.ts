import type { OwnerPlanBulkChangeRequest, OwnerTenantPlanAssignment } from "@clinic-saas/shared-types";
import {
  buildOwnerPlanBulkChangeRequest,
  getChangedSelectedTenantIds,
  getBulkChangeTargetPlanState,
  shouldReloadPlanAssignmentsAfterBulkChange
} from "../components/planModuleCatalogModel";

const assignments: OwnerTenantPlanAssignment[] = [
  {
    id: "1f0b7245-8ab1-4a4c-a14f-8ab3ef5e84c1",
    slug: "clinic-a",
    currentPlan: "starter",
    currentPlanName: "Starter",
    currentMrr: 99,
    nextRenewal: "01/06/2026",
    selected: true,
    targetPlan: "growth"
  },
  {
    id: "d8a35d88-308e-42de-a6e4-9e8fc24c7a42",
    slug: "clinic-b",
    currentPlan: "premium",
    currentPlanName: "Premium",
    currentMrr: 399,
    nextRenewal: "01/06/2026",
    selected: true,
    targetPlan: "growth"
  }
];

const changedWithNoopSelection: OwnerTenantPlanAssignment[] = [
  ...assignments.slice(0, 1),
  {
    id: "0b83fc4f-97c0-4c3a-8ea7-8f669ab70cb1",
    slug: "clinic-c",
    currentPlan: "premium",
    currentPlanName: "Premium",
    currentMrr: 399,
    nextRenewal: "01/06/2026",
    selected: true,
    targetPlan: "premium"
  }
];

const targetState = getBulkChangeTargetPlanState(assignments);
const request = buildOwnerPlanBulkChangeRequest(assignments, "Owner Admin plan change smoke.");
const changedTenantIds = getChangedSelectedTenantIds(assignments);
const changedWithNoopState = getBulkChangeTargetPlanState(changedWithNoopSelection);
const changedWithNoopRequest = buildOwnerPlanBulkChangeRequest(
  changedWithNoopSelection,
  "Owner Admin plan change smoke."
);
const shouldReload = shouldReloadPlanAssignmentsAfterBulkChange({
  changedCount: 2,
  mrrDiff: 400,
  status: "accepted-db",
  message: "2 tenant plan changes persisted for next renewal.",
  effectiveAt: "next_renewal",
  auditReason: "Owner Admin plan change smoke."
});

targetState.canSubmit satisfies boolean;
targetState.message satisfies string;
targetState.targetPlan satisfies "starter" | "growth" | "premium" | null;
request satisfies OwnerPlanBulkChangeRequest | null;
changedTenantIds satisfies string[];
changedWithNoopState.canSubmit satisfies boolean;
changedWithNoopRequest satisfies OwnerPlanBulkChangeRequest | null;
shouldReload satisfies boolean;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(changedWithNoopState.canSubmit, "No-op selected rows must not block a valid changed target plan.");
assert(changedWithNoopRequest !== null, "Changed request should be built when at least one selected tenant changes.");
assert(changedWithNoopRequest.selectedTenantIds.length === 1, "Request must only include changed selected tenant ids.");
assert(
  changedWithNoopRequest.selectedTenantIds[0] === assignments[0]?.id,
  "Request should keep the changed tenant id and drop no-op tenant ids."
);
