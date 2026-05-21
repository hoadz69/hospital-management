# Figma/UI Slice Progress - Figma V3 / Full Team Loop

Ngay cap nhat: 2026-05-21

File nay la dashboard tri thuc tien do ngan cho Figma V3/UI/user-flow slice dang duoc track rieng. Day khong phai % hoan thanh toan bo project va khong thay the `docs/current-task.md` hoac lane plan.

## Reporting Rule

Khi owner hoi status/progress/Figma, hoac khi task hoan tat/thay doi tracked UI slice, report nen co:
- **Current Figma frame/slice**: ten frame, node id neu co, route/app.
- **Progress**: so frame/slice Done tren tong tracked, %, con lai %.
- **Evidence**: verify chinh da chay.
- **Next**: frame/slice tiep theo.

Neu frame den tu `temp/figma-v3-missing-frames-spec.md` va chua co node id trong Figma, ghi `Source spec only, no Figma node id yet`.
Neu task khong lien quan UI/Figma va owner khong hoi progress, khong dua muc nay vao final report de tiet kiem token.

## Progress Formula

Current tracked scope = Figma V3 frontend/user-flow frames va runtime FE slices dang duoc full-team loop track trong active docs. Scope nay khong bao gom toan bo backend, DevOps, database, billing, production hardening, security, QA, docs va cac milestone chua dua vao tracker.

```txt
percent_done = round(done_tracked_items / total_tracked_items * 100, 1)
percent_remaining = 100 - percent_done
```

Backend/platform milestones van duoc track trong `docs/current-task.backend.md` va roadmap rieng; chi cong vao file nay khi co active full-team tracking item ro rang.

## Current Snapshot

| Metric | Value |
|---|---:|
| Total tracked items | 42 |
| Done / Verified | 42 |
| Remaining | 0 |
| Percent done | 100.0% |
| Percent remaining | 0.0% |

Last completed:
- **Frame/slice**: `V3 - Owner Admin · Onboarding Wizard`
- **Source**: `temp/figma-v3-missing-frames-spec.md` (Source spec only, no Figma node id yet)
- **Route/app**: `owner-admin /owner/tenants/onboard`
- **Commit**: pending
- **Status**: Done/Verified mock visual

Current next candidate:
- **Frame/slice**: none in current tracked UI scope
- **Status**: Tracked UI/Figma scope complete; next work should be chosen by Lead from backend/platform candidates, final contract sweep, or new owner-approved frames.

## Tracked Remaining Items

| Item | Source | Target | Status |
|---|---|---|---|
| None | - | - | Complete |

## Recently Completed Figma/User-Flow Items

| Item | Source | Target | Status |
|---|---|---|---|
| Owner Admin Onboarding Wizard | `temp/figma-v3-missing-frames-spec.md` | `owner-admin /owner/tenants/onboard` | Done/Verified |
| Owner Admin Tenant Billing Detail | `temp/figma-v3-missing-frames-spec.md` | `owner-admin /clinics/:tenantId/billing` | Done/Verified |
| Clinic Admin Notification Preferences | `temp/figma-v3-missing-frames-spec.md` | `clinic-admin /settings/notifications` | Done/Verified |
| Clinic Admin Patient Full Profile Edit | `temp/figma-v3-missing-frames-spec.md` | `clinic-admin /patients/:patientId/edit` | Done/Verified |
| Patient Portal Mobile | `temp/figma-v3-missing-frames-spec.md` | `public-web patient routes` | Done/Verified |
| Patient Portal Messaging | `temp/figma-v3-missing-frames-spec.md` | `public-web /patient/messages` | Done/Verified |
| Patient Portal Lab Results | `temp/figma-v3-missing-frames-spec.md` | `public-web /patient/lab-results` | Done/Verified |
| Patient Portal Appointment History | `temp/figma-v3-missing-frames-spec.md` | `public-web /patient/appointments` | Done/Verified |
| Patient Portal Dashboard | `temp/figma-v3-missing-frames-spec.md` | `public-web /patient/dashboard` | Done/Verified |
| Public Auth Login/Register/Forgot/OTP | `temp/figma-v3-missing-frames-spec.md` | `public-web /auth/*` | Done/Verified |
| Public Search Results | `temp/figma-v3-missing-frames-spec.md` | `public-web /search` | Done/Verified |
| Clinic Admin Doctor Create/Edit | `temp/figma-v3-missing-frames-spec.md` | `clinic-admin /staff/new`, `/staff/:id/edit` | Done/Verified |
| Clinic Admin V3 core screens | Figma V3 page `65:2` | dashboard, appointments, patients, staff, records, billing, reports, notifications, settings | Done/Verified |
| Public Website V3 core screens | Figma V3 frames `68:*`, `106:*`, `107:*`, `108:*`, `110:*`, `111:*` | public-web routes | Done/Verified |
| Website Builder V3 screens | Figma V3 frames `83:*`, `84:*`, `113:*`, `116:*`, `117:*`, `121:*` | clinic-admin website routes | Done/Verified |

## Update Checklist

When finishing a slice:
1. Move completed item from Remaining to Recently Completed if it is tracked here.
2. Update `Total tracked items`, `Done / Verified`, `Remaining`, `Percent done`, `Percent remaining`.
3. Update `Last completed` and `Current next candidate`.
4. Mention this file in final report under progress.
