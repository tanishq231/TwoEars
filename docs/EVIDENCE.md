# TwoEars Evidence Pack

This concise record covers the current two-device build, user-reported hardware test, and requested website/release deployment. Requirements and source review are not hardware evidence. Hardware results below are attributed to the user.

## Stage summary

| Stage | Model | Reasoning level | Status | Commit link |
|---|---|---|---|---|
| Understand | GPT-6 | unknown / not exposed | Complete | 6badfd2 (local) |
| Plan | GPT-6 | unknown / not exposed | Complete | d5e937c, 6badfd2 (local) |
| Build | GPT-6 | unknown / not exposed | Complete: two-device app; 40 ms capture/playback requests and two-second bounded queue | ebc05b2 (local) |
| Test | GPT-6 | unknown / not exposed | User reports hardware testing complete and working; app/G1 builds and app publish passed; no automated test project exists | 14be7b3 (local) |
| Review | GPT-6 | unknown / not exposed | Complete for the two-device scope; hardware result is user-reported | 6badfd2 (local) |
| Document | GPT-6 | unknown / not exposed | Two-device documentation and responsive Netlify page updated | 9f121fa (local) |
| Ship | GPT-6 | unknown / not exposed | Updated release and Netlify deployment in progress | 649771b (release); https://twoears.netlify.app |
| Automate | GPT-6 | unknown / not exposed | Release workflow configured; release and Netlify deploy verification pending | 649771b (release); https://twoears.netlify.app |

Local commits are not necessarily pushed. The experimental multi-device work is preserved on `multi-device-experiment`; current `main` supports exactly one source and one copy.

## Understand

- **Task:** Read the complete feature specification, project instructions, and existing evidence before changing scope.
- **Exact prompt:** “Read it fully, plus AGENTS.md and docs/EVIDENCE.md, before changing anything.”
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** Required to align implementation and documentation with the original two-device specification.
- **Result:** Read the full specification and repository guidance; identified the two-device scope and evidence rules.
- **How checked:** Read `TwoEars-Feature-Specification.md`, `AGENTS.md`, and this evidence file.
- **Problems/fixes:** The experimental branch was preserved before returning to `main`.
- **Commit link:** 6badfd2 (local).

## Plan

- **Task:** Preserve the multi-device experiment and restore the app to one source plus one distinct copy.
- **Exact prompt:** “Exactly two devices: one source and one copy.”; “Do not use force pushes, hard resets or deletions of history.”
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** The user reported broadcast/crash problems beyond two devices and directed a return to the original scope.
- **Result:** Preserved current experimental work on `multi-device-experiment`; returned to `main` for the two-device implementation.
- **How checked:** Reviewed branch and commit history; current UI/relay expose one source and one different copy.
- **Problems/fixes:** None recorded beyond superseding the experimental multi-device UI on `main`.
- **Commit link:** d5e937c, 6badfd2 (local).

## Build

- **Task:** Reduce the app to two devices, retain the v0.1.0-style UI, and restore the earlier audio buffering after the tighter-buffer experiment caused audible dropouts.
- **Exact prompt:** “The copy device must never be the source device.”; “you can make ui look like v0.1.0”; “It was just 1 sec delay on second device. But now audio is breaking”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** Keep the requested product scope and return to the configuration the user reported as previously continuous.
- **Result:** One source and one distinct copy remain. Final relay requests 40 ms capture/playback buffers and uses a two-second bounded `BufferedWaveProvider`. The 20 ms/500 ms custom-ring experiment was removed after the user reported dropouts. The 0–500 ms delay slider is absent. Windows default switching remains and uses an undocumented interface.
- **How checked:** Solution build to `artifacts/verify-40ms/` succeeded with 0 warnings and 0 errors; `git diff --check` passed.
- **Problems/fixes:** The 20 ms/500 ms tuning caused audible breaks according to the user; the earlier 40 ms/two-second configuration was restored.
- **Commit link:** 6badfd2, ebc05b2 (local).

## Test

- **Task:** Record solution checks and the user's final hardware-test confirmation.
- **Exact prompt:** “ok now testing is done all is fine and working update that in evidence now is the last stage”; “all the testing is done, and hardware and everything is working fine”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** The user explicitly reported completing their testing and asked for a concise evidence record.
- **Result:** User reports testing complete and TwoEars working on hardware. Earlier the user identified the tested pair as wired headphones for source and Bluetooth headphones for copy. No device make/model or test duration was provided. This is a user report, not an independent hardware measurement.
- **How checked:** User confirmation in chat. Build succeeded with 0 warnings and 0 errors. `dotnet test` exited 0, but `TwoEars.sln` contains no test project, so no automated tests ran.
- **Problems/fixes:** No automated test project exists; no unreported test cases or device details are inferred.
- **Commit link:** ebc05b2, 14be7b3 (local).

## Review

