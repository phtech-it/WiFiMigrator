# Developer guide

**English** · [Italiano](SVILUPPO.md)

## Structure

```
├─ src/
│  ├─ Program.cs            Startup, .NET 4.8 check, loading QRCoder from resources
│  ├─ app.manifest          Administrator request and DPI
│  ├─ Core/
│  │  ├─ WlanService.cs     Read, export and import through wlanapi.dll
│  │  ├─ WifiProfile.cs     WLANProfile XML parsing
│  │  ├─ WifiQr.cs          QR content and image
│  │  ├─ ReportBuilder.cs   HTML report
│  │  ├─ AppSettings.cs     User settings
│  │  ├─ L.cs               Italian and English texts
│  │  └─ AppInfo.cs         Version shown in the interface
│  └─ UI/
│     ├─ MainForm.cs        Main window
│     ├─ QrForm.cs          QR window
│     ├─ HelpForm.cs        Built-in quick guide (texts included)
│     ├─ AboutForm.cs       About window
│     └─ NativeUi.cs        Modern folder picker and placeholder text
├─ assets/                  Icon and the script that generates it
├─ docs/                    Documentation and images
└─ build.ps1                Builds and creates the zip to distribute
```

## Building

Requires the .NET 10 SDK, which also builds for .NET Framework 4.8.

```powershell
.\build.ps1
```

Creates `dist\WiFiMigrator.exe` and `wwmt-<version>.zip` in the parent folder. For a quick test build: `dotnet build`.

## Technical choices

- **.NET Framework 4.8** because it is already part of Windows: the app is often used on freshly installed PCs with no network.
- **wlanapi.dll instead of `netsh`**: structured data, no dependency on the Windows language, and no commands built from network names, which would be a risk in an elevated process.
- **QRCoder embedded** in the exe as a resource, so there is a single file to distribute. Embed any new library the same way in the `.csproj`.
- **System DPI** rather than per-monitor: on .NET Framework the latter would need an `.exe.config` file next to the exe.

## Texts and languages

Every text is written in both languages, side by side: `L.T("Chiudi", "Close")`. The quick guide has two parallel lists in `HelpForm.cs`. When the language changes, the main window is recreated, keeping its position, filter and ticks.

## New version

1. Update the number in `WiFiManager.csproj`, `src/app.manifest` and `src/Core/AppInfo.cs`, plus the badge in `README.md` and `README.it.md`.
2. Add the changes to `CHANGELOG.md`, in both languages.
3. Run `build.ps1` and test export and import on a real PC.
4. Distribute the zip through a GitHub Release: binaries do not belong in the repository.
