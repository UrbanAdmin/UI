# Review: ci(mobile): select the newest installed Xcode 27 for the Apple jobs

Repository: ui
Feature: none
Task: none
Rubric: docs/agents/review-rubric.md v2
Author: agent (claude-opus-5-5)
Started: 2026-12-22T21:28
Ended: 2026-12-22T21:31
Result: clean

## Files

- .github/workflows/mobile.yml @ 261aff35f044

## Reviewer: code-reviewer (sonnet)

Specialists: security v2, release v2

### Round 1

- **F1** low, release, submodules/UI/.github/workflows/mobile.yml:107 [no requirement]: the two `ls` calls use different globs, `Xcode_27*.app` for the listing and `Xcode_27.*.app` for the selection. A beta or release-candidate bundle (for example `Xcode_27.3_beta.app`) sorts after `Xcode_27.3.app` and would be selected. Fix: use one glob in both calls and exclude non-release names, for example `ls -d /Applications/Xcode_27.[0-9]*.app | grep -v -i -e beta -e candidate`. Alternatively, keep the first `ls` as a plain listing and say so in the comment.
  Author: fixed: the selection keeps only release bundle names (`grep -E '/Xcode_27(\.[0-9]+)+\.app$'`; checked: a beta is skipped, 27.10 wins over 27.3); the first `ls` is the plain listing, as the comment says.
- **F2** low, release, AGENTS.md ("Mobile app" quirks, the `xcode-27` runner line) [no requirement]: it still says the jobs "select Xcode 27.2" and "drop that step once the default catches up". The step now picks the newest installed 27.x. AGENTS.md "Keeping this current" asks for the doc update in the same change. Fix: reword the line in the top-level repo's commit (the submodule bump), for example "select the newest installed Xcode 27 (the step lists what the image has)".
  Author: fixed: AGENTS.md reworded in the top-level commit with the pointer bump.

Results: security none; release F1, F2

## Reviewer: independent-reviewer (sonnet)

Brief: docs/agents/adversarial-brief.md v1
Started: 2026-12-22T21:29
Ended: 2026-12-22T21:30
Reviewed files:
- .github/workflows/mobile.yml @ 261aff35f044

### Round 1

- **F1** low, correctness, submodules/UI/.github/workflows/mobile.yml:107 [no requirement]: The step selects the newest installed Xcode 27.x, but the workload needs a specific one (27.3 for 27.3.10074). If the image later installs a newer minor such as 27.4 before the workload moves, the job selects an Xcode the workload does not match. It fails, or the failure shows up later with a less clear error. The comment says "a workload bump needs no edit", which holds only while the image runs no newer than the workload. The same text and risk sit in the second job at about line 150. Fix: say in the comment that the pick assumes the image's newest 27.x equals the workload's Xcode, or select the version the workload names. The `xcodebuild -version` output already shows what was chosen, so a note is enough.
  Author: fixed: both comments now say the pick assumes the image's newest 27.x is the workload's, and that `xcodebuild -version` shows the pick.

### Round 2

- **F1** fixed
