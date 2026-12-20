<div align="center">

**English** · [Italiano](README.it.md)

# 📡 Windows WiFi Migrator Tool

**Move all your Wi-Fi networks, passwords included, from one Windows PC to another.**

![Version](https://img.shields.io/badge/version-2.0-1CA4E2)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0B2A4A)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-0B2A4A)
![License](https://img.shields.io/badge/license-MIT-1CA4E2)
![Installation](https://img.shields.io/badge/installation-none-2EA043)

### [⬇️ Download the latest version](https://github.com/phtech-it/WiFiMigrator/releases/latest)

<img src="docs/img/en/main.png" width="760" alt="WWMT main window with the list of networks">

</div>

A single `.exe`, nothing to install: run it, export the networks from the old PC and import them on the new one.

## Features

| | |
|---|---|
| 📤 **Export** | All networks or only the ticked ones, as standard Windows XML files |
| 📥 **Import** | Every profile in a folder, available to all users of the PC |
| 📱 **QR code** | Scan it with a phone to connect without typing the password |
| 📄 **Report** | A sheet with networks, passwords and QR codes, to print or save as PDF |
| 🔍 **Search** | Filter by name; ticks are kept when the filter changes |
| 🌐 **Two languages** | English and Italian, chosen from Windows or the *Language* menu |
| 📖 **Guide** | Built-in manual, available offline with `F1` |
| 🗑 **Cleanup** | Deletes backups containing passwords when you no longer need them |

<div align="center">
<img src="docs/img/en/qr.png" height="360" alt="QR code of a network"> &nbsp; <img src="docs/img/en/report.png" height="360" alt="Wi-Fi credentials report">
</div>

<div align="center">
<img src="docs/img/en/guide.png" width="620" alt="Quick guide built into the app">
</div>

## Moving from one PC to another

1. **On the old PC** run `WiFiMigrator.exe`, accept the administrator prompt and choose **Export all**.
2. **Copy the backup folder** and `WiFiMigrator.exe` to a USB drive.
3. **On the new PC** run the app, choose **Import from folder** and select the backup.
4. **Delete the backup**: the app offers to do it after importing. Delete the copy left on the old PC too.

> [!WARNING]
> XML files, reports and QR codes contain passwords **in plain text**. Do not send them by email or leave them in shared folders.

## Requirements

- Windows 11, or Windows 10 version 1903 or later. .NET Framework 4.8 is already included.
- A Wi-Fi adapter.
- Administrator rights, needed to read the passwords.

## FAQ

**Windows shows "Windows protected your PC".**
The executable is not digitally signed yet. If the file comes from a trusted source: *More info* → *Run anyway*.

**An enterprise network was imported but asks for credentials.**
This is expected: Enterprise (802.1X) networks use a personal login that is not part of the profile and must be entered again.

**A password starts or ends with a space.**
Windows removes those spaces on import: in this rare case, enter the password manually.

**Where are settings and logs stored?**
In `%LocalAppData%\PHTech\WWMT\`. The log contains network names, never passwords.

## Shortcuts

| Keys | Action | Keys | Action |
|---|---|---|---|
| `F1` | Quick guide | | |
| `F5` | Refresh | `Ctrl+F` | Search |
| `Ctrl+Q` | Show QR | `Ctrl+A` | Select all |
| `Ctrl+R` | Create report | `Ctrl+C` | Copy password |

## More

- [Changelog](CHANGELOG.md)
- [Developer guide](docs/DEVELOPMENT.md)
- [MIT License](LICENSE)
- [Third-party licenses](THIRD-PARTY-NOTICES.txt)

---

<div align="center">

### Developed by PHTech.it

IT consultant

[![Website](https://img.shields.io/badge/Website-www.phtech.it-1CA4E2)](https://www.phtech.it)
[![GitHub](https://img.shields.io/badge/GitHub-phtech--it-0B2A4A?logo=github)](https://github.com/phtech-it)

© 2026 PHTech.it

</div>
