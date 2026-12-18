# TwoEars project instructions

## Scope

TwoEars is a Windows 10/11 x64 WinForms app that sends audio from exactly one source output to exactly one different copy output. Keep the scope to two devices. Do not add unrelated features.

## Implementation rules

- List and refresh active outputs. The copy must be active and have a different stable device ID from the source; reject missing or duplicate selections before starting.
- Keep source and copy volume controls independent. Source volume changes the Windows endpoint; copy volume changes only the routed stream.
- On disconnect or audio failure, stop safely, explain the error, and release resources. Stop and exit must clean up capture and playback.
- Keep audio in a bounded in-memory buffer. Do not save or transmit audio. Resample when the device formats require it.
- Starting audio temporarily routes Windows' default output to the source and restores it on Stop/exit while preserving a manual default change. This uses an undocumented Windows interface; avoid guarantees beyond recorded user tests.
- Do not claim synchronization or hardware compatibility beyond user-confirmed evidence.

## Current status

The user reports all project test stages are complete and the app is working, including testing the exact `v0.1.1` release executable. The wired-source/Bluetooth-copy pair was previously described. No device models or test durations were provided. Attribute hardware results to the user.

Current GitHub release: `v0.1.1`. The Netlify visitor page is manually deployed from `site/`; it is not connected for automatic GitHub deploys. Keep `docs/EVIDENCE.md` out of site uploads.

## Build and tests

Use .NET 10. From the repository root:

```powershell
dotnet build .\TwoEars.sln --configuration Release -m:1
dotnet test .\TwoEars.sln --configuration Release -m:1
```

`TwoEars.Tests` covers same-device rejection, required Start selections, and independent source/copy volume logic. These tests do not exercise Windows hardware.

## Evidence

Maintain `docs/EVIDENCE.md` as the Evidence Pack. Include the stage summary table and sections Understand, Plan, Build, Test, Review, Document, Ship, and Automate. For each, record task, **Prompt excerpt** when the full wording is unavailable, model, reasoning level, why chosen, result, check, problems/fixes, and clickable commit or run links. Do not invent history, links, device details, or test results.

Codex thread metadata for this task reports model ID `gpt-6-luna` (displayed as GPT-6) and reasoning effort `medium`. Record future model or reasoning changes when they occur.
