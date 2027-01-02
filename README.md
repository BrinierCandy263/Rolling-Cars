# RollingCars

**RollingCars** is a 2D multiplayer racing game built with **Unity** and **C#**. The project was awarded a **Bronze Medal at the Infomatrix Ukraine National Programming Contest (2025)**.

> ⚠️ **Note on Git History:** Parts of this project were developed collaboratively on a local machine before being pushed to GitHub. As a result, the repository's commit statistics do not reflect individual contributions — please see the **Team & Contributions** section below.

---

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

Pre-built binaries are available on the **[Releases](../../releases)** page (latest: `v0.0.4`).

### Running on macOS
Because the macOS build is currently unsigned, Gatekeeper may block it on first launch (`"RollingCars" Not Opened`). To run it:

1. Move `RollingCars.app` to `/Applications` (or keep it in your preferred folder).
2. Either go to **System Settings → Privacy & Security** and click **Open Anyway**,  
   **OR** remove the quarantine attribute via Terminal:
   ```bash
   xattr -cr /Applications/RollingCars.app
