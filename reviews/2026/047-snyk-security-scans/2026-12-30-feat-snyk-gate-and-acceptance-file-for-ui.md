# Review: feat(047-snyk-security-scans): Snyk gate and acceptance file for UI

Repository: ui
Feature: 047-snyk-security-scans
Task: T007
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-30T10:59
Ended: 2026-12-30T12:09
Result: clean

The gate, the acceptance file and the workflows were reviewed together in this loop and split into two commits for the 038
change-size rule (475 code lines in one), so each commit carries a copy of the record listing only its own files.

## Files

- .gitattributes @ 10768941fe58
- snyk-accepted.json @ fe51488c7066
- tools/snyk-gate.ps1 @ 1060a2f1f922

## Reviewer: code-reviewer (sonnet)

Specialists: security v2, release v2

### Round 1

- **F1** medium, requirement, .github/workflows/security.yml:169 [047 FR-001]: `snyk test --file=Angular/package-lock.json` scans production dependencies only unless `--dev` is given. A vulnerable devDependency (`@angular/build`, `@angular/cli`, `vitest`, `eslint`, `jsdom` and so on) therefore ends as "no findings". The spec's edge case says a build-only or test-only package is "reported like any other", and `npm audit` covers these today. Fix: add `--dev` to the command, and put the same flag in contracts/gate.md or research R5.
  Author: fixed
- **F2** medium, security, .github/workflows/security.yml:173 [047 FR-004]: `UrbanAdmin/UI` is a public repository (checked with `gh repo view`), so any signed-in GitHub user can download `snyk-results-web`, and `snyk-results-mobile` at mobile.yml:254, for 14 days. These are the full SARIF and JSON of unfixed vulnerabilities, including code locations and data flows. No requirement asks for the upload, and the spec speaks of private repositories. Fix: remove both upload steps in UI (T012 can use the logged lines), or ask the owner to accept public results, including the FAIL lines in the public job log and step summary.
  Author: fixed

Results: security F2; release none

### Round 2

- **F1** fixed
- **F2** fixed
- **F3** medium, release, .github/workflows/mobile.yml:242 [047 FR-001]: the new job runs `dotnet workload install maui-android` and `dotnet restore Mobile/UrbanAdmin.Tenant.Mobile.sln` from the repository root. The only `global.json` is `Mobile/global.json`, and dotnet looks for it from the current directory upward. So `setup-dotnet` installs the pinned SDK, but these two commands use the newest SDK on the runner image, which can be another major version. The other .NET jobs set `working-directory: Mobile`. A newer SDK could resolve a different package graph from the one that ships, or break the restore and turn the job red. Fix: add `working-directory: Mobile` to the workload and restore steps, and restore `UrbanAdmin.Tenant.Mobile.sln`. Keep the `snyk test` and gate steps at the root.
  Author: fixed
- **F4** low, security, .github/workflows/security.yml:157 [047 FR-004]: `UrbanAdmin/UI` is public, so the gate's FAIL lines (identifier, `file:line` of unfixed code findings) are readable in the job log and step summary. The artifacts are gone, but this exposure remains, starting with the first scan (T010). FR-004 requires those lines. Fix: have the owner accept this before T010 and record it in research R6, or reduce what a public repository prints for code findings.
  Author: disputed: not the author's to settle: FR-004 requires the lines, and printing fewer in a public repository is a change of requirement. The owner was asked on 2026-12-30 to choose before T010 (the UI push); the answer goes in research R6, or in a new task if the gate must print less.

Results: security F4; release F3

### Round 3

- **F1** fixed
- **F2** fixed
- **F3** fixed
- **F4** open

Results: security none; release none

## Reviewer: independent-reviewer (sonnet)

Brief: docs/agents/adversarial-brief.md v1
Started: 2026-12-30T11:03
Ended: 2026-12-30T12:09
Reviewed files:
- .gitattributes @ 10768941fe58
- snyk-accepted.json @ fe51488c7066
- tools/snyk-gate.ps1 @ 1060a2f1f922

### Round 1

- **F5** medium, security, .github/workflows/security.yml:170 [047 FR-005]: both `snyk test` commands (this one and `.github/workflows/mobile.yml:254`) let the CLI apply ignore policies before the gate sees the results. These are a `.snyk` file in the repository and, as I understand the CLI, ignores set for the organization or project in Snyk's web interface, which T002 connects. An ignored vulnerability is left out of `vulnerabilities`, and `tools/snyk-gate.ps1` reads nothing else. So it passes with no `snyk-accepted.json` entry, no owner reason and no 90-day expiry, and can be ignored for ever. The gate rejects suppressions only in the code SARIF. `.snyk` is also neither `sensitive` nor `review=always`, so adding one draws no extra review, and its `exclude:` would drop files from the code scan too. Fix: add `--ignore-policy` to both `snyk test` commands. Also fail the gate or the job when a `.snyk` file exists, or list it with the acceptance file. Check the web-interface case in the T017 trial.
  Author: fixed
- **F6** low, correctness, tools/snyk-gate.ps1:68 [047 FR-001]: every item in `vulnerabilities` is a failing finding, including licence items (`type: "license"`, ids `snyk:lic:...`). The spec and research R2 say licences are not checked. I have not verified that the Free plan leaves them out of CLI results. If it does not, `--dev` brings in MPL-2.0 packages from `Angular/package-lock.json` (`lightningcss`, `@axe-core/cli`, `axe-core`), which would fail the run and need the owner's acceptance every 90 days. Fix: look for licence items in the T010 results. If there are any, skip them in the gate, with a test.
  Author: fixed
- **F7** low, correctness, .github/workflows/mobile.yml:245 [047 FR-001]: the restore runs on ubuntu, where the app targets only `net10.0-android` (csproj lines 9-11). Packages that only the iOS or Mac Catalyst graph pulls in, such as the Firebase iOS bindings behind the `Plugin.Firebase.*` references, never reach `project.assets.json`. Snyk never scans them, yet the job reports "no findings" for Mobile. The Apple apps are not released, hence low. Fix: record the limit in research R6 and AGENTS.md (T019), or scan the Apple graph before an Apple release.
  Author: fixed

### Round 2

- **F5** fixed
- **F6** fixed
- **F7** fixed
