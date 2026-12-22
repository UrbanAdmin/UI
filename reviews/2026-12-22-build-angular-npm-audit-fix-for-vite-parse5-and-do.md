# Review: build(angular): npm audit fix for vite, parse5 and domutils advisories

Repository: ui
Feature: none
Task: none
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T15:52
Ended: 2026-12-22T15:55
Result: clean

## Files

- Angular/package-lock.json @ 45054a9a17a3

## Reviewer: code-reviewer (sonnet)

Specialists: release v2

### Round 1

- **F1** low, release, Angular/package-lock.json:231 [no requirement]: `@angular/build` 22.3.2 declares the optional peer `@angular/ssr ^22.3.2`, but the lockfile keeps `@angular/ssr` 22.1.7. `npm ls` now reports `@angular/ssr@22.1.7 invalid`. The build and tests pass and the peer is optional, so nothing breaks today. Fix: add `@angular/ssr@^22.3.2` to the audit-fix set, or accept it as drift. Mismatched Angular minors (`core` 22.1.5, `router` and `platform-server` 22.2.4, `cli` 22.2.5) already existed before this change.
  Author: disputed: this commit only clears the advisories that block the push; the peer is optional, and build, tests and audit pass. Aligning the Angular minors (already mixed before) is a separate upgrade.

Results: release F1