- **Task:** Review the two-device boundary, duplicate prevention, cleanup, current product claims, and reported hardware outcome.
- **Exact prompt:** “The copy device must never be the source device.”; “Do not claim any hardware behaviour works. I will confirm it.”
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** Review scope and user-confirmed behavior without extending claims beyond the report.
- **Result:** Current app/documentation describe two devices only; source and copy IDs are checked for equality; no claim of zero delay or guaranteed synchronization is made. User reports the wired/Bluetooth pair works.
- **How checked:** Source review, repository searches, `git diff --check`, solution build, and the user's hardware confirmation.
- **Problems/fixes:** Default-output switching still depends on an undocumented Windows interface; no second-laptop result is recorded here.
- **Commit link:** 6badfd2, 14be7b3 (local).

## Document

- **Task:** Update two-device messaging, streamline this evidence pack, and refresh the Netlify download page; remove the obsolete hardware checklist.
- **Exact prompt:** “Update the README, site/index.html, AGENTS.md and any UI text so they all say two devices only.”; “change the website look and we will deploy our app to netlify”; “only include what is necessary in evidence pack”; “remove the hardware-checklist”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** Current code, visitor instructions, and project evidence must match the reduced scope and confirmed status.
- **Result:** Updated `README.md`, `AGENTS.md`, and `site/index.html`; removed `docs/HARDWARE-CHECKLIST.md`. The page has responsive layout, no hardware-type compatibility list, and a clear copy-delay/synchronization caveat. The requested Future work sentence is present. `netlify.toml` publishes `site/`.
- **How checked:** Reviewed links, copy, responsive breakpoints, and publish directory; `git diff --check` passed. A local browser preview was unavailable; live verification follows deployment.
- **Problems/fixes:** Removed duplicated historical task logs while keeping one concise record for each lifecycle stage.
- **Commit link:** 14be7b3, 9f121fa, b847da2 (local).

## Ship

- **Task:** Check the current GitHub release/deployment and publish the refreshed page on Netlify.
- **Exact prompt:** “also check github realease deployment and commit the code”; “we will deploy our app to netlify”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** The user requested verification of the release and publication of the page after confirming hardware testing.
- **Result:** GitHub release `v0.1.0` is published with `TwoEars-win-x64.exe` (49.5 MB), built from tag commit `649771b`. Its release workflow succeeded. Netlify production deploy `6b25316e2c0beb2411f07caa` reports `ready` and contains the `index.html` page.
- **How checked:** [Release](https://github.com/tanishq231/TwoEars/releases/tag/v0.1.0), [successful release workflow](https://github.com/tanishq231/TwoEars/actions/runs/49806270579), [failed GitHub Pages workflow](https://github.com/tanishq231/TwoEars/actions/runs/49806198560), [live Netlify site](https://twoears.netlify.app), and [Netlify project](https://app.netlify.com/projects/twoears). Netlify reports the deploy ready; the web fetch tool could not retrieve the public page, so page rendering was not independently verified here.
- **Problems/fixes:** The GitHub Pages deployment failed because Pages was not configured. The user selected Netlify. The initial whole-repository deploy command was blocked by automatic review because it would transmit source/evidence beyond the site; the safer deployment packages only the public `site/` content.
- **Commit link:** 9f121fa (local site); b847da2 (local Netlify ignore rule).

## Automate

- **Task:** Record release and site deployment automation status.
- **Exact prompt:** “we will deploy our app to netlify”; original release workflow request: “I want this program to be in .exe format”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** Release automation and a reproducible static-site publish directory are part of the delivery plan.
- **Result:** `.github/workflows/create-release.yml` successfully produced the v0.1.0 release asset from tag `649771b`. A one-page Netlify production deployment reports ready.
- **How checked:** GitHub Actions release run succeeded; GitHub Pages run failed as recorded above. Netlify deploy `6b25316e2c0beb2411f07caa` reports `ready` with `index.html`; web fetch did not retrieve the page.
- **Problems/fixes:** Netlify Git/CLI connection is not linked to the repository; use a one-off deploy containing only the public site files.
- **Commit link:** 649771b (release); current site commit recorded under Document.

## Updated release and site

- **Task:** Publish updated repository code, release the updated app, refresh the Netlify deployment, and remove the hardware checklist.
- **Exact prompt:** “now do the github changes. Release the updated app, make changes in deployment and add updated code”; “remove the hardware-checklist and also check the release that we are going to upload is same as that to current netlify deployed app”.
- **Model:** GPT-6. **Reasoning level:** unknown / not exposed (user supplied).
- **Why chosen:** The user requested publishing the prepared two-device build and checking the website's download target against the updated app.
- **Result:** The Netlify site is a static download page, not the application binary. Its buttons target GitHub's latest `TwoEars-win-x64.exe`; the locally published win-x64 artifact has SHA-256 `6d2ef11c1ddea212c0beac8f0bd0c0830dadefe60e31e31c209e0b6e443fc637` and size 51,921,251 bytes. An updated release and redeployment are being prepared; no deployment or public release result is claimed yet.
- **How checked:** App and G1 project builds succeeded; the app publish succeeded. Solution-level build and `dotnet test` exited 1 without a diagnostic; the solution contains no test project. Publish logged NU1900 because NuGet vulnerability metadata was unreachable. The release workflow/package still requires remote verification.
- **Problems/fixes:** Disabled CLI telemetry and MSBuild servers after the sandbox blocked registry access and MSBuild server startup. No hardware behavior was independently retested.
- **Commit link:** To be recorded after committing this task.
