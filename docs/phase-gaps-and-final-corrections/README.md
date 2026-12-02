# Phase Gaps and Final Corrections

Purpose: a lightweight record of gaps, observations, proposed improvements and deferred corrections found during each phase. It supports the structured product assessment after P11. It does NOT replace phase acceptance requirements.

Rules (maintainer direction):
- Noncritical UI improvements and optional enhancements may be DEFERRED here.
- Security defects, tenant-isolation failures, data-integrity issues and failures of mandatory phase acceptance criteria must be corrected in the appropriate phase.
- Anything that blocks dependent business functionality must be escalated, not silently deferred.
- At the end of each phase, briefly review for new gaps, then update that phase's Pxx_GAPS.md and PHASE_GAP_REGISTER.md. Keep it short.

Files:
- PHASE_GAP_REGISTER.md - consolidated view of all gaps.
- Pxx_GAPS.md - detail per phase (P00 to P11).

Entry fields: Gap ID and phase; description and affected capability; category (UI/UX, API, business workflow, integration, performance, other); current behavior and expected improvement; impact and priority; commit, discussion or evidence; proposed correction; status (OPEN, DEFERRED, RESOLVED, CLOSED).