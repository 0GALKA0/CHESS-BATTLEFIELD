# CHESS: BATTLEFIELD

A cross-platform 3D chess game project for Unity 6, targeting Android and Windows.

## Current implementation

- Runtime-generated 3D board and procedural chess-piece meshes, soft directional shadows and three selectable arena palettes (dark, castle, snow).
- A generated, rigged dark-fantasy knight champion is fetched during the Android build and imported through Unity glTFast. Captures spawn attacker and defender fighters with procedural bone animation: separate attack profiles for pawn, rook, knight, bishop, queen and king, plus hit reactions, camera framing, impact rings and rank-specific particle bursts.
- Blender generator that exports 12 separate centered faction FBX meshes (six piece types per side) plus an editable `.blend` source; actual Blender export still needs an installed Blender run.
- Orthodox move validation in a standalone C# rules engine: check, checkmate, stalemate, castling, en-passant, promotion and 50-move draw claims, 75-move automatic draw and fivefold repetition draw.
- Local alpha-beta AI with move ordering and a capture quiescence search; four selectable search-depth presets.
- Human vs AI and two-player local modes.
- Legal-move highlights, SAN move list, one-tap PGN clipboard export, collapsible phone move history, match reset, automatic save/resume and piece-weighted capture animation with camera push.
- Editor bootstrap creates `Assets/Scenes/Main.unity` and adds it to Build Settings automatically.
- A .NET 8 regression-test harness and GitHub Actions workflow for chess rules and AI.

See [Docs/ROADMAP.md](Docs/ROADMAP.md) for the full staged plan and [Docs/BUILD_STATUS.md](Docs/BUILD_STATUS.md) for what has and has not been verified.

## Build APK / Windows

A manual GitHub Actions workflow is now provided at **Actions → Build CHESS BATTLEFIELD**. Before running it, add a valid Unity Personal/Pro license file as a repository Actions secret named `UNITY_LICENSE` (Repository → Settings → Secrets and variables → Actions). Select Android to produce `CHESS-BATTLEFIELD.apk`, Windows for the desktop build, or Both. The workflow uploads the finished build as a downloadable Actions artifact. The APK is not present until this workflow completes successfully; a configured Unity license and the Android build modules are required.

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

This remains an early playable foundation, not a finished commercial game. Combat currently reuses one rigged knight champion model for both factions (re-tinted), with six procedural attack styles; it does not yet have six distinct hero models, handcrafted motion-capture clips, or fully polished cinematic camera/audio/VFX. The actual GLB import and animations still need an in-Unity visual playtest. Online multiplayer, accounts, rankings, cloud saves, tutorials, PGN analysis and a verified packaged APK are not complete. The local AI is a compact built-in search engine, not Stockfish. Those features remain planned milestones. A Unity Editor and Android toolchain are required to produce and validate distributable builds; this repository does not claim that APK/EXE files have already been built.