---
name: gitnexus-debugging
description: "Use when the user is debugging a bug, tracing an error, or asking why something fails. Examples: \"Why is X failing?\", \"Where does this error come from?\", \"Trace this bug\""
---

# Debugging with GitNexus

## When to Use

- "Why is this function failing?"
- "Trace where this error comes from"
- "Who calls this method?"
- "This endpoint returns 500"
- Investigating bugs, errors, or unexpected behavior

## Workflow

```
1. gitnexus_query({query: "<error or symptom>"})            → Find related execution flows
2. gitnexus_context({name: "<suspect>"})                    → See callers/callees/processes
3. READ gitnexus://repo/hospital-management/process/{name}  → Trace execution flow
4. gitnexus_cypher({query: "MATCH path..."})                → Custom traces if needed
```

> If "Index is stale" → run `npx gitnexus analyze` in terminal.

## Checklist

```
- [ ] Understand the symptom (error message, unexpected behavior)
- [ ] gitnexus_query for error text or related code
- [ ] Identify the suspect function from returned processes
- [ ] gitnexus_context to see callers and callees
- [ ] Trace execution flow via process resource if applicable
- [ ] gitnexus_cypher for custom call chain traces if needed
- [ ] Read source files to confirm root cause
```

## Debugging Patterns

| Symptom              | GitNexus Approach                                          |
| -------------------- | ---------------------------------------------------------- |
| Error message        | `gitnexus_query` for error text → `context` on throw sites |
| Wrong return value   | `context` on the function → trace callees for data flow    |
| Tenant isolation bug | `context` on tenant middleware → check all callers         |
| Recent regression    | `detect_changes` to see what your changes affect           |
| 500 on API endpoint  | `query` for endpoint name → `context` on handler           |

## Tools

**gitnexus_query** — find code related to error:

```
gitnexus_query({query: "tenant context missing error"})
→ Processes: TenantResolutionFlow, TenantValidationFlow
→ Symbols: validateTenantContext, TenantMiddleware, TenantContextException
```

**gitnexus_context** — full context for a suspect:

```
gitnexus_context({name: "validateTenantContext"})
→ Incoming calls: TenantMiddleware, BookingHandler
→ Outgoing calls: getTenantById, checkTenantStatus
→ Processes: TenantResolutionFlow (step 3/7)
```

**gitnexus_cypher** — custom call chain traces:

```cypher
MATCH path = (a)-[:CodeRelation {type: 'CALLS'}*1..2]->(b:Function {name: "validateTenantContext"})
RETURN [n IN nodes(path) | n.name] AS chain
```

## Example: "Booking endpoint returns 403 for valid tenant"

```
1. gitnexus_query({query: "booking tenant authorization"})
   → Processes: BookingFlow, TenantAuthorizationFlow
   → Symbols: validateBookingAccess, checkTenantPermission

2. gitnexus_context({name: "validateBookingAccess"})
   → Outgoing calls: getTenantContext, checkTenantStatus

3. READ gitnexus://repo/hospital-management/process/BookingFlow
   → Step 2: validateBookingAccess → calls getTenantContext

4. Root cause: getTenantContext returns null when subdomain header missing
```
