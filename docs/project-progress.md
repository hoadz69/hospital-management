# Project Progress - Figma V3 / Full Team Loop

Ngay cap nhat: 2026-05-21

File nay la dashboard tri thuc tien do ngan de moi agent biet dang o frame/slice nao va tinh % khi bao cao sau moi task. Khong thay the `docs/current-task.md` hoac lane plan.

## Reporting Rule

Sau moi task/slice, report bat buoc co:
- **Current Figma frame/slice**: ten frame, node id neu co, route/app.
- **Progress**: so frame/slice Done tren tong tracked, %, con lai %.
- **Evidence**: verify chinh da chay.
- **Next**: frame/slice tiep theo.

Neu frame den tu `temp/figma-v3-missing-frames-spec.md` va chua co node id trong Figma, ghi `Source spec only, no Figma node id yet`.

## Progress Formula

Current tracked project scope = Figma V3 frontend/user-flow frames va runtime FE slices dang duoc full-team loop track trong active docs.

```txt
percent_done = round(done_tracked_items / total_tracked_items * 100, 1)
percent_remaining = 100 - percent_done
```

Backend/platform milestones van duoc track trong `docs/current-task.backend.md` va roadmap rieng; chi cong vao file nay khi co active full-team tracking item ro rang.

## Current Snapshot

| Metric | Value |
|---|---:|
| Total tracked items | 42 |
| Done / Verified | 39 |
| Remaining | 3 |
| Percent done | 92.9% |
| Percent remaining | 7.1% |

Last completed:
- **Frame/slice**: `V3 - Clinic Admin · Notification Preferences`
- **Source**: `temp/figma-v3-missing-frames-spec.md` (Source spec only, no Figma node id yet)
- **Route/app**: `clinic-admin /settings/notifications`
- **Commit**: `949a9e4 feat: add clinic admin notification preferences`
- **Status**: Done/Verified mock visual

Current next candidate:
- **Frame/slice**: `V3 - Clinic Admin · Patient Full Profile Edit`
- **Source**: `temp/figma-v3-missing-frames-spec.md` (Source spec only, no Figma node id yet)
- **Route/app**: `clinic-admin /patients/:id/edit`
- **Status**: Remaining
- **Persistence caveat**: customer-service edit, field-level encryption, and audit log contracts are not wired; frontend must stay UI-only/read-only unless backend/client contracts are opened.

## Tracked Remaining Items

| Item | Source | Target | Status |
|---|---|---|---|
| Clinic Admin Patient Full Profile Edit | `temp/figma-v3-missing-frames-spec.md` | `clinic-admin /patients/:id/edit` | Remaining |
| Owner Admin Tenant Billing Detail | `temp/figma-v3-missing-frames-spec.md` | `owner-admin /owner/tenants/:id/billing` | Remaining |
| Owner Admin Onboarding Wizard | `temp/figma-v3-missing-frames-spec.md` | `owner-admin /owner/tenants/onboard` | Remaining |

## Recently Completed Figma/User-Flow Items

| Item | Source | Target | Status |
|---|---|---|---|
| Clinic Admin Notification Preferences | `temp/figma-v3-missing-frames-spec.md` | `clinic-admin /settings/notifications` | Done/Verified |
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
