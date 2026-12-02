# P01 gaps

Baseline: commit 4b931387ccd4a67a0b33205b2f9ae31b4a943ddd (branch p01-scope-accounts-assets). Discussion: #2.
Repomix: repomix-p01-final.xml, SHA-256 3816C044359CC05DA85E9F5A45E70F76041155808EAF140E45EF9C156F541369.

## P01-G01 - No administration UI (deferred by maintainer to post-P11 review)
- Capability: customer accounts and details; sites and their equipment; asset registry, details, location/status history and permitted actions; access-grant administration; audit visibility; technician/team administration.
- Category: UI/UX. Priority: Medium. Status: DEFERRED.
- Current behavior: only the P00 System status page exists. All P01 functionality is reachable by API only.
- Expected improvement: task-oriented screens following 05_UI_AND_WORKSPACES.md, using existing backend contracts, respecting tenant and role boundaries, no business rules duplicated in the frontend. Reference: Project 03 UI reference pack (illustrative only).
- Evidence: discussion #2 (UI/UX assessment, phase-placement proposal, maintainer decision to retain P00-P11 and defer Options A and B).
- Preserved proposal: Option A (technician/team directory and dispatch stay in P04; separate bounded administration slice in an earlier phase); Option B (one bounded slice after P02: customers, sites, assets with history and move/retire, audit viewer, grant viewer with revoke, plus the APIs in P01-G02); Option C (admin-tool only). Recommended at the time: B. NOT to be implemented now.

## P01-G02 - Missing APIs (data model only)
- Capability: customer account create/read/update; site create/read/update; technician and team create/read; team membership; role-grant list and create; asset external-reference add.
- Category: API. Priority: High (blocks any administration screen). Status: DEFERRED.
- Current behavior: tables exist; rows are created only by the dev-only seed fixture. Exposed APIs: asset create/read/list/history/move/retire, audit read, grant revoke.
- Expected improvement: scoped endpoints reusing the existing tenant/customer/site checks and audit.
- Evidence: discussion #2 API-coverage correction.
- Proposed correction: deliver with the future administration slice.

## P01-G03 - Technician-scope grants give no asset access
- Category: business workflow. Priority: Medium. Status: OPEN.
- Current behavior: ScopeType.Technician grants are stored, but the P01 access check grants access only by tenant, customer and site scope. Deny-by-default.
- Expected improvement: technician access derived from assignments (P04/P05).
- Proposed correction: revisit in P04/P05 when assignment data exists.

## P01-G04 - Development identity trusts a request header
- Category: security (deployment gate). Priority: High before any deployment. Status: DEFERRED (approved: application-managed development identity behind a replaceable abstraction).
- Current behavior: DevIdentityProvider reads the X-Dev-User header. Tenant and roles are always resolved server-side from stored grants, never from the client.
- Expected improvement: replace with an enterprise identity provider (OIDC, e.g. Microsoft Entra ID) before customer deployment.
- Proposed correction: required before deployment readiness.

## P01-G05 - Seed/reset endpoint gate
- Category: other (hardening). Priority: Medium. Status: OPEN until the seed-endpoint-off test result is recorded.
- Current behavior: /api/v1/dev/seed (including a reset that truncates tables) exists only when the FS_DEV_SEED=1 environment variable is set; never set in docker-compose.yml.
- Expected improvement: optionally also require a Development environment name.
- Proposed correction: tighten if the reviewer asks; retest and record the commit.

## P01-G06 - Audit and history are not append-only at database level
- Category: business workflow (data integrity). Priority: Medium. Status: OPEN.
- Current behavior: AuditEvents and the asset history tables are only written by the application as inserts and period-closing updates; the database does not prevent UPDATE or DELETE by a privileged connection.
- Expected improvement: database-level protection (restricted privileges or triggers) for audit rows.
- Proposed correction: raise with the reviewer; correct in the appropriate phase if treated as a mandatory control.

## P01-G07 - No true concurrency test in V01
- Category: other (test coverage). Priority: Medium. Status: OPEN.
- Current behavior: V01 runs requests one after another and tests stale-version rejection (409). The unique (tenant, customer, tag) index and the version token back the rules at database level.
- Expected improvement: a test sending simultaneous overlapping requests (needed anyway for P04/V05).
- Proposed correction: add a parallel-request test when P04 introduces one.

## P01-G08 - Asset list and audit read: in-memory filtering, no pagination
- Category: performance. Priority: Low. Status: DEFERRED.
- Current behavior: GET /api/v1/assets loads the tenant's assets and filters by scope in memory; audit read is capped at 500 rows.
- Expected improvement: scoped server-side queries with paging.
- Proposed correction: include in the final refinement plan.