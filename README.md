# TwoEars

TwoEars is a Windows desktop app that routes audio from one selected output (the source) to one different output (the copy). Each device has its own volume control. Audio is processed locally and is not saved.

## Features

- Lists active audio outputs and lets you refresh the list.
- Uses one source and one distinct copy device; the copy cannot be the source.
- Provides Start and Stop controls and a separate volume control for each device.
- Stops safely on audio errors or disconnects and releases audio resources on Stop and exit.
- Keeps audio in a bounded in-memory buffer.

The source volume control changes the source output's Windows endpoint volume. The copy volume control changes only the copied stream.

![TwoEars app showing one source and one copy device](docs/images/twoears-app.png)

## Requirements

- Windows 10 or 11 x64
- .NET 10 SDK to build from source
- Two active, distinct audio output devices

## Run from source

```powershell
dotnet run --project .\TwoEars.App\TwoEars.App.csproj
```

Choose the source and a different copy output, then select **Start**. Starting audio temporarily switches the Windows default output to the selected source. This relies on an undocumented Windows interface.

## Build and test

```powershell
dotnet build .\TwoEars.sln --configuration Release -m:1
dotnet test .\TwoEars.sln --configuration Release -m:1
```

Tests cover distinct-device and Start-selection rules plus independent source/copy volume state. They do not exercise Windows audio hardware.

## Known limits

- In the user's wired-headphone and Bluetooth-headphone test, the copy was about one second behind the source.
- TwoEars does not currently have a delay control.
- Windows default-output switching uses an undocumented Windows interface. Test it on this laptop and another laptop.
- TwoEars does not guarantee synchronization or zero delay; Bluetooth transport latency depends on the device.

## How TwoEars differs from Windows Shared Audio

Windows Shared Audio uses compatible Bluetooth LE Audio accessories to share audio between two Bluetooth devices. TwoEars lets you choose one Windows output as the source and one different output as the copy, with independent volume controls; the copy can be a separate wired, USB, or Bluetooth output. Shared Audio's requirements depend on LE Audio support in the Windows device, drivers, and accessories. [Microsoft's Shared Audio overview](https://blogs.windows.com/windows-insider/2025/10/31/extending-bluetooth-le-audio-on-windows-11-with-shared-audio-preview/) · [LE Audio requirements](https://support.microsoft.com/en-us/windows/hardware/bluetooth/check-if-a-windows-11-device-supports-bluetooth-low-energy-audio).

## Download

Download the latest self-contained Windows release: [TwoEars-win-x64.exe](https://github.com/tanishq231/TwoEars/releases/latest/download/TwoEars-win-x64.exe).

The visitor page is published at [twoears.netlify.app](https://twoears.netlify.app). The site is manually deployed and is not connected to GitHub for automatic deploys. To update it, upload only the contents of `site/`; `docs/EVIDENCE.md` is not part of the visitor site.

The published app targets Windows 10/11 x64 and is packaged as a single file.

## Project layout

```text
TwoEars/
├── TwoEars.sln
├── TwoEars.App/          WinForms application
├── TwoEars.Core/         Audio routing and device handling
├── TwoEars.Tests/        Automated routing and volume tests
├── docs/                 Evidence and project records
├── site/                 Netlify visitor page
├── .github/workflows/    Release automation
├── netlify.toml          Netlify publish configuration
├── AGENTS.md             Project development rules
└── README.md             Project overview
```

## Project records

- [Project instructions](AGENTS.md)
- [Codex Evidence Pack](docs/EVIDENCE.md)

Future work: Experiments with more than two devices showed reliability and sync problems and were not included.
