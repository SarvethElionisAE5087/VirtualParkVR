# Installation Guide

## Requirements

- Unity Hub and Unity Editor **6000.5.10f1**.
- Git for Windows and Git LFS (LFS 3.x is suitable; 3.7.1 was available during repository preparation).
- A 64-bit Windows development computer. An SSD, 16 GB RAM or more, and a modern DirectX-capable GPU are recommended for this Editor asset set. These are development recommendations; no formal minimum or headset frame-rate guarantee has been measured.
- Internet access on first open for Unity Package Manager dependencies listed in the committed manifest.

## Clone and hydrate assets

```powershell
git lfs install
git clone https://github.com/SarvethElionisAE5087/VirtualParkVR.git
cd VirtualParkVR
git lfs pull
```

This is a private repository; authenticate with an account that has repository access before cloning. Git LFS is configured for three large files only. If a clone shows pointer files instead of the model/clip, run `git lfs pull` after authenticating to GitHub.

## Open in Unity

1. Open Unity Hub and choose **Add project from disk**.
2. Select the cloned repository root—the directory containing `Assets`, `Packages`, and `ProjectSettings`.
3. Launch with Unity **6000.5.10f1**. Let Package Manager resolve the committed manifest and lock file, then wait for asset import and shader compilation.
4. Open `Assets/VirtualPark_Main.unity`. This is the enabled gameplay scene in `ProjectSettings/EditorBuildSettings.asset`; the included sample scene is disabled.
5. Enter Play Mode. Click the Game view before using simulator keyboard/mouse input.

A first import recreates the excluded `Library/` cache and may take time. Ensure the local disk has several gigabytes free; the project’s existing `Library` measured about 2.9 GiB and is safely regenerated. Closing Unity before removing `Library/` prevents file locks. Unity recreates it at next open. Do not remove `Assets/`, `Packages/`, `ProjectSettings/`, or project `.meta` files when cleaning the cache.

## Packages and XR

Versions are recorded in `Packages/manifest.json` and `Packages/packages-lock.json`; do not install packages from this guide by guesswork. OpenXR/XR Management and XR Interaction Toolkit are already configured. In Play Mode without a connected headset, use the existing XR Device Simulator. A simulator session is desktop testing, not evidence of headset compatibility.

## Disk and backups

`Backups/`, `SourceDownloads/`, `Tools/ThirdParty/`, `Library/`, `Logs/`, and `UserSettings/` are excluded from Git. The first three are local authoring/backup/download or bundled-tool material and are not runtime scene dependencies per the project’s recorded setup. Keep personal backups outside the repository. A remote clone restores committed assets and settings; it does not restore local editor layout or backups.