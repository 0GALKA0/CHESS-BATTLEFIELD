# CHESS: BATTLEFIELD

> **Android engine migration:** the active Android port is now being built in **Godot 4** under [Godot/](Godot/). The former Unity project is retained as a legacy/reference implementation and is no longer the intended Android build path. Godot APK builds are configured in [GitHub Actions](.github/workflows/godot-android.yml). A downloadable APK will appear in [Releases](https://github.com/0GALKA0/CHESS-BATTLEFIELD/releases) only after the Godot export workflow completes successfully.

[Open the Godot project guide](Godot/README.md).

A cross-platform 3D chess game project for Unity 6, targeting Android and Windows.

## Cover artwork\n\n![CHESS: BATTLEFIELD cover](Assets/Art/CHESS_BATTLEFIELD_COVER.svg)\n\n## Current implementation

- Runtime-generated 3D board and procedural chess-piece meshes, soft directional shadows and three selectable arena palettes (dark, castle, snow).
- Twelve faction-specific 3D chess figures (Pawn, Rook, Knight, Bishop, Queen and King for Ivory and Obsidian) are generated from the editable Blender source and imported as Unity prefabs. Every board figure has a subtle idle animation and its own move path; castling gets a rook slide, promotion gets a spinning reveal, and captures stage two rigged dark-fantasy fighters with six rank-specific attacks, defeat reactions, camera framing, shockwaves and sparks. The Bishop is now a sniper: both 3D factions carry a scoped precision rifle, and its capture animation includes a steady aim, breath hold, trigger recoil, muzzle flash, tracer streak and delayed target hit. A branded cover is included and converted into the Android app icon during packaging.
- Blender generator that exports 12 separate centered faction FBX meshes (six piece types per side) plus an editable `.blend` source; actual Blender export still needs an installed Blender run.
- Orthodox move validation in a standalone C# rules engine: check, checkmate, stalemate, castling, en-passant, promotion and 50-move draw claims, 75-move automatic draw and fivefold repetition draw.
- Local alpha-beta AI with move ordering and a capture quiescence search; four selectable search-depth presets.
- Human vs AI and two-player local modes.
- Legal-move highlights, SAN move list, one-tap PGN clipboard export, collapsible phone move history, match reset, automatic save/resume and piece-weighted capture animation with camera push.
- Editor bootstrap creates `Assets/Scenes/Main.unity` and adds it to Build Settings automatically.
- A .NET 8 regression-test harness and GitHub Actions workflow for chess rules and AI.

See [Docs/ROADMAP.md](Docs/ROADMAP.md) for the full staged plan and [Docs/BUILD_STATUS.md](Docs/BUILD_STATUS.md) for what has and has not been verified.

## Build APK / Windows

A manual GitHub Actions workflow is provided at **Actions → Build CHESS BATTLEFIELD Android package**. Before running it, add a valid Unity Personal/Pro license file as a repository Actions secret named `UNITY_LICENSE` (Repository → Settings → Secrets and variables → Actions). Run the workflow, wait for a green check, then open the repository **Releases** page and download `CHESS-BATTLEFIELD-Android.zip` from the newest `CHESS BATTLEFIELD Android build` release. The ZIP contains the APK, the cover image and the app icon. The same ZIP is also attached to the workflow run as an artifact. The APK is not present until this workflow completes successfully; a configured Unity license and Android build modules are required.

For a local build, open Unity 6 and use **CHESS BATTLEFIELD → Build Android APK** or **Build Windows x64**.

## Open in Unity

1. Install Unity Hub and Unity Editor 6.0 (the project version is recorded in `ProjectSettings/ProjectVersion.txt`).
2. Download this repository as ZIP or clone it, then open the project folder in Unity Hub.
3. Wait for the editor scripts to generate `Assets/Scenes/Main.unity`.
4. Open `Assets/Scenes/Main.unity` and press Play.
5. For Android, install Android Build Support (SDK, NDK and OpenJDK) through Unity Hub. Select Android in Build Profiles. For Windows, select Windows.

## Controls

- Tap/click a piece, then tap/click a highlighted destination; choose a piece when a pawn promotes. Portrait Android layouts use a compact two-row control bar with a collapsible move-history panel; two-finger gestures orbit and zoom.
- Bottom controls start a new match, undo the last turn (one move locally / the player's move plus AI reply), switch between AI/local play and change AI search depth.
- Right-mouse drag or two-finger drag rotates the camera; mouse wheel / pinch zooms.

## Automated tests

Run with .NET 8:

```bash
dotnet run --project Tests/ChessBattlefield.CoreTests.csproj --configuration Release
```

The suite compiles the rules engine, AI, runtime controller and Editor scene bootstrap against compile-time Unity API stubs, then runs regression assertions covering standard perft positions, pins, castling restrictions, en-passant legality, promotion, checkmate, stalemate, FEN serialization, draw thresholds and AI legal-move output. Threefold repetition and the 50-move rule can be claimed; fivefold repetition and the 75-move rule are automatic. This does not replace testing inside the actual Unity Editor.

## Honest scope

This is still an in-development game. The six chess-piece shapes are procedurally authored in Blender and exported for both factions; the Unity import, visual quality, scale and combat sequence must still be verified in an actual Unity Android build. Combat uses a shared rigged knight champion for the animated fighters, with rank-specific procedural attacks. Online multiplayer, accounts, rankings and cloud saves remain future milestones. The local AI is a compact built-in search engine, not Stockfish. No APK is claimed until the GitHub Actions build has completed successfully and the package has been tested on a device.