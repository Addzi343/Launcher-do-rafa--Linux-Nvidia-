<p align="center"><img src="docs/logo-horizontal.png" alt="Launcher do Rafa" width="600"></p>

# Launcher do Rafa · NVIDIA and AMD

An open-source launcher that keeps your version of the port up to date, for **NVIDIA** or **AMD** graphics cards:

| Graphics card | Port | Source |
|---|---|---|
| **NVIDIA** | [Victory NVIDIA](https://github.com/trustno1-coder/VIctory-NVIDIA) | releases from the official repository |
| **AMD** | [RAZDA4A XEN](https://github.com/crossducking/RAZDA4A-XEN) | `main` branch of the official repository (XEN has no releases) |
| **NVIDIA** | [sixmoon](https://github.com/srmooon/sixmoon) | releases from the official repository |
| **NVIDIA with 10 GB or more** (in testing) | [sixmoon 3](https://git.sixmoon.org/SrMoon/sixmoon) (showcase at [srmooon/sixmoon3](https://github.com/srmooon/sixmoon3)) | backups of official releases from git.sixmoon.org (`backup-sixmoon3.yml`: the package, source code and entire repository); sixmoon itself downloads DLSS and D3D12 from NVIDIA and nuget.org |
| **NVIDIA and AMD** | [cool_fox](https://github.com/DoubleGhosty/cool_fox) | releases from the official repository |
| **NVIDIA** (in testing) | [foxhound](https://github.com/readmet3xt-lab/foxhound) | releases from the official repository |
| **AMD** | [VIctory AMD, now jaxe](https://github.com/eikkapine/jaxe) | releases from the official repository |
| **NVIDIA and AMD** (in testing) | [mandy (Leonida Continued)](https://github.com/ProjectLeonida/mandy) | compiled by the launcher (mandy does not publish prebuilt binaries) |
| **NVIDIA and AMD** (in testing) | [ScarlettPort](https://github.com/ZigZagBoi1/ScarlettPort) | releases from the official repository |
| **AMD RX 9000** (in testing) | [ReVIctory](https://github.com/ReTerryDavis/ReVIctory) | compiled by the launcher (ReVIctory does not publish prebuilt binaries) |
| **AMD RDNA 3+** (in testing) | Whiplash AMD (Whiplash team, GPL-3.0) | Whiplash v2.0, compiled by the launcher from the v2 package's source code (`build-whiplash-v2.yml`); the previous generation remains available under VERSIONS (see `ports/whiplash`) |
| **NVIDIA RTX** (in testing) | Whiplash NVIDIA (Whiplash team, GPL-3.0) | Whiplash v2.0 NVIDIA best, compiled by the launcher from the v2 package's source code; the previous generation remains available under VERSIONS |
| **Graphics cards without mesh shaders: RX 580, GTX 10** (in testing) | [Old Wolf](https://github.com/bymsec/victory-rx580) | compiled by the launcher: only `victory.exe`, from their source code (`build-oldwolf.yml`), without the launcher, mod menu or ScriptHook from their ZIP |
| **NVIDIA** (in testing) | [larp](https://git.larpcity.xyz/larpcity/larp) (Community Enhanced Fork of CNF's larp) | backups of official releases (`backup-larp.yml`: the complete package, source code and entire repository; if their GitHub goes down, via the Codeberg mirror) |
| **AMD** (in testing) | [larp AMD](https://git.larpcity.xyz/larpcity/larp) | the AMD package from the same releases, backed up in the same way |
| **AMD RX 6000, 7000 and 9000** (in testing) | [larp iceboerg](https://github.com/iceboerg00/larp-amd) | backups of official releases (`backup-larp-ice.yml`) |
| **AMD RX 6000 or newer** (in testing) | [VIctory Bogdy](https://github.com/ByBogdy/victory-bogdy) | backups of official releases, from V1 onwards (`backup-bogdy.yml`) |
| **Graphics cards with 8 to 16 GB, NVIDIA and AMD** (in testing) | [MiniXS](https://github.com/Androtim/MiniXS) (formerly MiniVI, rebuilt on larp) | compiled by the launcher: only `MiniXS.exe`, from their source code (`build-minivi.yml`, the latest tag every 6 hours), with the D3D12 Agility SDK and AMD FSR 3 |
| **NVIDIA RTX 20 with 6 GB and 16 GB of RAM** (in testing) | [VIctory-Turing](https://github.com/AirKyzzZ/VIctory-Turing) | compiled by the launcher: only `victory.exe`, from their latest commit (`build-turing.yml`, every 12 hours: they have no releases), with the D3D12 Agility SDK and AMD FSR 3 |
| **Linux, AMD** (in testing) | [VIctory xmem](https://github.com/lobomfz/VIctory-xmem) | `main` branch, set up on your PC by its `setup.sh` |
| **Linux, AMD** (in testing) | [larp-xmem](https://git.gtahub.st/github/DekompileDisDih--larp-xmem) | version 1.6.1, compiled by the launcher from the source code copy |

Open it, and it checks GitHub, downloads the new version if one is available, and all you need to do is click **PLAY**.

> **Ports without an official repository:** on 01/12/2026, the Victory NVIDIA and ScarlettPort repositories were blocked on GitHub, and the RAZDA4A XEN repository went offline. The launcher detects this automatically, marks the port as **BACKUP ONLY** and installs from the versions stored here (the backups below).

<p align="center">
  <a href="https://github.com/RParagon/Launcher-do-rafa/releases/latest/download/LauncherDoRafa.exe"><img src="https://img.shields.io/badge/Download-Windows-FF2A6D?style=for-the-badge&logo=windows&logoColor=white" alt="Download LauncherDoRafa.exe for Windows" height="40"></a>
  <a href="https://github.com/RParagon/Launcher-do-rafa/releases/latest/download/LauncherDoRafa-linux-x64"><img src="https://img.shields.io/badge/Download-Linux%20(AMD)-24D6C5?style=for-the-badge&logo=linux&logoColor=white" alt="Download LauncherDoRafa-linux-x64 for Linux" height="40"></a>
  <a href="#macos-experimental"><img src="https://img.shields.io/badge/macOS-experimental-FFA45C?style=for-the-badge&logo=apple&logoColor=white" alt="macOS: experimental" height="40"></a>
  <br>
  <sub>Windows 10/11 · Linux with an AMD graphics card (<a href="#linux-amd-graphics-card">how to use</a>) · macOS only through an experimental port, outside the launcher (<a href="#macos-experimental">details</a>) · always downloads the latest version · <a href="https://github.com/RParagon/Launcher-do-rafa/releases">all versions</a></sub>
</p>

<p align="center"><img src="docs/telas/principal.png" alt="The Launcher do Rafa Library" width="820"><br><sub>The Library: continue playing and view all ports, from most stable to least stable</sub></p>

<table align="center">
  <tr>
    <td align="center"><img src="docs/telas/port.png" alt="The port screen" width="400"><br><sub>Each port's screen: PLAY, mod menu, configuration and health status</sub></td>
    <td align="center"><img src="docs/telas/configuracoes.png" alt="Settings with a quick preset" width="400"><br><sub>The port's settings in the launcher, with a quick preset</sub></td>
  </tr>
  <tr>
    <td align="center"><img src="docs/telas/saves.png" alt="Save backups" width="400"><br><sub>Save backups and saves from other ports</sub></td>
    <td align="center"><img src="docs/telas/presente.png" alt="Downloading the gift via torrent" width="400"><br><sub>The gift through the launcher or your own uTorrent client</sub></td>
  </tr>
  <tr>
    <td align="center" colspan="2"><img src="docs/telas/procurado.png" alt="Wanted alert" width="400"><br><sub>The wanted alert: support the project with a star on GitHub</sub></td>
  </tr>
</table>

> **This repository does not contain any game files.** The ports run **your own dump** of the Xbox Series build (v1.0.2.1).
> The `game_scarlett_master.exe` and the rest of the game folder are yours, and the launcher neither downloads nor distributes these files.

## How to use

1. Click **Download** above (or get `LauncherDoRafa.exe` from the [latest release](https://github.com/RParagon/Launcher-do-rafa/releases/latest)).
2. Open it. Windows may warn that the publisher is unknown: click "More info" and then "Run anyway".
3. Choose **NVIDIA** or **AMD** on the main screen (or **SIXMOON**, another port for NVIDIA RTX graphics cards). The launcher recommends a choice based on your PC's graphics card and warns you if your selection does not match it.
4. Under **GAME FOLDER**, select your build's folder, the one containing `game_scarlett_master.exe`.
   If you select the parent folder (e.g. `F:\`), the launcher searches for the build up to two levels down.
5. It installs the port in that folder, and all you need to do is click **PLAY**:
   - **NVIDIA:** `victory.exe` is placed alongside `game_scarlett_master.exe` (the previous version is kept as `victory.exe.bak`).
   - **AMD:** XEN is placed in `<game folder>\RAZDA4A-XEN`, without changing its cache, selections or configuration.
   - **COOL FOX:** is placed in `<game folder>\cool_fox` (its `victory.exe` does not interfere with Victory NVIDIA's). The launcher opens the profile script for your graphics card (`Play-VIctory*.cmd`) and stores saves and cache in `%LOCALAPPDATA%\cool_fox`, separately from Victory NVIDIA. Under CONFIGURE: profile, FPS limit, resolution and scaling.
   - **SIXMOON:** `sixmoon.exe` is placed in `<game folder>\sixmoon`. Its main F1 menu options can be changed under CONFIGURE in the launcher (saved to the same `sixmoon-settings.txt`), and the **SHADERS** row pre-translates shaders just like the F1 menu; key bindings are changed in the F1 menu under CONTROLS. Saves, logs and cache are stored in `%LOCALAPPDATA%\sixmoon`.
   - **FOXHOUND (in testing):** is placed in `<game folder>\foxhound`. The launcher opens its `Foxhound.exe`, and CONFIGURE and PRECOMPILE open its options window.
   - **VICTORY AMD (now jaxe):** is placed in `<game folder>\victory-amd`. The launcher opens its `jaxe.ps1` (with `-NoGui` to play and `-Warm` to precompile); saves, cache, logs and `jaxe.ini` are stored in that folder. Versions from before the rename (`VIctory.ps1`, `victory.ini`) can still be launched from the VERSIONS screen. CONFIGURE opens its options window.
   - **MANDY (in testing):** is placed in `<game folder>\mandy`, with its repository structure and `leonida.exe` compiled by the `build-mandy.yml` workflow (without DLSS image upscaling, which links to an NVIDIA library that cannot be redistributed; Frame Generation works with Streamline, which the launcher downloads). The launcher opens its `scripts\play-d3d12.ps1` with the CONFIGURE options; it prepares missing shaders before launching. Saves and cache are in `%LOCALAPPDATA%\Leonida\d3d12`, and logs are in `%LOCALAPPDATA%\Leonida\logs`. On Windows 10, it first downloads the newer Direct3D 12 from Microsoft (using its `get-d3d12.ps1`).
   - **REVICTORY (in testing):** is placed in `<game folder>\revictory`, with `victory.exe` compiled by the `build-revictory.yml` workflow and the `fidelityfx` folder (AMD FSR DLLs) alongside it. The launcher runs `victory.exe run` directly with the same variables that its own launcher sets for each CONFIGURE choice (FSR 4 or 3.1, frame generation, FPS limit, Series S/X, mouse and keyboard, ray tracing, safe mode), and precompiles with `shaders` and `warm --used`. Saves, cache and logs are in `%LOCALAPPDATA%\revictory`, the same location as its own launcher. Designed for the RX 9070 XT, it requires 32 GB of RAM or more.
   - **SCARLETTPORT:** is placed in `<game folder>\scarlettport` (`ScarlettPort.exe` and the `runtime` folder containing the engine). The launcher opens the engine directly (`ScarlettPort-Runtime.exe play ...`) with the CONFIGURE options (Series S/X profile, resolution, DLSS, frame generation, FPS, mouse and keyboard) and precompiles using its `preload` command (in versions before 0.6.0, `shaders` and `warm`). It has a mod menu, like the others. Saves, cache, logs and key bindings (`bindings.ini`, in the same format as Victory, edited under KEYS) are stored in `%LOCALAPPDATA%\scarlett`. NVIDIA Streamline goes into `runtime\nvidia-sdk`, where the engine looks for it.

If the folder does not contain `game_scarlett_master.exe`, the launcher still installs the port, but warns you and prevents you from playing until you select the correct folder.

## Linux (AMD graphics card)

On Linux, the launcher shows the two ports that run on it, **VIctory xmem** and **larp-xmem** (the others are Windows programs).

### VIctory xmem

It uses a modified Mesa driver that places the game's memory directly on the AMD graphics card, and runs the game through Wine or Proton.

1. Download `LauncherDoRafa-linux-x64` from the [latest release](https://github.com/RParagon/Launcher-do-rafa/releases/latest), run `chmod +x LauncherDoRafa-linux-x64` and open it.
2. Under **GAME FOLDER**, select your dump's folder.
3. The launcher downloads xmem (via `git`) to `~/.local/share/LauncherDoRafa/xmem` and runs its `setup.sh`, which compiles Mesa, vkd3d-proton, a wineserver and VIctory. **The first time takes quite a while.** If any tools are missing from your system (clang, mingw, wine...), the launcher shows you which ones to install.
4. **PLAY** runs `run.sh play`; **PRECOMPILE** runs `run.sh shaders` and `warm`; **CONFIGURE** has the options from its README (console, output resolution, FSR 4, frame generation, ray tracing, skip videos, prepare pipelines in advance, free RAM, no sound). Saves, cache and logs are stored in its `local` folder.

### larp-xmem

[larp-xmem](https://git.gtahub.st/github/DekompileDisDih--larp-xmem) is larp for Linux with an AMD graphics card (RX 6000 or newer), running on the standard driver (RADV) and Proton, without any modifications. The project left GitHub on 09/12/2026 and stopped at version 1.6.1, without a prebuilt package: the launcher compiles that version from the source code copy (`build-larpxmem.yml` workflow) and keeps the entire repository in the backup.

1. Install **umu-launcher** (`umu-run`), **cabextract** and **curl** on your system, and have a version of **Proton** installed (Steam's Proton Experimental works; a recent GE-Proton does too).
2. In the launcher, choose **LARP-XMEM** from the list of ports and select your dump's folder under **GAME FOLDER**.
3. The launcher downloads the package to `~/.local/share/LauncherDoRafa/larp-xmem` and runs its `linux/setup.sh`, which prepares the Proton prefix and downloads `d3dcompiler_47.dll` and the FSR DLLs. It takes a few minutes the first time. If any tools or Proton are missing, the launcher tells you what to install.
4. **PLAY** runs `linux/run.sh`; **CONFIGURE** has the options from its launcher (console, FSR, frame generation, HDR, FPS limit, texture memory, GameMode, MangoHud, gamescope). In-game, **F10** opens settings and **F9** opens the performance panel. The prefix, saves, cache and `play.log` are stored in `~/.local/share/LauncherDoRafa/larp-xmem-dados`.

In testing: it has been compiled and the scripts have been checked against the package, but we have not yet played it on a Linux PC.

Launcher auto-updates are still Windows-only: on Linux, download the new version from the releases page.

## macOS (experimental)

The launcher does not yet have a Mac version. For anyone who wants to test it, there is a native port for Macs with Apple silicon:
**[VIa (Mandy-MacOS)](https://github.com/ProjectLeonida/Mandy-MacOS)**, by ProjectLeonida, the same team behind mandy. It
runs the game's `.exe` through Rosetta 2 and renders using Metal, without Wine or a virtual machine.

**It is not playable yet**, according to its own README (04/12/2026):

- it reaches the open world, but at around **2 FPS**, and the session stops after 1 to 3 minutes;
- it has only been tested on a MacBook Pro M4 Pro with 24 GB;
- it requires a Mac with Apple silicon and **24 GB of memory or more**, Rosetta 2, Xcode, Homebrew and Rust;
- there is no prebuilt program: you compile it yourself, and shader preparation takes **around 16 hours** and approximately 40 GB of disk space.

That is why it is not included in the launcher yet. Once it becomes playable, the idea is for the Mac launcher to prepare and launch VIa
by itself, just as it does with VIctory xmem on Linux.

## What it does

| | |
|---|---|
| **Always up-to-date ports** | Every time it opens, it checks for the latest version (NVIDIA: Victory release; AMD: commit on XEN's `main` branch) and installs it. |
| **Download verification** | NVIDIA: file size and SHA-256, when provided by GitHub. AMD: using XEN's `SHA256SUMS.txt`. |
| **Backup** | GitHub Actions keep a copy of each version here (`victory-<versão>` and `xen-<commit>`). If the official GitHub repository fails, the launcher downloads from this backup. |
| **Self-updating** | When a `launcher-vX.Y.Z` release is published here, the launcher automatically replaces itself the next time it opens. |
| **New version notification** | While the launcher is open, it checks again every 15 minutes (and when the window regains focus) and displays a notification at the top when a new launcher or port version is released, with **UPDATE** and **×** (later). It does not automatically close or replace anything while you are using it. |
| **Background operation** | Closing the launcher in the middle of a port download or precompilation does not stop anything: it stays near the Windows clock (LR icon) while it finishes, and exits automatically when done. Opening the launcher again (or clicking the icon) brings back the same window, exactly where you left off. An interrupted port download resumes from where it stopped the next time. |
| **Shortcuts** | On the first launch, it asks whether you want desktop and Start menu shortcuts (for your user only, without administrator rights). You can change this later using the ↗ button at the top. If you move the `.exe` to another folder, the shortcuts are corrected the next time it opens. |
| **Settings (CONFIGURE, on the port screen)** | **NVIDIA:** the main options from Victory's F1 menu (DLSS, frame generation, FPS limit, Series X/S profile, resolution, window size, fullscreen...), saved in the same `victory-settings.txt` used by F1, in `%LOCALAPPDATA%\victory` (or `%VICTORY_HOME%`); only the settings you changed are saved, so advanced F1 options are preserved. **sixmoon:** the main options from its F1 menu (DLSS and model, frame generation, FPS limit, Series X/S, memory saving, mouse camera control, fullscreen...), in the same `sixmoon-settings.txt` used by F1, in `%LOCALAPPDATA%\sixmoon`. **AMD:** profile, frame generation, skip intro and XEN Customizer options, in the same format as its `launcher_prefs.bat`. In both cases, every change is saved immediately and takes effect when you click PLAY. |
| **Keyboard and mouse** | **NVIDIA:** using the **KEYS** button (CONTROLLER row on the port screen), click a key and press its replacement (or click with the mouse), add more than one binding per button and adjust sensitivity. It writes only keys that Victory accepts to `bindings.ini`, because an invalid line disables keyboard and mouse input entirely. **AMD:** XEN has fixed key bindings (no key binding file); the screen shows what they are, and mouse sensitivity and the Y axis can be adjusted under CONFIGURE. The controller works alongside the keyboard. |
| **Precompile shaders** | In the **SHADERS** row: the same precompilation as the port itself (NVIDIA: "PRELOAD SHADERS" in F1; sixmoon: "PRE-TRANSLATE" in its F1 menu; AMD: XEN's `warm_shaders.bat`), showing each stage with a count, progress bar and time. You can hide or stop it (completed work is preserved). When the port, graphics card or graphics driver changes, it prompts you to redo the process, and only recompiles what has changed. |
| **Controller** | Shows the connected controller and warns you if the port does not support it, suggesting Steam Input/DS4Windows. NVIDIA: supports Xbox (XInput), DualShock 4 and DualSense; with **Mouse and keyboard** enabled, Victory ignores the Xbox controller, so when you click PLAY with one connected, the launcher disables mouse and keyboard and re-enables them when the controller is no longer connected. AMD: supports Xbox directly; PlayStation via Steam Input/DS4Windows. |
| **Save backups** | **Saves**, in the left-hand menu: backs up your progress in a ZIP file (the launcher finds the save folder automatically, for NVIDIA or AMD, and you can select another one), lets you choose where to store it, automatically backs up when you click PLAY (keeps the last 10), and restores while the game is closed, backing up your current save first. The NVIDIA ZIP uses the same format as EXPORT SAVE in the F1 menu. Under **READY-MADE SAVES**, there is a save with **70% of the story** completed for anyone who wants to test without playing from the beginning: **USE THIS SAVE** backs up your own save first (it appears under BACKUPS) and replaces only the saves, without changing the game's settings. |
| **Install wherever you want** | On the first launch, a screen shows your PC's drives and their available space: click a drive (or OTHER FOLDER) and then **INSTALL HERE**. Everything is kept together in `<disco>\Launcher do Rafa`: the launcher itself (shortcuts are redirected there and the downloaded .exe is deleted), Victory and sixmoon data (saves, settings and shader cache), and save backups. XEN stays in the game folder. You can change this later under FOLDERS. |
| **Folders** | **Folders**, in the left-hand menu: **how much space each item occupies** (Victory, sixmoon, XEN, backups and the launcher, with the total in GB and a bar) and **CLEAR CACHE** for any port, even one you no longer use; below that, everything for the selected port in one place (saves, settings, key bindings, logs, shader cache, installed port, game folder, backups and launcher preferences), with its path, size and **OPEN**. The launcher does not move anything automatically: these are the folders used by the port itself. To ask for help with an error, just open the logs folder. **Disk space:** Victory and sixmoon's shader caches exceed 10 GB on the Windows drive. Under **PORT DATA → CHANGE**, you can move everything to another drive (the launcher moves the files and sets the `VICTORY_HOME` / `SIXMOON_HOME` variable that the port itself reads, so it works even when launching the port without the launcher), and **CLEAR** deletes the cache immediately (the game rebuilds it; precompiling solves this). |
| **Languages** | Portuguese (Brazil), English, Spanish and Russian. It opens in the Windows language (if it is not one of these, it opens in Portuguese), and you can change it using the globe 🌐 at the top. |
| **"LRafa" when launching the game** | When the game window appears, it displays "LRafa", the port and its version in the upper corner for a few seconds, with any port. It is a separate small window (it does not modify the port, take focus or intercept clicks). It appears when the game is windowed or in borderless fullscreen; Windows may not display it in exclusive fullscreen. |
| **Returns when the game closes** | After clicking PLAY, the launcher does not close: it stays near the clock while you play (the icon says "game running"), and the window automatically returns when the game closes, ready to play again. Click the icon to open it sooner. In the icon's menu, **Return to launcher when the game closes** disables this behaviour (the launcher then closes when you open the game, as before). |
| **Faster gift torrent** | A fixed port (47321) for incoming connections, resuming without rechecking everything, and automatically adjusted upload speed (~20% of download speed, between 64 KB/s and 2 MB/s), to avoid saturating the connection and slowing the download. For those who prefer **uTorrent or qBittorrent**: **OPEN IN MY APP** opens the torrent in your PC's application (and copies the folder path), and **I'VE ALREADY DOWNLOADED IT** checks the downloaded data piece by piece; if the application saved it in a folder named after the torrent, the launcher puts the files in the correct location. |
| **Background downloads** | Closing the launcher while the Christmas Gift is downloading does not stop the download: it stays in the Windows system tray, near the clock. Click the icon to view it; once finished, the launcher closes automatically. |
| **Does not interfere with your PC** | It does not install or modify drivers, and does not write to the Windows registry (the only exception is the `VICTORY_HOME` / `SIXMOON_HOME` variable, only if you change the port data folder under FOLDERS). It only writes the port to the game folder, its settings, the launcher preferences to `%APPDATA%\LauncherDoRafa`, and shortcuts if you want them. |

In-game with Victory (NVIDIA), **F1** opens the full menu and **F3** opens the statistics panel.

## For repository maintainers

### Releasing a new launcher version

First, record the changes in **`NOVIDADES.md`**, in the "Próxima versão" (Next version) section (one per line, in simple Portuguese). The launcher displays these as **"WHAT CHANGED IN vX.Y.Z"** the first time users open the new version (and when clicking the version number at the top). `publicar.cmd` places the same lines in the release notes and then replaces "Próxima versão" with the published version number, opening a new section (and pushes this to GitHub if you are on `main`).

Double-click `publicar.cmd` (or run `.\publicar.ps1`, or `.\publicar.ps1 3.1.0` to choose the version).
It compiles `LauncherDoRafa.exe` on your PC (a single file, no need to install .NET) and publishes the `launcher-vX.Y.Z` release.
Installed launchers update the next time they open, or through the new version notification if they are already open.

Requires (one time only) the .NET SDK and an authenticated GitHub CLI (`gh auth login`).
The **Release do launcher** (Launcher release) Action is now only a manual fallback, and generates the `.exe` without the `Extras` folder.

### Port backups

- **Victory NVIDIA backup:** runs automatically every 3 hours; each backup contains `victory.exe`, the source code for that version (Victory is GPL-3.0), a `SHA256SUMS.txt` file and a link to the original release.
- **Victory NVIDIA compiled from the copy:** the repository was blocked on GitHub and the copy frozen on 01/12/2026 is available at [git.gtahub.st](https://git.gtahub.st/github/trustno1-coder--VIctory-NVIDIA) (the author continued with Darner). `build-victory-nvidia.yml` compiles `victory.exe` from the `main` branch of that copy, which contains commits made after their last release, and stores the entire repository in a `git bundle` in each release. It is published as a test version (`victory-v<data>-<commit>-test`, only under VERSIONS); when run manually with `estavel` = 1, it becomes the default version.
- **cool_fox backup:** the same as sixmoon's, as `coolfox-<tag>`, with the source code (GPL-3.0-or-later).
- **VIctory AMD backup:** every hour, as `vamd-<tag>`, with the source code (GPL-3.0) and a link to the original source.
- **ScarlettPort backup:** every hour, as `scarlett-<tag>`, with the source code (GPL) and a link to the original source.
- **mandy compilation:** every 3 hours, if mandy's `main` branch has a new commit, GitHub compiles and publishes `mandy-v<data>-<commit>`, with the source code (GPL-3.0), a link to the original source and a list of changes.
- **sixmoon backup:** runs every 3 hours, just like Victory's, and stores each new version as `sixmoon-<tag>`, with the source code (GPL-3.0-or-later) and a link to the original source.
- **RAZDA4A XEN backup:** runs every 3 hours, checks XEN's `main` branch and, if it has changed, stores the version as `xen-<commit>`, with the source code (XEN is also GPL-3.0) and a link to the original source.
- **Complete source code backup:** every 6 hours, the entire repository for each port (all branches, all tags and the history) is turned into a git `.bundle` file in the `codigo-<port>` release. Each bundle contains everything from previous bundles: branches deleted upstream remain here, and rewritten branches preserve their previous contents in `refs/antigos/<data>/`. To restore: `git clone --mirror <arquivo>.bundle pasta.git`. New ports added to the launcher are added to the list in `backup-codigo.yml`. This was implemented after the jaxe repository went offline (04/12/2026), with the source code for the newest AMD version missing from all backups (they downloaded the code using the tag, which pointed to the NVIDIA branch).

All four can be triggered from the Actions tab ("Run workflow") and never become the "latest" release, which is always reserved for the launcher.

### Backing up versions on your PC

The releases from this repository (port backups, the mod menu and the latest launcher versions) are also stored on your PC, in case the repository needs to move or goes offline.

- Double-click **`backup-versoes.cmd`**: the first time, it asks for a folder (around 3.5 GB at present) and downloads everything, including the notes for each version. From then on, every time you run `git pull` (and at the end of `publicar.cmd`), it automatically downloads only what is new.
- A version that disappears from GitHub remains backed up.
- To publish everything to a new repository: `.\restaurar-versoes.ps1 -Repo dono/repositorio`. Then change the repository in `Config.cs` (LauncherOwner and LauncherRepo), `publicar.ps1`, `backup-versoes.ps1`, the server's `GITHUB_REPO` and the links in this README.

### Compiling on your machine

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer.

```powershell
dotnet run --project LauncherDoRafa
```

```powershell
dotnet publish LauncherDoRafa -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o out
```

Preview the screens as PNGs, without opening a window (`LAUNCHERDORAFA_LANG=en|es|ru` generates them in another language):

```powershell
dotnet run --project Preview -- .
```

The screenshots at the top of this README (`docs/telas`) come from this preview, at 1470x870: `preview-library.png` → `principal.png`, `preview-ready.png` → `port.png`, `preview-settings.png` → `configuracoes.png`, `preview-saves.png` → `saves.png`, `preview-modsdl.png` → `presente.png` and `preview-starsnag.png` → `procurado.png` (with `-p:Version=X.Y.Z`, the version number appears at the top).

### Extras

Two ways to put files in the game folder (and the gift's `.torrent` / `magnet.txt`):

- **Through the dashboard (recommended):** the **EXTRAS** tab of the dashboard. Upload the files with their intended paths within the game folder: they remain in the draft, invisible to all launchers. **PUBLISH** sends them to everyone: each launcher downloads whatever is missing or has changed the next time it opens, verifying the SHA-256, without requiring a new launcher release. A file that was already in the user's folder and did not come from the launcher is not replaced.
- **Inside the .exe:** the `LauncherDoRafa\Extras` folder (outside git) is embedded in `LauncherDoRafa.exe` during compilation.

### LDR CLI (Donnie testers and developers)

The [`ldr-cli/`](ldr-cli/README.md) folder contains **LDR CLI**, the terminal tool for safely improving Donnie: side-by-side test versions (`donnieteste-v*`, which the launcher does not offer), blind A/B experiments, the verdict on each version using the same PCs from the dashboard, safeguards before publishing (one change per version), and community forks. It is also an MCP server for agents (`ldr mcp`).

### Optional configuration

A `launcher.json` file alongside the `.exe` changes where it downloads from (see `launcher.example.json`).

## Licences

- The source code for this launcher is MIT-licensed (see [LICENSE](LICENSE)).
- Victory NVIDIA is by [trustno1-coder](https://github.com/trustno1-coder/VIctory-NVIDIA) and RAZDA4A XEN is by [crossducking](https://github.com/crossducking/RAZDA4A-XEN), both under GPL-3.0. The backups here are unmodified copies, published alongside the source code.
- The key map on the KEYBOARD AND MOUSE screen (using truekeys) is translated and adapted from the [truekeys map](https://fivenine.github.io/truekeys/), by [FiveNine](https://github.com/FiveNine/truekeys), under the MIT licence (Copyright (c) 2026 the truekeys contributors; the full notice is in LauncherDoRafa/TrueKeysMap.cs). truekeys itself is downloaded from the author's GitHub and is not stored in this repository.
- The multiplayer feature on the SERVERS page is [sixm](https://github.com/traidy2222/sixm), by [traidy2222](https://github.com/traidy2222) and its contributors, under GPL-3.0-or-later. The launcher does not modify the mod or redistribute it: it downloads the release from the author's GitHub (verifying SHA-256) and displays its public server list. Its source code is stored in the source code backup (`codigo-sixm`).
- NVIDIA (DLSS) and AMD (FSR) files are downloaded by the ports themselves, from official sources, and are not stored in this repository.
- The "Tropa do Juvitando" banner uses the Pricedown font, by Ray Larabie ([Typodermic](https://typodermicfonts.com/pricedown/)), converted to artwork. The font file is not part of the launcher.
- This project is not affiliated with the game's developer or publisher, NVIDIA or AMD.
