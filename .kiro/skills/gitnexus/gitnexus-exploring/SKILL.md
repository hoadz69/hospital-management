---
name: gitnexus-exploring
description: "Use when the user asks how code works, wants to understand architecture, trace execution flows, or explore unfamiliar parts of the codebase. Examples: \"How does X work?\", \"What calls this function?\", \"Show me the auth flow\""
---

# Exploring Codebases with GitNexus

## When to Use

- "How does authentication work?"
- "What's the project structure?"
- "Show me the main components"
- "Where is the database logic?"
- Understanding code you haven't seen before

## Workflow

```
1. READ gitnexus://repo/hospital-management/context     → Codebase overview, check staleness
2. gitnexus_query({query: "<what you want to understand>"})  → Find related execution flows
3. gitnexus_context({name: "<symbol>"})                 → Deep dive on specific symbol
4. READ gitnexus://repo/hospital-management/process/{name}   → Trace full execution flow
```

> If step 1 says "Index is stale" → run `npx gitnexus analyze` in terminal.

## Checklist

```
- [ ] READ gitnexus://repo/hospital-management/context
- [ ] gitnexus_query for the concept you want to understand
- [ ] Review returned processes (execution flows)
- [ ] gitnexus_context on key symbols for callers/callees
- [ ] READ process resource for full execution traces
- [ ] Read source files for implementation details
```

## Resources

| Resource                                | What you get                                            |
| --------------------------------------- | ------------------------------------------------------- |
| `gitnexus://repo/hospital-management/context`        | Stats, staleness warning (~150 tokens)                  |
| `gitnexus://repo/hospital-management/clusters`       | All functional areas with cohesion scores (~300 tokens) |
| `gitnexus://repo/hospital-management/cluster/{name}` | Area members with file paths (~500 tokens)              |
| `gitnexus://repo/hospital-management/process/{name}` | Step-by-step execution trace (~200 tokens)              |

## Tools

**gitnexus_query** — find execution flows related to a concept:

```
gitnexus_query({query: "tenant isolation"})
→ Processes: TenantResolutionFlow, TenantContextMiddleware
→ Symbols grouped by flow with file locations
```

**gitnexus_context** — 360-degree view of a symbol:

```
gitnexus_context({name: "TenantContext"})
→ Incoming calls: TenantMiddleware, TenantResolver
→ Outgoing calls: GetTenantById, ValidateTenantAccess
→ Processes: TenantResolutionFlow (step 2/5)
```

## Example: "How does tenant resolution work?"

```
1. READ gitnexus://repo/hospital-management/context  → 4529 symbols, 265 processes
2. gitnexus_query({query: "tenant resolution domain"})
   → TenantResolutionFlow: resolveTenant → validateDomain → getTenantConfig
3. gitnexus_context({name: "resolveTenant"})
   → Incoming: TenantMiddleware, PublicWebsiteHandler
   → Outgoing: validateDomain, getTenantConfig, cacheTenantContext
4. Read backend/services/tenant-service/... for implementation details
```
