<p align="center">
  <img src="Assets/icon.png" width="96" alt="Ikehack icon" />
</p>

<h1 align="center">Ikehack</h1>

<p align="center">
  <b>Studio 3D & CAD export for flat-pack furniture — STL · STEP · Fusion 360 · OBJ</b><br/>
  <i>Studio 3D et export CAO pour meubles en kit — STL · STEP · Fusion 360 · OBJ</i>
</p>

<p align="center">
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%20%7C%20macOS-0f62fe" />
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10.0-512bd4" />
  <img alt="UI" src="https://img.shields.io/badge/UI-WPF%20%2B%20WebView2-0f62fe" />
  <img alt="Version" src="https://img.shields.io/badge/version-1.3.1-2ea44f" />
  <img alt="License" src="https://img.shields.io/badge/license-MIT-2ea44f" />
</p>

<p align="center">
  <b>Download / Télécharger</b><br/>
  <a href="https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-v1.3.1-win-x64.zip"><b>Windows 10/11 x64 · v1.3.1 (ZIP)</b></a>
  &nbsp;·&nbsp;
  <a href="https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-1.3.1-macOS-Apple-Silicon.zip"><b>Mac Apple Silicon · v1.3.1 (ZIP)</b></a>
</p>

<p align="center">
  <a href="#-english">🇬🇧 English</a> · <a href="#-français">🇫🇷 Français</a>
</p>

![Ikehack — 3D studio with dimensions](docs/screenshots/01-studio.png)

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/03-notice-pas-a-pas.png" alt="Step-by-step assembly guide" /><br/><sub><b>Step-by-step guide</b> · notice pas à pas animée</sub></td>
    <td width="50%"><img src="docs/screenshots/02-eclate-pieces.png" alt="Exploded view with part labels" /><br/><sub><b>Exploded parts</b> · éclaté et repères des pièces</sub></td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/04-export-cao.png" alt="CAD export options" /><br/><sub><b>CAD export</b> · STEP, Fusion 360, STL, ZIP, OBJ</sub></td>
    <td><img src="docs/screenshots/05-debit-pieces.png" alt="Bill of materials" /><br/><sub><b>Bill of materials</b> · fiche de débit et quincaillerie</sub></td>
  </tr>
  <tr>
    <td colspan="2"><img src="docs/screenshots/06-theme-sombre.png" alt="Dark theme" /><br/><sub><b>Dark theme</b> · thème sombre</sub></td>
  </tr>
</table>

---

## 🇬🇧 English

### Workshop · version 1.3.1

Open **Atelier de fabrication** to design rectangular cabinets in millimetres. Use the selected model as a dimensional starting point, save an editable project, plan cuts and estimate purchases. Add drawers, doors, handles and dowels, inspect drilling patterns, and compare shelf deflection and overturning scenarios. The [workshop guide](docs/ATELIER.md) covers the fabrication PDF, DXF, CSV and 3MF outputs. Both the Windows and Mac downloads include the workshop.

### Mac with Apple Silicon

The [macOS build guide](docs/MACOS.md) covers the native app, local testing and platform differences. The Mac version uses the system voices.

### Overview

**Ikehack** is a standalone desktop app that turns well-known flat-pack furniture models into
**interactive step-by-step 3D assembly guides** and **CAD-ready files**. Pick a model from the catalog
(or type its name in the top bar), resize it parametrically, walk through the assembly steps, then export the
whole piece — or a single panel — to STL for 3D printing, STEP for CAD, a Fusion 360 Python script for a
simplified panel model, or OBJ for rendering.

Ikehack works offline without an account and has no built-in telemetry. WebView2, WebKit and the operating system may perform their own updates, security checks and diagnostics. See [local data and removal](SECURITY.md). In the workshop, **Effacer le brouillon…** clears the local draft and undo history without deleting saved files.

### Features

