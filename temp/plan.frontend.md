# Kế Hoạch Frontend - Active Plan

Ngày cập nhật: 2026-05-26

File này chỉ giữ plan frontend đang hoạt động để resume nhanh. Lý do cleanup/token và backlog dài nằm ở `temp/codex-token-workflow-audit.md`. History lạnh nằm ở `docs/archive/frontend-history-2026-05.md` và `temp/archive/plan.frontend.history.md`.

## Current Active Slice

**FE-CAT-STAFF-SCHEDULE-AUDIT-WIRE-01 — Implemented/source-local/no-test.**

Goal:
- Gửi `auditReason/requestedBy` rõ ràng từ Clinic Admin khi lưu staff weekly schedule, doctor form schedule, và service-doctor assignment qua Catalog staff schedule API hiện có.

Scope:
- `frontend/packages/shared-types/src/catalog.ts`
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- `frontend/apps/clinic-admin/src/pages/DoctorFormPage.vue`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `frontend/apps/clinic-admin/src/components/doctorFormModel.ts`
- `frontend/apps/clinic-admin/src/components/servicesPricingEditorModel.ts`
- `frontend/apps/clinic-admin/src/type-tests/clinicOperationsClient.type-test.ts`

Acceptance:
- `UpdateStaffScheduleRequest` giữ tương thích cũ và thêm optional `auditReason/requestedBy`.
- Shared API client forward hai field mới đến route Catalog staff schedule hiện có.
- Staff page, Doctor Form create/update, và Services doctor assignment save đều truyền audit metadata rõ ràng.
- Mock fallback, tenant context ở client layer, và layout hiện tại không đổi.

Verify:
```txt
GitNexus impact LOW for StaffPage.saveSchedule, createDoctorStaffScheduleRequest, buildStaffServiceAssignmentRequest, saveDoctorAssignments.
GitNexus impact HIGH for shared createClinicOperationsApiClient was reviewed; change is additive request-body forwarding only.
git diff --check PASS with LF/CRLF warnings only.
gitnexus detect-changes --scope all MEDIUM due shared FE client public patient flows plus expected clinic-admin schedule callers.
```

Skipped by instruction:
- `npm run typecheck`
- `npm run build`
- browser smoke
- runtime API smoke
- FE/BE tests

## Current State

- Public Patient Dashboard/Appointments đã đọc action audit history qua Customer/Booking contracts.
- Clinic Admin Staff schedule audit reason, Notification Preferences, Template Library apply, Owner Billing refund ledger, Patient profile-access audit, Appointments detail/status audit timeline đều đã có wiring source-local theo current-task.
- Các slice FE gần nhất đều đang ở trạng thái source-local/no-test theo owner override.

## Frontend Rules For Current Goal

- Không tạo thêm FE-only local draft cards mặc định.
- Không chạy `npm run typecheck`, `npm run build`, browser smoke hoặc runtime API smoke trong no-test override.
- Khi có FE slice mới, vẫn phải giữ API fallback/mock hiện có, tenant context ở API client layer, và không thay layout Figma bằng harness tạm.
- FE docs/handoff chỉ cập nhật delta ngắn sau khi có source-local slice xong.

## Allowed Next FE Work

| Priority | Candidate | Trigger |
|---:|---|---|
| 1 | Runtime/UI smoke các wiring đã có | Chỉ khi owner bỏ no-test override và runtime seed/migration đã sẵn. |
| 2 | Visual/Figma correction | Chỉ khi owner yêu cầu visual QA/Figma hoặc có lỗi UI cụ thể. |
| 3 | Next backend-contract wiring | Chỉ sau khi backend/API persistence slice mới hoàn tất. |

## Blockers / Caveats

- FE typecheck/build/browser smoke đang bị skip theo owner no-test instruction.
- Runtime smoke cần migration/seed data tương ứng cho Booking/Customer/Billing/Notification/Template.
- Không push. Chỉ commit khi owner yêu cầu rõ; hiện owner đã yêu cầu commit sau một lượt Full Team.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
- Token/workflow audit and long backlog rationale: `temp/codex-token-workflow-audit.md`
