# TwoEars — Feature Specification

```yaml
artifact_id: FEATURE-TWOEARS-001
artifact_type: Feature Specification
version: 1.0
status: Draft
timebox: 7 days
platform: Windows 10/11 desktop (x64)
stack: C#, .NET 10, WinForms, NAudio, xUnit
implementation_status: Not started
generation_authorized: true
```

## 1. Purpose

TwoEars lets two people listen to one laptop on two separate audio devices, for example a Bluetooth earphone set and a wired set, each with their own volume. It is a small local desktop app. Nothing in this document has been built or measured yet.

## 2. Scope

### 2.1 In scope

- List the active Windows audio output devices.
- Show the current default device as the **source**.
- Let the user choose a different **second** device.
- Capture the source with WASAPI loopback and play it on the second device.
- Start and Stop.
- A volume slider for each device.
- A delay slider (0–500 ms) for the second device only.
- Clear messages for missing, disconnected or unsupported devices.
- A self-contained release and a one-page download site.

### 2.2 Out of scope

Accounts, cloud services, AI features inside the app, recording or saving audio, more than two devices, custom drivers, mobile or macOS versions, themes, auto-update.

### 2.3 Open decisions (do not infer)

- **OPEN-001:** names of all eight lifecycle stages required by the competition. Take them from the workshop material.
- **OPEN-002:** exact submission deadline.
- **OPEN-003:** which two physical devices will be used for testing.
- **OPEN-004:** format of the Codex Evidence Pack, if the organiser gives a template.

## 3. User process

1. The user connects two audio devices.
2. The user opens TwoEars. The source is shown automatically.
3. The user picks the second device and presses Start.
4. Both listeners adjust volume. The user adjusts delay if needed.
5. The user presses Stop or closes the app.

## 4. Business rules

| ID | Rule |
|---|---|
| BR-001 | The second device must never be the source device, to prevent feedback. |
| BR-002 | Start is disabled until a valid second device is selected. |
| BR-003 | Delay applies only to the second device. The UI must say it cannot delay the source. |
| BR-004 | If either device disconnects, stop safely, explain why and do not crash. |
| BR-005 | If the Windows default device changes while running, stop and ask the user to start again. |
| BR-006 | Audio is held only in a short memory buffer. It is never written to disk or sent over a network. |
| BR-007 | The buffer must be bounded, so delay does not grow during long playback. |
| BR-008 | Stop and app exit release all audio resources. |

## 5. Workflow states

| State | Event | Next state |
|---|---|---|
| Idle | Valid device selected | Ready |
| Ready | Start | Running |
| Running | Stop | Ready |
| Running | Disconnect, default change or audio error | Error |
| Error | User refreshes devices | Idle |

## 6. Capabilities

| ID | Capability | Requirement | Status |
|---|---|---|---|
| CAP-001 | Device listing and refresh | BR-001, BR-002 | Not started |
| CAP-002 | Loopback capture and playback | BR-006, BR-007 | Not started |
| CAP-003 | Volume control | §2.1 | Not started |
| CAP-004 | Delay control | BR-003, BR-007 | Not started |
| CAP-005 | Disconnect and error handling | BR-004, BR-005, BR-008 | Not started |
| CAP-006 | Packaging and download page | §9 | Not started |

## 7. Technical guidance

- Projects: `TwoEars.App` (UI), `TwoEars.Core` (logic), `TwoEars.Tests`.
- Use `WasapiLoopbackCapture`, `BufferedWaveProvider` and `WasapiOut`; resample if the two formats differ.
- Keep device and delay logic behind interfaces so it can be tested without hardware.
- Do not block the UI thread.
- Verify on real hardware whether the source volume slider also changes the captured copy.
- Protected video or some audio modes may not be captured. Test and record the result.

## 8. Acceptance gates

| Gate | Day | Pass condition |
|---|---|---|
| G1 | 1 | A console prototype plays one video on both devices. Do not build UI before this passes. |
| G2 | 2 | Start and Stop work from the UI. |
| G3 | 3 | Volume and delay change during playback. |
| G4 | 4 | Unplugging either device does not crash the app. |
| G5 | 5 | Automated tests pass and 20 minutes of playback shows no growing delay or crash. |
| G6 | 6 | The release runs on a second laptop without installing .NET. |
| G7 | 7 | All submission links open in an incognito window. |

## 9. Delivery

- Public GitHub repository with commit history, `AGENTS.md` and `README.md`.
- GitHub Release containing `TwoEars.zip`, a self-contained win-x64 build.
- GitHub Pages site in `/docs` with a "Download for Windows" button. Mention that Windows may warn about an unknown publisher.
- Codex Evidence Pack: for each stage, the prompt, model, reasoning level and why, result, checks, fixes and commit link.

## 10. Instructions for Codex

1. Read this whole file first and create `AGENTS.md` from it.
2. Work on one gate at a time, starting with G1. Stop after each gate so the user can test on real devices.
3. Do not add anything listed in §2.2 or decide anything in §2.3.
4. Never claim a hardware behaviour works unless the user has confirmed it.
5. After each gate, list changed files, how to test, and known limits. Suggest a commit message.
6. Record real entries in `EVIDENCE.md`. Do not invent results.

## 11. Version history

| Version | Status | Change |
|---|---|---|
| 1.0 | Draft | Initial specification |
