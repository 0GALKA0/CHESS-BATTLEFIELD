# Current verification status

Last verified source milestone:
- 45 regression assertions pass in GitHub Actions; the latest full CI run also compiles the Unity-facing source against stubs and syntax-checks the Blender generator.
- Standard chess perft checks pass through depth 4 from the initial position, depth 3 on Kiwipete, and additional endgame / promotion positions.
- Tests cover pins, castling through attacked squares, en-passant legality, promotion, checkmate, stalemate, FEN serialization, effective en-passant repetition identity, the 75-move threshold, SAN check/capture/castling/promotion/disambiguation and PGN export.
- Repetition identity now ignores an en-passant target when no legal en-passant capture exists. Threefold repetition and the 50-move rule are claimable in-game; fivefold repetition and the 75-move rule end the game automatically.
- The standalone AI returns a legal move, finds a tested mate-in-one and uses a transposition table to reduce repeated alpha-beta search. Move history is displayed in SAN and can be copied as PGN. Three arena themes (dark, castle, snow) are selectable, with theme-specific palettes and landmark geometry.
- The Unity runtime controller, dedicated board components, Editor scene-bootstrap scripts and post-game analysis UI compile against a small compile-time Unity API stub surface.
- Offline post-game review reconstructs each move from saved FEN snapshots, compares it with a shallow local-engine choice, labels inaccuracies/mistakes/blunders, and calculates an estimated accuracy percentage. The analysis is available after a finished match from the ANALYSIS action. It is a lightweight local estimate, not Stockfish-level evaluation.
- Matches automatically save and resume through PlayerPrefs, including move history, result, arena and AI settings; saving also runs when the app pauses or exits.
- The portrait HUD has a compact two-row layout, and the directional arena light enables soft shadows (source-level only).

Not yet verified:
- Opening the project in the actual Unity 6 Editor.
- Actual 3D rendering, touch/mouse interaction, responsive portrait HUD, camera feel and AI responsiveness on a phone.
- Android APK and Windows executable builds or device testing.
- Executing the Blender exporter to inspect the 12 FBX outputs in Blender/Unity; production sculpt quality and rigging.
- Production character models, rigged combat animations, fully polished arenas, online multiplayer, PGN import/replay, and stronger Stockfish-class analysis.

The stub compile is a source-level guard only; it is not a substitute for importing, playing and building the project in Unity.


## Build pipeline added (2026-12-26)

- Added Editor build entry points for Android ARM64 APK and Windows x64.
- Added manual GitHub Actions workflow `.github/workflows/build.yml` to build either platform or both and upload the resulting `Build/` folder as a downloadable artifact.
- The workflow requires a valid Unity license file in the repository Actions secret `UNITY_LICENSE`. This secret is not available to the repository integration, so no APK/EXE can be claimed until the repository owner adds it and a run succeeds.
- No Unity Editor/Android SDK is installed in this development environment; the actual Unity import, scene playtest, and device performance checks remain unverified.


## Rigged capture animation milestone (2026-12-26)

- Generated a single humanoid dark-fantasy knight champion and completed a rigged low-poly GLB export (5.67 MB). The model is hosted as a build input and downloaded into `Assets/Art/BattleKnight.glb` by the Android build workflow.
- Added Unity glTFast 6.21.0 so Unity imports the GLB to a native asset. The Editor build entry point creates `Assets/Resources/BattleKnight.prefab` before building.
- Capture flow now spawns attacker and defender instances of the rigged fighter, tints them for the two factions, and drives procedural bone animations. There are separate attack timing/silhouette profiles for pawn, rook, knight, bishop, queen and king; the knight leaps, rook performs a heavier overhead blow, bishop uses a two-arm spell-like cast, queen and king have follow-through flourishes, and the defender plays a knockback/fall reaction.
- Capture impacts now use piece-specific color bursts, expanding rings and particle-like sparks.
- GitHub Actions regression compile passed at commit `03a8540` for the preceding code state. The latest animation/VFX commits are still being checked by Actions.
- Important limitation: this is one shared rigged knight fighter reused for both sides, not six bespoke character meshes. The model and animations have not yet been visually inspected inside Unity, and no APK has been produced.
