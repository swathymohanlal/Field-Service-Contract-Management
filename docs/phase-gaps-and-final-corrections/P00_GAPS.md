# P00 gaps

## P00-G01 - No favicon
- Phase / capability: P00 System status page.
- Category: UI/UX. Priority: Low. Status: DEFERRED (maintainer: nonblocking).
- Current behavior: the browser logged one 404 for /favicon.ico on first load; not seen on reload.
- Expected improvement: serve a tab icon.
- Evidence: P01 UI/UX assessment, discussion #2.
- Proposed correction: add a favicon in the final refinement plan.

## P00-G02 - Windows host blocks unsigned build output
- Phase / capability: development environment.
- Category: Other. Priority: Medium. Status: DEFERRED (environment-specific restriction).
- Current behavior: Windows Smart App Control blocks FieldService.Web.dll built on the host (0x800711C7); EF commands and the app run in a .NET SDK Docker container.
- Expected improvement: none required for the product; Docker is the validated execution environment.
- Evidence: P00 and P01 evidence comments.
- Proposed correction: record in deployment notes only.