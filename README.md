# White Sofa Patch

An unofficial Windows patch for the Steam edition of **Hippocampal: The White Sofa**. It fixes the opening movie's forced switch to 720p and offers fullscreen 16:9 resolutions up to native 4K. The 120 FPS preset keeps fog, particles, bloom and depth of field. Small shadows fade sooner to improve frame pacing.

## Install

1. Install the game through Steam, then close it.
2. Open **Releases** on this repository and download **WhiteSofaPatch.exe**. [Verify the download](SECURITY.md#verify-the-download) before running it. The source archive is for developers.
3. Run the patcher. Confirm the game folder or choose **Browse** and select the folder containing Binaries and UDKGame.
4. Choose the resolution and frame limit, then click **Apply patch**. Wait for verification.
5. Launch the game normally in Steam. Leave the in-game resolution selector alone. Remove custom Steam launch options that force another renderer or resolution if you want the tested DirectX 11 settings.

Requires Windows with .NET Framework 4.8 and write access to a local Steam library. No separate PowerShell, Node or developer tools are needed to run the patcher. The executable has no Windows Authenticode signature. If Windows policy blocks it, keep your security protections enabled.

Supported game files are from Steam app 300900, build 266277. Other builds and previously modified opening maps are refused. If you already installed an earlier patch without this tool's backup, use that patch's own restore tool first.

## Settings and controls

- 1280 × 720, 1920 × 1080, 2560 × 1440 or 3840 × 2160 at 100% render scale. The default is the largest preset that fits the primary display.
- 120 FPS cap with a 62 FPS fallback for timing-sensitive gameplay. Actual performance depends on the scene and hardware.
- 16× anisotropic filtering, VSync off and engine mouse smoothing off. Sensitivity and the game's camera inertia are preserved.
- Dynamic shadows remain on. Small projected shadows begin fading earlier, with thresholds of 160 and 256. Maximum shadow resolution is unchanged.
- Optional controller mapping assigns jump / rise to A, RB and left stick click, duck / descend to B, LB and right stick click, use to X and pause to Start. Clear the checkbox to leave current bindings alone. Keep a mouse available for menus.

An existing resolution choice in Data/Resolution_Id.bin can override the display preset. The patcher never deletes that file or changes saved progress. If a previous choice persists, close the game and move only that setting file to a safe location before applying the preset again.

## Restore

Run the patcher again and click **Restore originals**. This replaces four complete INIs and the opening map, including settings changes made since the first backup. The backup stays in WhiteSofaPatch.Backup inside the game directory. Keep it private and keep a copy before uninstalling or verifying files in Steam. Reapplying uses the same original backup.

## What changes

The patcher edits DefaultEngine.ini, UDKEngine.ini, DefaultInput.ini and UDKInput.ini in UDKGame/Config. It rebuilds one compressed block in UDKGame/CookedPC/Hcpl/cinematicas1.udk locally to blank the first 16-byte resolution command. It checks the game executable and map against the supported build, verifies the rebuilt map, stages replacements and attempts rollback if a write fails. No game executables, DLLs or shared system settings are modified.

This release uses the tuned settings for normal Steam launches. The game can create diagnostic logs and attempt its own hardware survey. The patcher has no networking, telemetry, resident service or automatic updater. See [security and privacy](SECURITY.md).

## Build and test

Run **build.cmd** from the source folder using Windows with the .NET Framework 4.x compiler. Output goes to `out/WhiteSofaPatch.exe`. No package downloads are required.

The **Windows build** workflow runs on pushes to `main` and tags starting with `v`. Maintainers can also run it manually. Its `WhiteSofaPatch-Windows` artifact includes the executable, a checksum file and the licence. For public builds on `main` and version tags, the workflow also generates [GitHub build attestations](SECURITY.md#verify-the-build).

Run **tests/run.cmd** with the path to a clean, supported game installation as its quoted argument. Tests work on temporary copies. They cover the map hash, apply, repeat apply, restoration, a failed write, altered backups, alternate display settings and preservation of a sample save. They do not start Steam or the game.

## Licence

The patcher's code and documentation are released under the [MIT licence](LICENSE). Include that notice when redistributing the patcher. The licence excludes the game and its assets, including the map rebuilt on your computer. You need a separately installed copy of the game.

This project has no affiliation with the game's developers, Valve or Epic Games.
