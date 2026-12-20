# Guida per chi sviluppa

[English](DEVELOPMENT.md) · **Italiano**

## Struttura

```
├─ src/
│  ├─ Program.cs            Avvio, controllo .NET 4.8, caricamento di QRCoder dalle risorse
│  ├─ app.manifest          Richiesta di amministratore e DPI
│  ├─ Core/
│  │  ├─ WlanService.cs     Lettura, export e import tramite wlanapi.dll
│  │  ├─ WifiProfile.cs     Interpretazione dell'XML WLANProfile
│  │  ├─ WifiQr.cs          Contenuto e immagine dei QR
│  │  ├─ ReportBuilder.cs   Report HTML
│  │  ├─ AppSettings.cs     Impostazioni utente
│  │  ├─ L.cs              Testi in italiano e inglese
│  │  └─ AppInfo.cs         Versione mostrata nell'interfaccia
│  └─ UI/
│     ├─ MainForm.cs        Finestra principale
│     ├─ QrForm.cs          Finestra del QR
│     ├─ HelpForm.cs        Guida rapida integrata (testi compresi)
│     ├─ AboutForm.cs       Informazioni
│     └─ NativeUi.cs        Scelta cartella moderna e testo segnaposto
├─ assets/                  Icona e script che la genera
├─ docs/                    Documentazione e immagini
└─ build.ps1                Compila e crea lo zip da distribuire
```

## Compilare

Serve l'SDK .NET 10 (compila anche per .NET Framework 4.8).

```powershell
.\build.ps1
```

Crea `dist\WiFiMigrator.exe` e lo zip `wwmt-<versione>.zip` nella cartella superiore a questa. Per una semplice compilazione di prova: `dotnet build`.

## Scelte tecniche

- **.NET Framework 4.8** perché è già in Windows: l'app serve spesso su PC appena reinstallati e senza rete.
- **wlanapi.dll invece di `netsh`**: dati strutturati, nessuna dipendenza dalla lingua di Windows e nessun comando costruito con nomi di rete, che in un processo elevato sarebbe un rischio.
- **QRCoder incorporato** nell'exe come risorsa, per distribuire un solo file. Una nuova libreria va incorporata allo stesso modo nel `.csproj`.
- **DPI di sistema** e non per singolo monitor: in .NET Framework richiederebbe un file `.exe.config` accanto all'exe.

## Testi e lingue

Ogni testo si scrive nelle due lingue, uno accanto all'altro: `L.T("Chiudi", "Close")`. La guida rapida ha due elenchi paralleli in `HelpForm.cs`. Al cambio lingua la finestra principale viene ricreata, mantenendo posizione, filtro e spunte.

## Nuova versione

1. Aggiorna il numero in `WiFiManager.csproj`, `src/app.manifest` e `src/Core/AppInfo.cs`, più il badge in `README.md` e `README.it.md`.
2. Aggiungi le novità in `CHANGELOG.md`, in entrambe le lingue.
3. Esegui `build.ps1` e prova export e import su un PC reale.
4. Distribuisci lo zip con una Release di GitHub: i binari non vanno nel repository.
