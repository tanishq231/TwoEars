# TwoEars project instructions

## Project context

TwoEars is a Windows 10/11 x64 application, built solo in one week. Its purpose is to play one laptop's audio on exactly two audio devices: one source and one copy. The feature specification is a draft; requirements are not evidence that behavior has been implemented or tested.

## Scope

The app lists active Windows audio outputs and provides refresh. It shows the current Windows default as the first/source output, captures it with WASAPI loopback, and plays one copy on a distinct second output chosen by the user. The UI includes Start/Stop and an independent volume control for each device. It should explain missing, disconnected, or unsupported devices. Delivery plans include a self-contained release and a one-page download site.

Out of scope: accounts, cloud services, in-app AI, recording or saving audio, more than two devices, custom drivers, mobile/macOS versions, themes, and auto-update. Do not add these.

Future work: Experiments with more than two devices showed reliability and sync problems and were not included.

## Business and implementation rules

- The second device must be distinct from the source; prevent feedback by comparing stable device IDs and refuse duplicates.
- Start must require one valid second device.
- Provide separate source and copy volume controls. The copy control changes only the copied stream; the source control changes the source output's Windows endpoint volume.
- On disconnect, default-device change while running, or audio error, stop safely, explain the cause, and do not crash.
- Audio stays in a short, bounded in-memory buffer. Never write it to disk or send it over a network. Delay must not grow during long playback.
- Stop and exit must release audio resources.
- Keep device and delay logic behind testable interfaces; do not block a future UI thread.
- Resample when source and output formats differ, as needed.
- Use a classic Windows look with familiar controls, clear labels, and minimal decoration.
- Treat capture and playback buffer durations as requests, not guaranteed end-to-end latency. Do not claim device synchronization until the user verifies it; Bluetooth transport latency is device-dependent.
- When Start is pressed, temporarily make the selected first device the Windows default output so system audio reaches the loopback source. Restore the prior Windows defaults on Stop/exit, but preserve a different default the user selected manually while playback was running.
- Default-output switching relies on an undocumented Windows interface. The user must test it on their laptop and another laptop.
- Verify on physical hardware whether changing source volume also changes the captured copy. Protected video and some audio modes may not be captured; test and record actual results.
- The user reported G1 passed on hardware on 2026-12-16 and later reported that current TwoEars testing is complete and working. Attribute hardware results to the user's report; do not invent device models or test details. The user requested separate source and second-device volume controls. A 0–500 ms delay slider is specified, but does not currently exist; do not add it until the user confirms.

## Planned technical direction

The specification names C#, .NET 10, WinForms, NAudio, and xUnit. Its suggested projects are `TwoEars.App`, `TwoEars.Core`, and `TwoEars.Tests`. G1 is a console prototype, using WASAPI loopback capture and a user-selected different output. For the application UI, the user explicitly requested selecting both first and second outputs; default the first picker to Windows' current default but allow a different active output. Keep later work within the active gate and do not imply future features are complete.

## Gates and stop conditions

1. G1 (day 1): console prototype plays one video on both devices. **User confirmed this gate passed on 2026-12-16.**
2. G2 (day 2): UI Start and Stop. **User reports testing is complete and the current app is working; they described a wired-source/Bluetooth-copy pair. Device models and test duration were not provided.**
3. G3 (day 3): source and second-device volume changes during playback; the 0–500 ms delay control remains unimplemented pending user confirmation.
4. G4 (day 4): unplugging either device does not crash.
5. G5 (day 5): automated tests pass and 20 minutes of playback has no growing delay or crash.
6. G6 (day 6): self-contained release runs on a second laptop without installing .NET.
7. G7 (day 7): submission links open in an incognito window.

Do not start a later gate until the user tests and confirms the current gate. The user's G1 confirmation was not accompanied by device models or detailed test notes; do not infer them.

## Delivery and evidence

The eventual delivery plan is a public GitHub repository with commit history, `AGENTS.md`, and `README.md`; a GitHub Release with a self-contained `win-x64` `TwoEars-win-x64.exe`; a Netlify site published from `/site`; and a Codex Evidence Pack. The user chose Netlify instead of GitHub Pages. Keep the visitor page separate from `docs/EVIDENCE.md` so the Evidence Pack is not part of the site deployment. The user reported hardware tests complete and working. The Netlify site is manually deployed and is not linked to the Git repository for continuous deployment. Do not invent repository, release, page, or commit links. Record only links that exist.

For this work, use `docs/EVIDENCE.md` as the Evidence Pack (the user's explicit replacement for the specification's generic `EVIDENCE.md` name). Include a summary table with Stage, Model, Reasoning level, Status, and Commit link, and sections for Understand, Plan, Build, Test, Review, Document, Ship, and Automate. For each section record task, exact prompt, model, reasoning level, why chosen, result, check, problems/fixes, and commit link. Mark stages not begun as `Not started`. Update evidence after every task. Record the model as GPT-6 and reasoning level as `unknown / not exposed` unless the user supplies a different label. Never fabricate results, checks, models, reasoning levels, or links.

## Collaboration rules

- Read the full feature specification before making project changes.
- Work on one gate at a time; stop after each gate for the user's real-device test.
- Never claim hardware behavior works unless the user confirms it.
- After each task, report changed files and suggest a commit message.
- Keep the product to exactly two devices and the volume controls independent. Attribute hardware conclusions to user reports and do not invent test details.
- Do not infer unresolved specification decisions: workshop lifecycle-stage names, submission deadline, physical test devices, or an organizer-provided evidence template. The user supplied the stage names and evidence format for this Evidence Pack.
