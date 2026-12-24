# Review: refactor(045-specs-reviews-order): T045, stable spec references in mobile app and tool comments

Repository: ui
Feature: 045-specs-reviews-order
Task: T045
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-24T10:34
Ended: 2026-12-24T10:34
Result: clean

## Files

- Mobile/UrbanAdmin.Tenant.Mobile/AppShell.xaml @ 37172778906d
- Mobile/UrbanAdmin.Tenant.Mobile/Platforms/Android/MainActivity.cs @ 4e12175da1cb
- Mobile/UrbanAdmin.Tenant.Mobile/Platforms/iOS/AppDelegate.cs @ 67664ffdc207
- Mobile/tools/WarningBaseline.cs @ eca7a5e4953e

## Reviewer: code-reviewer (sonnet)

Specialists: standards v2, accessibility v2

### Round 1

- **F1** low, standards, Mobile/tools/WarningBaseline.cs:1 [no requirement]: the line now reads `// Spec: spec 036-deterministic-engineering (...)`, and the word "spec" is repeated. Fix: write `// Spec: 036-deterministic-engineering (contracts/checks.md).`
  Author: disputed: `spec NNN-name` is the stable reference form of research R7, the same in every repository; the Backend (merged in #12) and Images copies of this file carry the identical line. A search for `spec 036-` must find all three, so the UI copy keeps the form; the `Spec:` label is the file's existing header.

Results: standards F1; accessibility none
