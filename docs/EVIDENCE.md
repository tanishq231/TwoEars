# TwoEars Evidence Pack

This record distinguishes source checks from hardware results. Hardware outcomes below are attributed to the user's reports.

Earlier project tasks in this record used GPT-6 (`gpt-6-luna`) with **medium** reasoning effort. The README follow-up below records the user's supplied label, **unknown / not exposed**, for its reasoning level.

## Stage summary

| Stage | Model | Reasoning level | Status | Commit link |
|---|---|---|---|---|
| Understand | GPT-6 (`gpt-6-luna`) | medium | Complete | [6badfd2](https://github.com/tanishq231/TwoEars/commit/6badfd2ae8385632facac6a435490adf57b5e191) |
| Plan | GPT-6 (`gpt-6-luna`) | medium | Complete | [d5e937c](https://github.com/tanishq231/TwoEars/commit/d5e937c52f8ad5c2bd011a4df15ae16ff01e3fab) |
| Build | GPT-6 (`gpt-6-luna`) | medium | Two-device app; testable routing/volume rules and tests added | [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1) |
| Test | GPT-6 (`gpt-6-luna`) | medium | 12 automated tests passed; user reports all hardware stages complete and confirms testing exact v0.1.1 release executable | [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1) |
| Review | GPT-6 (`gpt-6-luna`) | medium | Review findings addressed; hosted Windows build/test run succeeded | [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1) |
| Document | GPT-6 | unknown / not exposed | Visitor-facing README updated with Known limits, Shared Audio comparison, and app screenshot | [5e7e304](https://github.com/tanishq231/TwoEars/commit/5e7e304) |
| Ship | GPT-6 (`gpt-6-luna`) | medium | v0.1.1 release and Netlify page verified | [v0.1.1 release](https://github.com/tanishq231/TwoEars/releases/tag/v0.1.1); [Netlify site](https://twoears.netlify.app) |
| Automate | GPT-6 (`gpt-6-luna`) | medium | Windows validation workflow succeeded; release workflow now builds and tests before publishing | [run 50311753876](https://github.com/tanishq231/TwoEars/actions/runs/50311753876) |

The multi-device experiment remains on `multi-device-experiment`; `main` supports one source and one distinct copy.

## Understand

- **Task:** Read the specification, project instructions, and existing evidence before reducing scope.
- **Prompt excerpt:** “Read it fully, plus AGENTS.md and docs/EVIDENCE.md, before changing anything.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Establish the original two-device scope and evidence rules.
- **Result:** Confirmed the app should use one source and one separate copy; preserved the experimental branch before changing `main`.
- **How checked:** Read the feature spec, `AGENTS.md`, and this Evidence Pack; reviewed Git history.
- **Problems/fixes:** Multi-device work was kept on its own branch.
- **Commit link:** [6badfd2](https://github.com/tanishq231/TwoEars/commit/6badfd2ae8385632facac6a435490adf57b5e191).

## Plan

- **Task:** Return `main` to exactly two devices and retain safe audio cleanup.
- **Prompt excerpt:** “Exactly two devices: one source and one copy.”; “The copy device must never be the source device.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** The user reported broadcast and crash problems beyond two devices.
- **Result:** `main` uses one source and one distinct copy; the experiment remains on `multi-device-experiment`.
- **How checked:** Reviewed source/copy selection, stable ID comparison, branch state, and history.
- **Problems/fixes:** None beyond removing the multi-copy scope from `main`.
- **Commit link:** [d5e937c](https://github.com/tanishq231/TwoEars/commit/d5e937c52f8ad5c2bd011a4df15ae16ff01e3fab).

## Build

- **Task:** Extract testable device-pair and independent-volume logic without expanding app scope.
- **Prompt excerpt:** “Ask Codex to find out why and fix it so the solution builds cleanly”; “Ask for a small `TwoEars.Tests` project covering the same-device check, the Start rules and the volume logic.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Make core start rules and separate volume state directly testable.
- **Result:** Added `AudioRoutingRules` and `AudioVolumeLevels`, wired them into the UI and relay, added `TwoEars.Tests`, and made release automation build/test before publishing.
- **How checked:** Single-worker solution build succeeded; hosted Windows/.NET 10 validation run succeeded.
- **Problems/fixes:** Default parallel build in this managed shell failed after MSBuild server startup failed, with no compiler errors. `-m:1` succeeded locally; the standard commands also succeeded in hosted CI.
- **Commit link:** [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1).

## Test

- **Task:** Add and run automated checks, and record the user's hardware verification.
- **Prompt excerpt:** “There are no automated tests.”; “all states are done and app is working so make changes in doc likewise.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Cover same-device rejection, required Start selections, and independent volume state.
- **Result:** 12 automated tests passed. The user reports all project/hardware stages complete and working, and confirmed testing the exact v0.1.1 release executable. The user previously described a wired-source/Bluetooth-copy pair. Device models and per-test durations were not provided.
- **How checked:** `dotnet build .\TwoEars.sln --configuration Release -m:1 --no-restore` succeeded; `dotnet test .\TwoEars.sln --configuration Release -m:1 --no-restore` passed 12/12. GitHub validation run [50311753876](https://github.com/tanishq231/TwoEars/actions/runs/50311753876) completed successfully on Windows with .NET 10. The v0.1.1 asset is [here](https://github.com/tanishq231/TwoEars/releases/download/v0.1.1/TwoEars-win-x64.exe); its hardware result is user-reported, not independently measured here.
- **Problems/fixes:** The solution previously had no test project, so `dotnet test` failed. Added `TwoEars.Tests`; tests now run and pass.
- **Commit link:** [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1).

## Review

- **Task:** Review evidence claims, app start validation, volume routing, build/test behavior, and stale GitHub Pages deployment state.
- **Prompt excerpt:** “Complete overclaims.”; “Review shows no real findings. Ask Codex to review the code, then record what it found and fixed.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Address the reported engineering and evidence gaps using current source and service state.
- **Result:** Found duplicated pair validation and no unit-test seam for routing/volume logic; centralized the rules and covered them with tests. The old Pages workflow has no tracked workflow file; GitHub Pages API reports no Pages site configured. The failed historical Actions run remains history only.
- **How checked:** Source review, searches, `git diff --check`, 12 local tests, hosted Windows CI, and public GitHub Pages/workflow API checks.
- **Problems/fixes:** The MSBuild failure was specific to parallel worker startup in this managed shell; local single-worker build/test passed and hosted standard build/test passed.
- **Commit link:** [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1).

## Document

- **Task:** Shorten and update project docs; record current model, reasoning level, test status, and user-confirmed hardware status.
- **Prompt excerpt:** “AGENTS.md: It's long, repeats itself and still reads like day 1”; “all states are done and app is working so make changes in doc likewise.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Align project instructions, README, and evidence with the current two-device app and completed user-reported stages.
- **Result:** Shortened `AGENTS.md`; README describes current project/tests without G1; all evidence prompts are labeled “Prompt excerpt”; commit references are clickable; v0.1.1 is the current release; removed the private Netlify dashboard link. Recorded the user's confirmation of the exact release executable and all stages, without inventing device models or durations.
- **How checked:** Searched the docs for stale release/status text, private Netlify dashboard links, missing model/effort values, and G1 in README; `git diff --check` passed.
- **Problems/fixes:** Historical long gate instructions and unlinked local commit labels were replaced by concise current status and full public commit links.
- **Commit link:** [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1).

### README visitor update

- **Task:** Make the README visitor-facing, state the observed delay limit, and distinguish TwoEars from Windows Shared Audio.
- **Prompt excerpt:** “Keep README for visitors”; “Add a Known limits section”; “Add a screenshot and a line on how it differs from Windows Shared Audio.”
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (as supplied by the user for this task).
- **Why chosen:** Remove evidence-log phrasing from the README and describe only the reported limitation and established product scope.
- **Result:** Removed the hardware-test status paragraph from README; added the user's report of about one second of copy delay in a wired-headphone/Bluetooth-headphone test and stated that no delay control exists; added a short Shared Audio distinction with Microsoft references; added the user-provided TwoEars app screenshot at `docs/images/twoears-app.png`. No demo video was recorded because only one active output was available in the current app session, so an audio-routing demo could not be captured here. The eight stage names have not been compared with the workshop list because that list has not been provided. No deadline was added, per the user's instruction.
- **How checked:** Reviewed the README diff and `git diff --check`; confirmed the screenshot file exists and displays the app; opened the README's GitHub and Microsoft documentation links in Chrome Incognito, where the Evidence Pack and Microsoft support page visibly loaded; checked the live Netlify site in the prior Ship check. Inspected the release app window, which showed one active output and a disabled Start button.
- **Problems/fixes:** The demo video could not be captured without two active outputs in this session. The authentic user-provided app screenshot is included.
- **Commit link:** [5e7e304](https://github.com/tanishq231/TwoEars/commit/5e7e304).

## Ship

- **Task:** Check the GitHub release and Netlify download page.
- **Prompt excerpt:** “Release the updated app, make changes in deployment and add updated code.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Confirm the current public download points to the current Windows executable.
- **Result:** GitHub v0.1.1 is published with `TwoEars-win-x64.exe`; Netlify production deployment is ready. Netlify hosts the static page, not the app; its download buttons target GitHub's latest release. The user confirms testing the exact v0.1.1 asset on hardware.
- **How checked:** [v0.1.1 release](https://github.com/tanishq231/TwoEars/releases/tag/v0.1.1); release workflow [50304392455](https://github.com/tanishq231/TwoEars/actions/runs/50304392455); [live site](https://twoears.netlify.app), fetched with HTTP 200 and byte-matched to `site/index.html`; the latest-download route returned the v0.1.1 executable with HTTP 200. Netlify deploy `6b2534518a4b5aeb2e7cc383` reports ready.
- **Problems/fixes:** The GitHub Pages deployment failed historically; GitHub Pages is now unconfigured and no Pages workflow file is tracked. Netlify remains the selected host.
- **Commit link:** [86e4924](https://github.com/tanishq231/TwoEars/commit/86e4924accbe4d9092bdc1cfcc3af1a4d4f89954).

## Automate

- **Task:** Ensure GitHub validates the solution and tests before future releases.
- **Prompt excerpt:** “Someone cloning your repo would hit that straight away.”; “There are no automated tests.”
- **Model:** GPT-6 (`gpt-6-luna`). **Reasoning level:** medium.
- **Why chosen:** Fail CI/release automation when the solution or its tests fail.
- **Result:** Added a Windows/.NET 10 validation workflow for `main` and pull requests, and added restore/build/test steps before release publishing. Hosted validation run [50311753876](https://github.com/tanishq231/TwoEars/actions/runs/50311753876) succeeded.
- **How checked:** GitHub Actions run completed successfully for commit `fcc87fb`.
- **Problems/fixes:** No Pages workflow file exists to remove; the failed Pages run is a historical record only.
- **Commit link:** [fcc87fb](https://github.com/tanishq231/TwoEars/commit/fcc87fbfa4e837ebcfea65708e37fd88ec70c5e1).
