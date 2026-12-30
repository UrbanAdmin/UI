# Review: test(047-snyk-security-scans): random user names and passwords in tests

Repository: ui
Feature: 047-snyk-security-scans
Task: T011
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-30T14:48
Ended: 2026-12-30T15:10
Result: clean

The tests, the fixes, the package updates and the acceptances were reviewed together in this loop and split into four commits for the 038 file limit (16 files in one) and change-mixing rules, so each commit carries a copy of the record listing only its own files.

## Files

- Angular/src/app/shared/users.service.spec.ts @ 101ee909300b
- Angular/src/app/user-dialog/user-dialog.component.spec.ts @ 1ef27018a41c
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/TestValues.cs @ 9ab29f4ce77b
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/AccountViewModelTests.cs @ 41acd89594b6
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/LoginViewModelTests.cs @ 4079f41174ae
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/UserEditViewModelTests.cs @ 45f50ce61f08
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/UserListQueryTests.cs @ c788524def00

## Reviewer: code-reviewer (sonnet)

Specialists: security v2, correctness v2, standards v2, performance v2, release v2

### Round 1

- **F1** medium, requirement, Angular/package-lock.json:8639 [047 SC-002]: SNYK-JS-MSGPACKR-22744130 (high; lmdb@3.5.9 > msgpackr@1.12.1; the run says fixed in 2.1.4) is neither fixed nor in snyk-accepted.json, so the dependency scan stays red. Fix: override msgpackr to the fixed version and check the Angular build (lmdb, latest included, asks for ^1.11.2, so this crosses a major), or ask the owner to accept it; the recorded words cover only dependencies with no fix.
  Author: fixed (accepted in snyk-accepted.json; the owner, 2026-12-30: "accept the false positives and msgpackr")
- **F2** medium, requirement, snyk-accepted.json:1 [047 SC-002]: three csharp/NoHardcodedCredentials code findings from the first scan are not settled: Mobile/UrbanAdmin.Tenant.Mobile/Cartera/CarteraPage.xaml.cs:90 and :329, and Mobile/UrbanAdmin.Tenant.Mobile/Services/SecureStorageBiometricCredentialStore.cs:12, so the code scan stays red. Fix: change the code where that clears the rule, or show the owner each one and add `code` entries with `path` and the owner's words.
  Author: fixed (two `code` entries in snyk-accepted.json, one per file; the owner, 2026-12-30: "accept the false positives and msgpackr")
- **F3** medium, tests, Angular/src/app/manage-apartments/manage-apartments.component.ts:118 [047 SC-002]: the new `blob:` guard here has no test for the blocked case; only apartment-dialog's copy has one, and the existing manage-apartments test passes with or without the guard. Fix: add the same "opens nothing" test to manage-apartments.component.spec.ts, or move the guarded open into one tested helper used by both components.
  Author: fixed (the test, red without the guard, green with it; 460 web tests pass)
- **F4** low, maintainability, Angular/src/app/user-dialog/user-dialog.component.spec.ts:131 [047 SC-002]: the new header comment says no credential-like literal sits in the source, but this test in the same file still assigns a literal password. Fix: use PASSWORD here.
  Author: fixed

Results: security none; correctness F3; standards F1, F2, F4; performance none; release none

### Round 2

- **F1** fixed
- **F2** fixed
- **F3** fixed
- **F4** fixed
- **F5** low, maintainability, Mobile/UrbanAdmin.Tenant.Mobile.Tests/TestValues.cs:12 [047 SC-002]: the header says user names and passwords in tests are made at run time, so no credential-like literal sits in the source, but AccountViewModelTests.cs (lines 32, 68, 97) and UserEditViewModelTests.cs (lines 43, 56) in the same project still assign literal passwords. The first scan did not report them. Fix: use TestValues there, or narrow the comment to the values the code scan reported.
  Author: fixed (comment narrowed to the values the first scan reported)

Results: security none; correctness none; standards F5; performance none; release none

## Reviewer: independent-reviewer (sonnet)

Brief: docs/agents/adversarial-brief.md v1
Started: 2026-12-30T15:05
Ended: 2026-12-30T15:10
Reviewed files:
- Angular/src/app/shared/users.service.spec.ts @ 101ee909300b
- Angular/src/app/user-dialog/user-dialog.component.spec.ts @ 1ef27018a41c
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/TestValues.cs @ 9ab29f4ce77b
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/AccountViewModelTests.cs @ 41acd89594b6
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/LoginViewModelTests.cs @ 4079f41174ae
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/UserEditViewModelTests.cs @ 45f50ce61f08
- Mobile/UrbanAdmin.Tenant.Mobile.Tests/ViewModels/UserListQueryTests.cs @ c788524def00

### Round 1

- **F6** medium, requirement, snyk-accepted.json:4 [047 SC-002]: both adm-zip entries (lines 4-5) say "no fix available", but adm-zip 0.6.2 and 0.6.3 (published 2026-12-28) fix them and sit inside chromedriver's `^0.6.0`, while the lock keeps 0.6.1. The 0.6.2 release notes name CVE-2026-144590 (SNYK-JS-ADMZIP-23787353) and the `a.txt` / `./a.txt` duplicate-name bypass (CVE-2026-116137, SNYK-JS-ADMZIP-21707815); Snyk's pages still say there is no fixed version, but the owner's words cover only dependencies with no fix, so two fixable findings stay hidden until 2027-03-30. Fix: update adm-zip to 0.6.3 in `Angular/package-lock.json`, run `npm audit` and the tests, and remove both entries; if a Snyk scan still reports them on 0.6.3, show the owner the upstream fix notes and record that as the reason instead of "no fix available".
  Author: fixed (adm-zip 0.6.3, in range; both entries removed; npm audit 0; the next CI scan shows whether Snyk still reports them)
- **F7** low, maintainability, Angular/src/app/user-dialog/user-dialog.component.spec.ts:9 [047 SC-002]: this header, and the one at `Angular/src/app/shared/users.service.spec.ts:9`, say user names are made per run so no credential-like literal sits in the source, but both files still use literal user names (`'owner101'`, `'admin'`), and `login.component.spec.ts` keeps literal passwords. F5's narrowing was applied only to `TestValues.cs`. Fix: narrow both comments to the values the first scan reported.
  Author: fixed (both comments narrowed)

### Round 2

- **F6** fixed
- **F7** fixed
