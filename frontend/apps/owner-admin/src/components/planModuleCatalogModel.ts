import type {
  OwnerPlanBulkChangeRequest,
  OwnerPlanBulkChangeResponse,
  OwnerTenantPlanAssignment,
  TenantPlanCode
} from "@clinic-saas/shared-types";

export type BulkChangeTargetPlanState = {
  selectedCount: number;
  changedCount: number;
  targetPlan: TenantPlanCode | null;
  canSubmit: boolean;
  message: string;
};

function selectedAssignments(assignments: OwnerTenantPlanAssignment[]) {
  return assignments.filter((assignment) => assignment.selected);
}

function changedSelectedAssignments(assignments: OwnerTenantPlanAssignment[]) {
  return selectedAssignments(assignments).filter((assignment) => assignment.currentPlan !== assignment.targetPlan);
}

export function getChangedSelectedTenantIds(assignments: OwnerTenantPlanAssignment[]): string[] {
  return changedSelectedAssignments(assignments).map((assignment) => assignment.id);
}

export function getBulkChangeTargetPlanState(assignments: OwnerTenantPlanAssignment[]): BulkChangeTargetPlanState {
  const selected = selectedAssignments(assignments);

  if (selected.length === 0) {
    return {
      selectedCount: 0,
      changedCount: 0,
      targetPlan: null,
      canSubmit: false,
      message: "Chua chon tenant nao de doi goi."
    };
  }

  const changed = changedSelectedAssignments(assignments);

  if (changed.length === 0) {
    return {
      selectedCount: selected.length,
      changedCount: 0,
      targetPlan: null,
      canSubmit: false,
      message: "Chon it nhat mot tenant co target plan khac current plan."
    };
  }

  const targetPlans = Array.from(new Set(changed.map((assignment) => assignment.targetPlan)));

  if (targetPlans.length > 1) {
    return {
      selectedCount: selected.length,
      changedCount: changed.length,
      targetPlan: null,
      canSubmit: false,
      message: "Chon cung mot goi dich cho cac tenant da tick; API bulk-change chi nhan mot targetPlan."
    };
  }

  const targetPlan = targetPlans[0] ?? null;
  const changedCount = changed.length;

  return {
    selectedCount: selected.length,
    changedCount,
    targetPlan,
    canSubmit: targetPlan !== null,
    message: `${changedCount}/${selected.length} tenant se doi goi · effective next renewal · target plan ${targetPlan ?? "unknown"}.`
  };
}

export function buildOwnerPlanBulkChangeRequest(
  assignments: OwnerTenantPlanAssignment[],
  auditReason: string
): OwnerPlanBulkChangeRequest | null {
  const state = getBulkChangeTargetPlanState(assignments);

  if (!state.canSubmit || state.targetPlan === null) {
    return null;
  }

  return {
    selectedTenantIds: getChangedSelectedTenantIds(assignments),
    targetPlan: state.targetPlan,
    effectiveAt: "next_renewal",
    auditReason
  };
}

export function shouldReloadPlanAssignmentsAfterBulkChange(response: OwnerPlanBulkChangeResponse): boolean {
  return response.changedCount > 0 && response.status !== "noop";
}
