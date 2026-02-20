# Free HEIC Viewer 📷

**Apri foto HEIC, HEIF e AVIF su Windows con un semplice doppio clic.**

Un visualizzatore gratuito, veloce e leggero che non richiede codec aggiuntivi.
Funziona immediatamente: doppio clic sul file → foto aperta.

---

## ✨ Funzionalità

| Funzione | Dettaglio |
|---|---|
| **Doppio clic** | Associa automaticamente `.heic`, `.heif`, `.heics`, `.heifs`, `.hif`, `.avif` |
| **Visualizzazione** | Zoom (rotella mouse / +−), pan (trascina), adatta alla finestra (F) |
| **Navigazione** | Frecce ← → per scorrere le immagini nella cartella |
| **Rotazione** | Tasto R per ruotare di 90° |
| **Salva come** | Converti in PNG / JPEG / BMP con Ctrl+S |
| **Drag & Drop** | Trascina file direttamente nella finestra |
| **Tema scuro** | Interfaccia moderna e riposante per gli occhi |

## ⌨️ Scorciatoie tastiera

| Tasto | Azione |
|---|---|
| `←` / `→` | Immagine precedente / successiva |
| `+` / `−` | Zoom avanti / indietro |
| `F` | Adatta alla finestra |
| `1` | Dimensione reale (100%) |
| `R` | Ruota 90° |
| `Ctrl+O` | Apri file |
| `Ctrl+S` | Salva come (converti) |
| `Esc` | Chiudi |

---

## 🛠️ Requisiti di sviluppo

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (o superiore)
- Windows 10 versione 1809+ / Windows 11
- Visual Studio 2022 (consigliato) oppure qualsiasi editor + CLI

## 🚀 Build & Run

```bash
# Clona il repository
git clone https://github.com/tuouser/FreeHeicViewer.git
cd FreeHeicViewer

# Ripristina i pacchetti e compila
dotnet restore
dotnet build

# Esegui
dotnet run --project src/FreeHeicViewer/FreeHeicViewer/FreeHeicViewer.csproj

# Oppure esegui con un file HEIC
dotnet run --project src/FreeHeicViewer/FreeHeicViewer/FreeHeicViewer.csproj -- "C:\foto\IMG_1234.heic"
```

## 📦 Pubblicazione su Microsoft Store

### 1. Crea il pacchetto MSIX

In Visual Studio:

1. **Aggiungi** un progetto *Windows Application Packaging Project* (WAP) alla solution
2. Imposta il progetto WAP come *Set as Startup Project*
3. Aggiungi un *Reference* al progetto `FreeHeicViewer`
4. Sostituisci il `Package.appxmanifest` generato con quello in `packaging/Package.appxmanifest`
5. Aggiorna i campi `Identity Name` e `Publisher` con quelli del tuo account Partner Center
6. Aggiungi le immagini richieste nella cartella `Assets\` del progetto WAP:

| Asset | Dimensione |
|---|---|
| `StoreLogo.png` | 50×50 |
| `Square44x44Logo.png` | 44×44 |
| `Square71x71Logo.png` | 71×71 |
| `Square150x150Logo.png` | 150×150 |
| `Square310x310Logo.png` | 310×310 |
| `Wide310x150Logo.png` | 310×150 |
| `SplashScreen.png` | 620×300 |
| `heic-icon.png` | 64×64 (icona associazione file) |

7. Build → Publish → Create App Packages → Microsoft Store

### 2. Pubblica su Partner Center

1. Vai su [Partner Center](https://partner.microsoft.com/dashboard)
2. Crea una nuova app con il nome **Free HEIC Viewer**
3. Carica il pacchetto `.msixupload`
4. Compila la scheda Store (screenshot, descrizione, ecc.)
5. Invia per la certificazione

### Alternativa: Self-contained EXE

```bash
dotnet publish src/FreeHeicViewer/FreeHeicViewer/FreeHeicViewer.csproj \
    -c Release \
    -r win-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true
```

L'eseguibile sarà in `bin/Release/net8.0-windows/win-x64/publish/`.

---

## 📋 Architettura

```
FreeHeicViewer/
├── FreeHeicViewer.sln
├── README.md
├── packaging/
│   └── Package.appxmanifest       ← Manifest MSIX per lo Store
└── src/FreeHeicViewer/FreeHeicViewer/
    ├── FreeHeicViewer.csproj
    ├── App.xaml / App.xaml.cs      ← Entry point, gestione avvio
    ├── MainWindow.xaml / .cs       ← UI principale (visualizzatore)
    ├── Services/
    │   └── ImageService.cs         ← Decodifica HEIC via Magick.NET
    └── Helpers/
        └── FileAssociationHelper.cs← Registrazione estensioni (non-MSIX)
```

### Dipendenze

| Pacchetto | Scopo |
|---|---|
| [Magick.NET-Q8-AnyCPU](https://github.com/dlemstra/Magick.NET) | Decodifica HEIC/HEIF/AVIF (include libheif nativo) |

---

## 📄 Licenza

MIT License – Libero per uso personale e commerciale.
