# RollingCars

**RollingCars** is a 2D multiplayer racing game built with **Unity** and **C#**. The project was awarded a **Bronze Medal at the Infomatrix Ukraine National Programming Contest (2025)**.

> ⚠️ **Note on Git History:** Parts of this project were developed collaboratively on a local machine before being pushed to GitHub. As a result, the repository's commit statistics do not reflect individual contributions.

---

## Screenshots

![Cars racing under the street lights of the city track at night](docs/screenshots/city-night.jpg)

| Race against AI | |
|---|---|
| ![City track by day](docs/screenshots/city-day.jpg)<br>City, day | ![Circuit by day](docs/screenshots/circuit-day.jpg)<br>Circuit, day |
| ![Circuit at night](docs/screenshots/circuit-night.jpg)<br>Circuit, night | ![Choosing a track, the number of opponents and the difficulty](docs/screenshots/menu-tracks.jpg)<br>Tracks, opponents and difficulty |

| Two players on one screen | |
|---|---|
| ![Split screen on the city track](docs/screenshots/split-screen-city.jpg)<br>City | ![Split screen on the circuit](docs/screenshots/split-screen-circuit.jpg)<br>Circuit |

| Menus | |
|---|---|
| ![Main menu](docs/screenshots/menu-main.jpg)<br>Main menu | ![Choosing a car](docs/screenshots/menu-cars.jpg)<br>Cars |

## Features
- **2D Racing Gameplay:** Fast-paced arcade racing mechanics and physics built in Unity.
- **Multiplayer Support:** Real-time networking allowing players to race against each other.
- **Custom Levels & Tracks:** Hand-crafted racing environments and track progression.

## Tech Stack
- **Engine:** Unity
- **Language:** C#
- **Networking:** Unity Networking APIs

---

## Downloads & Installation

Pre-built binaries are available on the **[Releases](../../releases)** page (latest: `v0.0.5`).

### Windows
1. Download the Windows archive (`.zip`) from the **[Releases](../../releases)** page.
2. Extract all files to a folder on your computer.
3. Run `RollingCars.exe`.
4. *(If Windows SmartScreen appears)* Click **More info → Run anyway** since the build is unsigned.

### macOS
1. Download the macOS build from the **[Releases](../../releases)** page.
2. Unzip the file (if archived) and move `RollingCars.app` to `/Applications` (or your preferred folder).
3. Try launching the app. **Note:** Because the build is unsigned, macOS may block it from downloading/opening on the first try (`"RollingCars" Not Opened`).
4. To approve it:
   - Click **Done** (do **not** click *Move to Trash*).
   - Open **System Settings → Privacy & Security** and scroll down to the **Security** section.
   - Click **Open Anyway** next to the message about `RollingCars` and confirm with your password or Touch ID.
   - *(Alternative)* Remove the quarantine attribute via Terminal:
     ```bash
     xattr -cr /Applications/RollingCars.app
     ```
5. Launch `RollingCars.app` normally.
