# Review: feat(034-ui-flow-polish): month navigator and concept link in Core

Repository: ui
Feature: 034-ui-flow-polish
Task: T060
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T16:11
Ended: 2026-12-22T16:14
Result: clean

## Files

- Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/ConceptLink.cs @ e3a2fa5b8e6b
- Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/LecturasViewModel.cs @ bfae5133b1e1
- Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/MonthNavigator.cs @ c0c3f5b36c7c
- Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/PagosMonthNavigator.cs (deleted)
- Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/PagosViewModel.cs @ baa0718b6d12
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/ConceptLinkTests.cs @ e4b13a7d4759
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/LecturasLinkTests.cs @ 7a26ad7ff2a2
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/MonthNavigatorTests.cs @ 39e30d838238
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/PagosMonthNavigatorTests.cs (deleted)
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/AdminPagosEditPage.xaml.cs @ b6edf7c2ab63
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/AdminPagosPage.xaml.cs @ b5cde354f993

## Reviewer: code-reviewer (sonnet)

Specialists: correctness v2, standards v2, accessibility v2

### Round 1

- **F1** medium, correctness, Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/LecturasViewModel.cs:38-48 [034 FR-008]: `Month` and `Year` now clamp through the navigator, but the existing `LecturasPage.xaml.cs` lines 68 and 78 still set them one at a time from pickers. In November 2026, choosing December changes nothing: the picker shows December and the load runs for November. Changing the year afterwards starts from the clamped month, so the user's month choice is lost. Before this change the setters were free. Fix: replace the pickers with the navigator in this commit, or keep the old setters here and add the cap only when the navigator is used. A test can set `Month = 12` and assert the behavior you choose.
  Author: disputed: the picker does not keep showing December: `ReloadAsync` calls `RenderState`, which calls `RenderPickers` (LecturasPage.xaml.cs:115, 153) and sets both pickers back from `Month`/`Year`, so a future month visibly snaps back to the current one, which is the intended cap (Lecturas has no future readings, FR-008). The pickers are replaced by the navigator in T063, next checkpoint (b), pushed together with this one.
- **F2** low, correctness, Mobile/UrbanAdmin.Tenant.Mobile.Core/ViewModels/LecturasViewModel.cs:111-120 [034 FR-009]: `_aguaLinkMonth` is consumed at the start of `LoadAsync`. If `Loader` drops that load as stale, or the call fails, the link month is lost and the later load falls back to the current period without any note. Fix: clear it only inside the applied action, or reapply it when the load fails.
  Author: fixed: cleared inside the applied action only.
- **F3** low, tests, Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/LecturasLinkTests.cs:53-66 [034 FR-010]: the `(1, 2020)` case asserts only the note and never the resulting month. It passes even if the clamp lands on the wrong end. Fix: assert `(vm.Month, vm.Year)` for both cases, with the lower bound `(1, 2023)` for the 2020 case.
  Author: fixed: both cases assert the shown month, (11, 2026) and (1, 2023).

Results: correctness F1, F2; standards none; accessibility none

### Round 2

- **F1** withdrawn: the author's dispute is right. `OnMonthChanged` sets `Month`, which the navigator clamps. `ReloadAsync` then calls `RenderState`, which calls `RenderPickers`. That sets `MonthPicker.SelectedIndex` and the year picker back from `vm.Month` and `vm.Year` (LecturasPage.xaml.cs:108-158). A future month therefore snaps back to the current one, which is the FR-008 cap. The pickers are replaced in T063, pushed together with this change.
- **F2** fixed
- **F3** fixed

Results: correctness none; standards none; accessibility none
