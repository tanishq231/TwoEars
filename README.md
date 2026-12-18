# TwoEars

TwoEars is a Windows app that captures audio from one output device and plays it through one separate copy device. Each device has its own volume control. Audio processing is local and is not saved.

## Folder map

```text
TwoEars/
├── TwoEars.sln                    Open all projects in Visual Studio
├── TwoEars.App/                   Windows desktop interface
├── TwoEars.Core/                  Audio routing and device code
├── TwoEars.G1/                    Original console proof of concept
├── docs/                          Codex Evidence Pack and project records
├── site/                          One-page visitor download website
├── .github/workflows/             Windows release automation
├── netlify.toml                   Netlify publish folder configuration
├── AGENTS.md                      Project rules and development scope
└── README.md                      Project overview and instructions
```

Local-only folders such as `.vs/` (Visual Studio cache), `.codetemp/` (temporary build checks), and `artifacts/` (locally published app) are generated during development and ignored by Git. They are not source code.

## Netlify website

Connect this GitHub repository in Netlify. The included `netlify.toml` sets `site/` as the publish directory; no build command is needed. Netlify will publish `site/index.html` and redeploy when the connected branch is updated.

For manual drag-and-drop deployment, upload the contents of `site/` (currently just `index.html`). `docs/EVIDENCE.md` stays in the repository and is not part of the site upload.

## Current status

- G1 console prototype: the user confirmed G1 worked on hardware on 2026-12-16; this does not verify the current WinForms app.
- WinForms audio: the user confirmed the current two-device build plays correctly on one wired-source and Bluetooth-copy pair. Device models and test duration were not recorded; this does not verify another laptop or every routing, volume, disconnect, and long-duration case.
- Windows default output switching relies on an undocumented Windows interface. The user must test it on this laptop and another laptop before relying on it.
- The specified 0–500 ms delay slider for the second device does not currently exist. It has not been added pending user confirmation.
- The `v0.1.0` GitHub Release contains a self-contained `win-x64` executable.
- Netlify files are prepared locally; deployment is pending a Netlify connection in this environment.
- See [the hardware check](docs/HARDWARE-CHECKLIST.md) for cases not included in the user's confirmation.

Future work: Experiments with more than two devices showed reliability and sync problems and were not included.

## Download for regular users

Download the latest single-file app release here:

`https://github.com/tanishq231/TwoEars/releases/latest/download/TwoEars-win-x64.exe`

The one-page user guide is in [`site/index.html`](site/index.html) and is configured for Netlify deployment.

## Requirements

- Windows 10 or 11 x64
- .NET 10 SDK
- Two active and distinct audio output devices

## Run the app from source

From the repository root:

```powershell
dotnet run --project .\TwoEars.App\TwoEars.App.csproj
```

Choose the first/source output, select a different second output, then select **Start**. TwoEars attempts to route Windows audio to the selected first output and restore the previous output on Stop. The source volume slider changes that output's Windows volume; the second-device slider changes only the copied stream. Test routing and restoration on both laptops before relying on them.

## Run the G1 console prototype

```powershell
dotnet run --project .\TwoEars.G1\TwoEars.G1.csproj
```

Follow the console prompts to choose an output distinct from the default source.

## Build

```powershell
dotnet build .\TwoEars.App\TwoEars.App.csproj
dotnet build .\TwoEars.G1\TwoEars.G1.csproj
```

## Publish a Windows release

Push a version tag such as `v0.1.0` to trigger `.github/workflows/create-release.yml`. The workflow publishes a self-contained, single-file `win-x64` executable and attaches it to a GitHub Release. GitHub Actions needs the repository's default `GITHUB_TOKEN` with contents write permission, as declared in the workflow.

The app requests low capture and playback buffer times, but this does not guarantee zero end-to-end delay. Device drivers and Bluetooth can add latency. No synchronization or latency result is claimed until verified on hardware.

## Project records

- [Project instructions](AGENTS.md)
- [Codex Evidence Pack](docs/EVIDENCE.md)

