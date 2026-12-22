# Review: feat(034-ui-flow-polish): search and filter on mobile admin lists

Repository: ui
Feature: 034-ui-flow-polish
Task: T050
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T15:42
Ended: 2026-12-22T15:44
Result: clean

## Files

- Mobile/UrbanAdmin.Tenant.Mobile/Admin/ApartmentsPage.xaml @ 9829bb60da7b
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/ApartmentsPage.xaml.cs @ 733849fc313c
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/UsersPage.xaml @ 8a8d9bef2221
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/UsersPage.xaml.cs @ 3caae91b3592
- Mobile/UrbanAdmin.Tenant.Mobile/Controls/ListSearchBar.xaml @ 96232f0238c3
- Mobile/UrbanAdmin.Tenant.Mobile/Controls/ListSearchBar.xaml.cs @ fbed8177a222

## Reviewer: code-reviewer (sonnet)

Specialists: correctness v2, standards v2, accessibility v2

### Round 1

- **F1** medium, correctness, Mobile/UrbanAdmin.Tenant.Mobile/Controls/ListSearchBar.xaml.cs:90 [034 FR-020]: `RenderPills` sets `TextColor` to the fixed `Ink` (#201e1d) for unselected pills. The `ButtonSecondary` style uses `AppThemeBinding` (Ink in light, Gray100 in dark). In dark mode the unselected pill text is dark on a dark ground, so it is unreadable, which is also a contrast failure. Fix: for unselected pills, call `pill.ClearValue(Button.TextColorProperty)` and `pill.ClearValue(Button.BackgroundColorProperty)` so the style applies again, or use `SetAppThemeColor`. Set the explicit colors only for the selected pill.
  Author: fixed: unselected pills clear both values back to ButtonSecondary; only the selected pill is set.
- **F2** low, accessibility, Mobile/UrbanAdmin.Tenant.Mobile/Controls/ListSearchBar.xaml:15 [034 FR-020]: the pills sit in a `HorizontalStackLayout` that does not wrap. Each pill has 14dp padding, a 44dp minimum height and a text of up to 14 characters ("Administración", "No arrendado"). On a narrow phone (about 320-360dp minus the 44dp page padding) the third pill can be clipped or pushed off screen, and it cannot be reached. Fix: use a `FlexLayout Wrap="Wrap"` (or a `Grid` with equal columns) and check the layout at 320dp.
  Author: fixed: FlexLayout Wrap="Wrap", pills with an 8dp right and bottom margin; the 320dp look is part of the device walk (T053).
- **F3** low, correctness, Mobile/UrbanAdmin.Tenant.Mobile/Admin/ApartmentsPage.xaml.cs:62 [034 FR-023]: with no matches, `RenderList` hides `ItemsList` but the `RefreshView` stays, so pull-to-refresh has nothing to scroll and does not work on the no-matches state. Only "Limpiar búsqueda" is reachable, which is acceptable. The same applies to UsersPage. Fix: if you want pull-to-refresh there, keep `ItemsList` visible with an empty source. Otherwise accept it.
  Author: disputed: the no-matches state matches the approved mockup (message and "Limpiar búsqueda", no list); the query is local, so a refresh there could not change what matches until the search is cleared.
- **F4** low, standards, Mobile/UrbanAdmin.Tenant.Mobile/Admin/ApartmentsPage.xaml.cs:55 [034 FR-019..FR-025]: there is no test and no requirement citation. FR-019..FR-025 are all uncovered in `trace`, and the closing rule `requirement-coverage` will warn. Fix: cite `034 FR-0xx` in the existing `ApartmentListQueryTests` and `UserListQueryTests`, and mark the pure UI parts `[manual: device check]` in the spec.
  Author: disputed: `requirement-coverage` applies to features 039 and later, and older folders are not back-filled (AGENTS.md, 039/040); 034 keeps its own style, and the UI parts are checked in the device walk T053.

Results: correctness F1, F3; standards F4; accessibility F2

### Round 2

- **F1** fixed
- **F2** fixed
- **F3** withdrawn: the approved mockup shows the no-matches state as a message plus "Limpiar búsqueda" with no list. The query is applied locally to the loaded items, so a refresh cannot change what matches.
- **F4** withdrawn: `requirement-coverage` applies to features 039 and later, and 034 is not back-filled (AGENTS.md, Verification). The UI parts are checked in the device walk T053.

Results: correctness none; standards none; accessibility none