| Area | What you get |
|---|---|
| **Catalog** | 2,225 catalog entries built on 18 parametric archetypes (KALLAX, BILLY, MALM, PAX, HEMNES, BESTÅ, LACK, ALEX, BRIMNES, EKET…) grouped by category: cubes, bookcases, chests, wardrobes, TV units, desks/tables, beds, chairs. Live text filter (`KALLAX`, `77x77`…). |
| **Quick search** | Type a name or dimensions in the top bar (e.g. `KALLAX`, `BILLY 80x202`) to open the first matching model, or paste the link of an IKEA product page: the name is read from the address, offline. Article codes typed alone are not recognized (the catalog has no article numbers). |
| **3D stage** | Real-time viewer with orbit / zoom, view reset (`R`), part isolation and an exploded “show all” mode. |
| **Interactive guide** | Step-by-step assembly with animated hardware (dowels, screws, cam locks…), playback speed 0.6× → 2×, pause/resume **assembly steps translated into French** and read aloud by a natural-sounding **local voice** (Piper “siwis” via sherpa-onnx on Windows, installed voices on Mac and as fallback on Windows). |
| **Parametric editing** | Width / height / depth sliders and archetype-specific options (shelves, drawer rows & columns, knobs, plinth…). Create a **custom piece** from any archetype, or reset to the original spec. |
| **Bill of materials** | Panels and hardware with labels, sizes and quantities — exportable to **CSV**. |
| **CAD export** | **STL** (binary) · **STEP AP214** · **Fusion 360 Python script** (editable bodies) · **OBJ + MTL** · **ZIP pack** with one file per part. |
| **Export options** | Scale 1:1 (native mm), 1:5, 1:10, 1:12 (doll house), 1:20 (architecture) · drill holes on/off · hardware on/off · Z-up orientation · export of the isolated part only. |
| **Quality of life** | Light / dark theme, “Show in folder” after each export, keyboard shortcuts. |

### Keyboard shortcuts

| Key | Action |
|---|---|
| `→` / `←` | Next / previous assembly step |
| `R` | Reset the 3D view |
| `Esc` | Leave part isolation |
| `Enter` (in the top search field) | Open the first matching model |

### Installation

#### Mac · Apple Silicon · macOS 14 or later

1. [Download Ikehack 1.3.1 for Mac (ZIP)](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-1.3.1-macOS-Apple-Silicon.zip).
2. Unzip the file, drag **Ikehack** into **Applications**, then open it.

