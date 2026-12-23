# Review: feat(034-ui-flow-polish): list search and filter rules for the web

Repository: ui
Feature: 034-ui-flow-polish
Task: T051
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T15:36
Ended: 2026-12-22T15:37
Result: clean

## Files

- Angular/src/app/shared/list-query.spec.ts @ bc5967257ff5
- Angular/src/app/shared/list-query.ts @ dee91dde282e

## Reviewer: code-reviewer (sonnet)

Specialists: correctness v2, standards v2

### Round 1

- **F1** low, standards, Angular/src/app/shared/list-query.spec.ts:5 [034 FR-019..FR-024]: the tests cite the requirements only as a range, "FR-019..FR-024". The trace treats FR-019 to FR-024 as uncovered, so no requirement shows as proven. Feature 034 is older than 039, so rule `requirement-coverage` does not apply. The trace is still the proof for the Plan realization. Fix: cite `034 FR-021` on the search tests, `034 FR-022` and `034 FR-023` on the count and sort tests, and `034 FR-024` on the empty-kind test, as comments within 5 lines above each test or in the test names.
  Author: disputed: 034 predates 039's citations (AGENTS.md: older folders are not back-filled), and the mobile Core tests of this feature, already committed, use the same header style; the web and mobile tests stay alike.

Results: correctness none; standards F1
