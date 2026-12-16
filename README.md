# TwoEars

TwoEars is a Windows app that captures audio from one output device and plays a copy through a second output device. Audio processing is local and is not saved.

## Current status

- G1 console prototype: the user reported that it works on their hardware.
- WinForms app: implemented; first-device routing, output restoration, second-device volume, and latency still need the user's hardware check.
- Windows default output switching uses an undocumented Windows COM interface. Verify it on the target Windows system before relying on it.
- No release package is available yet.

## Requirements

- Windows 10 or 11 x64
- .NET 10 SDK
- Two active and distinct audio output devices

## Run the app from source

From the repository root:

```powershell
dotnet run --project .\TwoEars.App\TwoEars.App.csproj
```

Choose the first/source output and a different second output, then select **Start**. Windows audio is temporarily routed to the selected first output while TwoEars runs. Stop playback to restore the previous Windows output. The second-device slider controls the copied stream.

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

The app requests low capture and playback buffer times, but this does not guarantee zero end-to-end delay. Device drivers and Bluetooth can add latency. No synchronization or latency result is claimed until verified on hardware.

## Project records

- [Project instructions](AGENTS.md)
- [Codex Evidence Pack](docs/EVIDENCE.md)

