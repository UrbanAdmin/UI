# Review: feat(034-ui-flow-polish): Pagos to Lecturas link, Editar and Comunicados placement

Repository: ui
Feature: 034-ui-flow-polish
Task: T066
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T16:23
Ended: 2026-12-22T16:25
Result: clean

## Files

- Mobile/UrbanAdmin.Tenant.Mobile/Admin/AdminPagosPage.xaml @ a604407de8c6
- Mobile/UrbanAdmin.Tenant.Mobile/Admin/AdminPagosPage.xaml.cs @ 9d0372190f0c
- Mobile/UrbanAdmin.Tenant.Mobile/AppShell.xaml.cs @ 86be4c2e8231
- Mobile/UrbanAdmin.Tenant.Mobile/Lecturas/LecturasPage.xaml @ 8bbf63154e62
- Mobile/UrbanAdmin.Tenant.Mobile/Lecturas/LecturasPage.xaml.cs @ d26402aeea79
- Mobile/UrbanAdmin.Tenant.Mobile/Pagos/PagosPage.xaml @ 2217e5a286a6
- Mobile/UrbanAdmin.Tenant.Mobile/Pagos/PagosPage.xaml.cs @ 22ee0bda480b

## Reviewer: code-reviewer (sonnet)

Specialists: correctness v2, standards v2, accessibility v2

### Round 1

- **F1** low, accessibility, Mobile/UrbanAdmin.Tenant.Mobile/Pagos/PagosPage.xaml:79 [034 FR-009]: The row Grid sets `SemanticProperties.Description="{Binding Link.Description}"`. On a linked row, TalkBack then reads only "Ver la lectura de Agua de noviembre" and skips the concept amount, due date and status chip. Rows with no link bind a null description. Every row also gets a TapGestureRecognizer that does nothing for rows with no link. Fix: put the description on the chevron or a hint (`SemanticProperties.Hint`) so the row content is still read, and attach the tap only to rows with a link (for example set the recognizer's visibility through `HasLink`, or ignore taps without one as now but skip announcing them).
  Author: fixed: the link wording is the row's `SemanticProperties.Hint`, so the row's content is still read; rows without a link have no hint and their tap does nothing.
- **F2** low, accessibility, Mobile/UrbanAdmin.Tenant.Mobile/Admin/AdminPagosPage.xaml:140 [034 FR-012]: The Comunicados card's `SemanticProperties.Description="Abrir comunicados"` replaces the reading of its children, so the screen reader never gets the "N publicados" summary shown on screen. The task text (T066) asks for this exact description. Fix: keep the description and put the summary in `SemanticProperties.Hint`, or say so in the spec if the omission is intended.
  Author: fixed: the description stays "Abrir comunicados" and the summary is set as the card's hint (RenderComunicadosCard).
- **F3** low, correctness, Mobile/UrbanAdmin.Tenant.Mobile/Lecturas/LecturasPage.xaml.cs:25 [034 FR-009]: `ApplyQueryAttributes` returns silently on a missing or invalid `service`, and it accepts any string, such as "Foo". `ApplyLink` then sets `SelectedService` to that value, and the page shows neither pill selected. The route string is built only by `ConceptLink`, so this is not reachable today. Fix: reject services outside Agua, Luz and Gas, for example with the same list that `ConceptLink` uses.
  Author: fixed: a service ConceptLink does not link (outside Agua, Luz, Gas) is ignored.

Results: security none; correctness F3; standards none; performance none; accessibility F1, F2; release none
