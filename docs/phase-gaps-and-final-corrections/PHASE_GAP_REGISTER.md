# Phase Gap Register

Repository: github.com/swathymohanlal/Field-Service-Contract-Management
Last updated: 2026-12-01 (after P01 implementation; P02 in progress)

| Gap ID | Phase | Title | Category | Priority | Status | Detail | Evidence |
|---|---|---|---|---|---|---|---|
| P00-G01 | P00 | No favicon (404 on first load) | UI/UX | Low | DEFERRED | P00_GAPS.md | P01 UI/UX assessment, discussion #2 |
| P00-G02 | P00 | Windows host blocks unsigned build output (0x800711C7) | Other | Medium | DEFERRED | P00_GAPS.md | P00 evidence; Docker is the validated environment |
| P01-G01 | P01 | No administration UI for customers, sites, assets, grants, audit | UI/UX | Medium | DEFERRED | P01_GAPS.md | Discussion #2; commit 4b93138 |
| P01-G02 | P01 | No API for customers, sites, technicians, teams, grant create/list, external references | API | High | DEFERRED | P01_GAPS.md | Discussion #2; commit 4b93138 |
| P01-G03 | P01 | Technician-scope grants stored but give no asset access | Business workflow | Medium | OPEN | P01_GAPS.md | commit 4b93138 |
| P01-G04 | P01 | Development identity trusts a request header (dev only) | Other (deployment gate) | High before deployment | DEFERRED | P01_GAPS.md | Approved P01 identity decision |
| P01-G05 | P01 | Seed/reset endpoint gated by an environment variable only | Other | Medium | OPEN | P01_GAPS.md | Seed-endpoint-off test |
| P01-G06 | P01 | Audit and history tables not append-only at database level | Business workflow (data integrity) | Medium | OPEN | P01_GAPS.md | commit 4b93138 |
| P01-G07 | P01 | V01 does not test truly simultaneous requests | Other (test coverage) | Medium | OPEN | P01_GAPS.md | V01 results |
| P01-G08 | P01 | Asset list and audit read filter in memory, no pagination | Performance | Low | DEFERRED | P01_GAPS.md | commit 4b93138 |