The app is signed with Developer ID and notarized by Apple. [Release notes and SHA-256](https://github.com/technapa/Ikehack/releases/tag/v1.3.1-r1)

#### Windows · x64

1. [Download Ikehack 1.3.1 for Windows (ZIP)](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-v1.3.1-win-x64.zip).
2. Extract it anywhere (e.g. `C:\App\Ikehack\`).
3. Run `Ikehack.exe`.

**Requirements:** Windows 10/11 x64 and the
[Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)
(already installed on Windows 11). The release build is self-contained: no .NET install needed.

The executable is not code-signed: on first launch Windows SmartScreen may show “Windows protected your PC”.
Compare the ZIP's SHA-256 with the [Windows checksum](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-v1.3.1-win-x64.zip.sha256). If it matches and you trust the download, select **More info → Run anyway**.

Exports are written to `C:\App\Ikehack\Exports\` by default (a save dialog lets you choose another place).

### Using the exports

- **STL** → slicer (PrusaSlicer, Bambu Studio, Cura…). Use 1:10 or 1:12 for a printable miniature.
- **STEP** → Fusion 360, FreeCAD, SolidWorks, Onshape… (File › Open / Import).
- **Fusion 360 script (`.py`)** → Fusion 360 › *Utilities › Scripts and Add-ins › +* → select the file → *Run*.
  Each panel becomes a separate, editable body.
- **OBJ + MTL** → Blender, 3ds Max, any renderer.
- **ZIP pack** → one STL per part, handy for CNC / laser cutting or printing parts separately.

### Build from source

```powershell
git clone https://github.com/technapa/Ikehack.git
cd Ikehack
python tools/fetch_voice.py   # optional: offline neural French voice (~85 MB, checksums pinned)
dotnet build -c Release
dotnet run
```

Without `Voice/`, narration falls back to the Windows voices.

Self-contained publish (as used for releases):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

Built-in checks:

```powershell
# Writes STL / STEP / Fusion / OBJ / ZIP sample files from a KALLAX 2x2 test plan
Ikehack.exe --test-export C:\Temp\IkehackTest

# Starts the UI, triggers the quick exports and saves a screenshot, then quits
Ikehack.exe --smoke-test C:\Temp\smoke_ui.png
```

Run the regression tests locally. They cover CAD exports, WebView2 security, translation, voice,
search and the ribbon. Run both configurations to check F12 behavior. See the [architecture](docs/ARCHITECTURE.md)
and [validation guide](docs/VALIDATION.md) (in French).

```powershell
dotnet test tests/Ikehack.Tests -c Debug
dotnet test tests/Ikehack.Tests -c Release
```

### Architecture

```
Ikehack/
├─ App.xaml(.cs)        Entry point, --test-export / --smoke-test switches
├─ MainWindow.xaml(.cs) WPF host: WebView2 (virtual host ikehack.local), JS ⇄ C# messages, save dialogs
├─ CadExporter.cs       Geometry engine: plan JSON → triangles → STL / STEP AP214 / Fusion .py / OBJ / ZIP
└─ Assets/
   ├─ index.html, styles.css   UI (TN v2 style)
   ├─ app.js                   UI logic: catalog, steps, parametric controls, BOM, exports
   ├─ bygga-catalog.js         Model catalog and parametric archetypes
   ├─ bygga-stage.js           3D renderer
   └─ bygga-runtime.js         Module runtime, rotation math, hardware renderer
```

The web UI posts messages such as `export_stl`, `export_step`, `export_fusion_py`, `export_obj`,
`export_pack_zip`, `export_bom_csv` with the current plan; `CadExporter` rebuilds approximate geometry
(same Euler rotation order as the 3D stage) and writes the file.

### Disclaimer

Ikehack is an independent personal project. It is **not affiliated with, endorsed by or sponsored by
Inter IKEA Systems B.V.** or any related company. Product names are trademarks of their respective
owners and are used only to identify the furniture models. Generated geometry is an approximation:
always check dimensions before cutting or manufacturing anything.

### License

MIT, see [LICENSE](LICENSE). Third-party code (Bygga, three.js) keeps its own MIT license, see
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). The license grants no rights in IKEA trademarks.

---

## 🇫🇷 Français

### Atelier de fabrication · version 1.3.1

Le bouton **Atelier de fabrication** ouvre un éditeur de caissons en millimètres. Ajoutez tiroirs, portes, poignées et tourillons, examinez les perçages puis contrôlez les hypothèses de charge. Le [guide de l’atelier](docs/ATELIER.md) détaille les projets, les plans de coupe, le budget et les exports PDF, DXF, CSV et 3MF. Les versions Windows et Mac incluent toutes deux l’atelier.

### Mac Apple Silicon

Le [guide macOS](docs/MACOS.md) explique la compilation, les tests et le transfert des projets depuis Windows. La version Mac utilise les voix du système.

### Présentation

**Ikehack** est une application de bureau autonome qui transforme des modèles connus de meubles
en kit en **notices de montage 3D interactives, pas à pas** et en **fichiers prêts pour la CAO**.
Choisissez un modèle dans le catalogue (ou tapez son nom dans la barre du haut), redimensionnez-le, suivez les étapes
de montage, puis exportez le meuble entier — ou un seul panneau — en STL pour l'impression 3D, en STEP
pour la CAO, en script Python Fusion 360 pour des panneaux simplifiés, ou en OBJ pour le rendu.

Ikehack fonctionne hors ligne, sans compte ni télémétrie intégrée. WebView2, WebKit et le système peuvent effectuer leurs propres mises à jour, contrôles de sécurité et diagnostics. Voir [données locales et suppression](SECURITY.md). Dans l’atelier, **Effacer le brouillon…** supprime le brouillon local et l’historique d’annulation en conservant les fichiers enregistrés.

### Fonctionnalités

| Domaine | Ce que vous obtenez |
|---|---|
| **Catalogue** | 2 225 références construites sur 18 archétypes paramétriques (KALLAX, BILLY, MALM, PAX, HEMNES, BESTÅ, LACK, ALEX, BRIMNES, EKET…) classés par catégorie : cubes, bibliothèques, commodes, armoires, meubles TV, bureaux/tables, lits, assises. Filtre texte instantané (`KALLAX`, `77x77`…). |
| **Recherche rapide** | Tapez un nom ou des dimensions dans la barre du haut (ex. `KALLAX`, `BILLY 80x202`) pour ouvrir le premier modèle correspondant, ou collez le lien d'une page produit IKEA : le nom est lu dans l'adresse, sans connexion. Un code article tapé seul n'est pas reconnu (le catalogue ne contient pas de numéros d'article). |
| **Scène 3D** | Visionneuse temps réel : orbite / zoom, recentrage (`R`), isolement d'une pièce, mode éclaté « Tout afficher ». |
| **Notice interactive** | Montage étape par étape avec quincaillerie animée (tourillons, vis, excentriques…), vitesse 0,6× → 2×, pause/reprise, **étapes traduites en français** et lues par une **voix locale** (Piper « siwis » via sherpa-onnx sous Windows, voix installées sur Mac et en secours sous Windows). |
| **Édition paramétrique** | Curseurs largeur / hauteur / profondeur et options propres à chaque type (tablettes, rangées et colonnes de tiroirs, boutons, socle…). Créez un **meuble sur mesure** à partir de n'importe quel type, ou revenez aux cotes d'origine. |
| **Nomenclature** | Panneaux et quincaillerie avec repères, dimensions et quantités — export **CSV**. |
| **Export CAO** | **STL** (binaire) · **STEP AP214** · **Script Python Fusion 360** (corps modifiables) · **OBJ + MTL** · **Pack ZIP** avec un fichier par pièce. |
| **Options d'export** | Échelle 1:1 (mm natifs), 1:5, 1:10, 1:12 (maison de poupée), 1:20 (maquette d'architecture) · perçages oui/non · quincaillerie oui/non · orientation Z vers le haut · export de la seule pièce isolée. |
| **Confort** | Thème clair / sombre, « Afficher dans le dossier » après chaque export, raccourcis clavier. |

### Raccourcis clavier

| Touche | Action |
|---|---|
| `→` / `←` | Étape de montage suivante / précédente |
| `R` | Recentrer la vue 3D |
| `Échap` | Quitter l'isolement d'une pièce |
| `Entrée` (champ de recherche du haut) | Ouvrir le premier meuble correspondant |

### Installation

#### Mac · Apple Silicon · macOS 14 ou version ultérieure

1. [Téléchargez Ikehack 1.3.1 pour Mac (ZIP)](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-1.3.1-macOS-Apple-Silicon.zip).
2. Décompressez le fichier, glissez **Ikehack** dans **Applications**, puis ouvrez-le.

L’application est signée avec Developer ID et notarisée par Apple. [Notes de version et empreinte SHA-256](https://github.com/technapa/Ikehack/releases/tag/v1.3.1-r1)

#### Windows · x64

1. [Téléchargez Ikehack 1.3.1 pour Windows (ZIP)](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-v1.3.1-win-x64.zip).
2. Décompressez-le où vous voulez (ex. `C:\App\Ikehack\`).
3. Lancez `Ikehack.exe`.

**Prérequis :** Windows 10/11 x64 et le
[runtime Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)
(déjà présent sous Windows 11). La version publiée est autonome : aucune installation de .NET n'est nécessaire.

L'exécutable n'est pas signé : au premier lancement, Windows SmartScreen peut afficher « Windows a protégé votre ordinateur ».
Comparez l’empreinte SHA-256 du ZIP à celle du [fichier de vérification Windows](https://github.com/technapa/Ikehack/releases/download/v1.3.1-r1/Ikehack-v1.3.1-win-x64.zip.sha256). Si elles correspondent et que vous faites confiance au téléchargement, sélectionnez **Informations complémentaires → Exécuter quand même**.

Les exports sont enregistrés par défaut dans `C:\App\Ikehack\Exports\` (une boîte de dialogue permet de choisir un autre emplacement).

### Utiliser les exports

- **STL** → trancheur (PrusaSlicer, Bambu Studio, Cura…). Choisissez 1:10 ou 1:12 pour une miniature imprimable.
- **STEP** → Fusion 360, FreeCAD, SolidWorks, Onshape… (Fichier › Ouvrir / Importer).
- **Script Fusion 360 (`.py`)** → Fusion 360 › *Utilitaires › Scripts et compléments › +* → choisir le fichier → *Exécuter*.
  Chaque panneau devient un corps séparé et modifiable.
- **OBJ + MTL** → Blender, 3ds Max, tout moteur de rendu.
- **Pack ZIP** → un STL par pièce, pratique pour la découpe CNC / laser ou l'impression pièce par pièce.

### Compiler depuis les sources

```powershell
git clone https://github.com/technapa/Ikehack.git
cd Ikehack
python tools/fetch_voice.py   # facultatif : voix française neuronale hors ligne (~85 Mo, empreintes vérifiées)
dotnet build -c Release
dotnet run
```

Sans le dossier `Voice/`, la lecture vocale utilise les voix de Windows.

Publication autonome (celle utilisée pour les releases) :

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

Vérifications intégrées :

```powershell
# Écrit des fichiers STL / STEP / Fusion / OBJ / ZIP d'exemple à partir d'un KALLAX 2x2 de test
Ikehack.exe --test-export C:\Temp\IkehackTest

# Lance l'interface, déclenche les exports rapides, enregistre une capture puis quitte
Ikehack.exe --smoke-test C:\Temp\smoke_ui.png
```

Les tests locaux couvrent notamment les exports CAO, la sécurité de WebView2, la traduction,
la voix, la recherche et le ruban. Exécuter les deux configurations pour vérifier le comportement
de F12. Voir [l’architecture](docs/ARCHITECTURE.md) et [la procédure de validation](docs/VALIDATION.md).

```powershell
dotnet test tests/Ikehack.Tests -c Debug
dotnet test tests/Ikehack.Tests -c Release
```

### Architecture

```
Ikehack/
├─ App.xaml(.cs)        Point d'entrée, options --test-export / --smoke-test
├─ MainWindow.xaml(.cs) Hôte WPF : WebView2 (hôte virtuel ikehack.local), messages JS ⇄ C#, boîtes d'enregistrement
├─ CadExporter.cs       Moteur géométrique : plan JSON → triangles → STL / STEP AP214 / Fusion .py / OBJ / ZIP
└─ Assets/
   ├─ index.html, styles.css   Interface (charte TN v2)
   ├─ app.js                   Logique : catalogue, étapes, paramètres, nomenclature, exports
   ├─ bygga-catalog.js         Catalogue des modèles et types paramétriques
   ├─ bygga-stage.js           Rendu 3D
   └─ bygga-runtime.js         Runtime des modules, calcul des rotations, rendu de la quincaillerie
```

L'interface web envoie des messages `export_stl`, `export_step`, `export_fusion_py`, `export_obj`,
`export_pack_zip`, `export_bom_csv` avec le plan courant ; `CadExporter` reconstruit une géométrie approximative
(même ordre de rotations d'Euler que la scène 3D) et écrit le fichier.

### Avertissement

Ikehack est un projet personnel indépendant. Il n'est **ni affilié à, ni approuvé, ni sponsorisé par
Inter IKEA Systems B.V.** ou toute société liée. Les noms de produits sont des marques de leurs
propriétaires respectifs et ne servent qu'à identifier les modèles de meubles. La géométrie générée est
une approximation : vérifiez toujours les cotes avant toute découpe ou fabrication.

### Licence

MIT, voir [LICENSE](LICENSE). Le code tiers (Bygga, three.js) garde sa propre licence MIT, voir
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). La licence ne donne aucun droit sur les marques IKEA.

---

<p align="center"><sub>© 2026 TechNapa</sub></p>
