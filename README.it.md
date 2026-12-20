<div align="center">

[English](README.md) · **Italiano**

# 📡 Windows WiFi Migrator Tool

**Porta tutte le reti Wi-Fi, password comprese, da un PC Windows a un altro.**

![Versione](https://img.shields.io/badge/versione-2.0-1CA4E2)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0B2A4A)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-0B2A4A)
![Licenza](https://img.shields.io/badge/licenza-MIT-1CA4E2)
![Installazione](https://img.shields.io/badge/installazione-nessuna-2EA043)

### [⬇️ Scarica l'ultima versione](https://github.com/phtech-it/WiFiMigrator/releases/latest)

<img src="docs/img/it/main.png" width="760" alt="Finestra principale di WWMT con l'elenco delle reti">

</div>

Un solo file `.exe`, niente da installare: si avvia, si esportano le reti dal vecchio PC e si importano nel nuovo.

## Cosa fa

| | |
|---|---|
| 📤 **Esporta** | Tutte le reti o solo quelle spuntate, in file XML standard di Windows |
| 📥 **Importa** | Tutti i profili di una cartella, validi per ogni utente del PC |
| 📱 **QR code** | Si inquadra col telefono e ci si connette senza digitare la password |
| 📄 **Report** | Scheda con reti, password e QR, da stampare o salvare in PDF |
| 🔍 **Ricerca** | Filtro per nome; le spunte restano anche cambiando filtro |
| 🌐 **Due lingue** | Italiano e inglese, scelti in base a Windows o dal menu *Lingua* |
| 📖 **Guida** | Manuale integrato, consultabile anche senza rete con `F1` |
| 🗑 **Pulizia** | Elimina i backup con le password quando non servono più |

<div align="center">
<img src="docs/img/it/qr.png" height="360" alt="QR code di una rete"> &nbsp; <img src="docs/img/it/report.png" height="360" alt="Report delle credenziali Wi-Fi">
</div>

<div align="center">
<img src="docs/img/it/guide.png" width="620" alt="Guida rapida integrata nell'app">
</div>

## Migrare da un PC all'altro

1. **Sul vecchio PC** avvia `WiFiMigrator.exe`, conferma la richiesta di amministratore e scegli **Esporta tutti**.
2. **Copia la cartella** di backup e `WiFiMigrator.exe` su una chiavetta USB.
3. **Sul nuovo PC** avvia l'app, scegli **Importa da cartella** e seleziona il backup.
4. **Elimina il backup**: dopo l'import l'app propone di farlo. Cancella anche la copia rimasta sul vecchio PC.

> [!WARNING]
> I file XML, il report e i QR contengono le password **in chiaro**. Non inviarli per email e non lasciarli in cartelle condivise.

## Requisiti

- Windows 11, oppure Windows 10 dalla versione 1903. .NET Framework 4.8 è già incluso.
- Una scheda Wi-Fi.
- I privilegi di amministratore, necessari per leggere le password.

## Domande frequenti

**Windows mostra "PC protetto da Windows".**
L'eseguibile non è ancora firmato digitalmente. Se il file arriva da una fonte fidata: *Ulteriori informazioni* → *Esegui comunque*.

**Una rete aziendale è stata importata ma chiede le credenziali.**
È normale: le reti Enterprise (802.1X) usano un accesso personale, che non fa parte del profilo e va reinserito.

**Una password inizia o finisce con uno spazio.**
Windows rimuove quegli spazi durante l'import: in questo caso raro la password va reinserita a mano.

**Dove sono impostazioni e log?**
In `%LocalAppData%\PHTech\WWMT\`. Il log contiene i nomi delle reti, mai le password.

## Scorciatoie

| Tasti | Azione | Tasti | Azione |
|---|---|---|---|
| `F1` | Guida rapida | | |
| `F5` | Aggiorna | `Ctrl+F` | Cerca |
| `Ctrl+Q` | Mostra QR | `Ctrl+A` | Seleziona tutte |
| `Ctrl+R` | Genera report | `Ctrl+C` | Copia password |

## Altro

- [Novità delle versioni](CHANGELOG.md)
- [Guida per chi sviluppa](docs/SVILUPPO.md)
- [Licenza MIT](LICENSE)
- [Licenze di terze parti](THIRD-PARTY-NOTICES.txt)

---

<div align="center">

### Sviluppato da PHTech.it

Consulente IT

[![Sito web](https://img.shields.io/badge/Sito_web-www.phtech.it-1CA4E2)](https://www.phtech.it)
[![GitHub](https://img.shields.io/badge/GitHub-phtech--it-0B2A4A?logo=github)](https://github.com/phtech-it)

© 2026 PHTech.it

</div>
