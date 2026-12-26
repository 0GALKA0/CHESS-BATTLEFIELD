# Development roadmap

## Milestone 1 — playable chess foundation
- [x] Unity 6 project scaffold for Android and Windows
- [x] Runtime 3D board and procedural placeholder pieces
- [x] Legal move generation, check, checkmate, stalemate
- [x] Castling, en-passant, promotion and fifty-move draw
- [x] Threefold repetition detection in match controller
- [x] Local player vs AI and two-player pass-and-play
- [x] Move list, move highlighting and reset
- [x] Regression suite with standard perft positions
- [ ] Validate the Unity scene in the Unity Editor
- [ ] Build and test Android APK and Windows player

## Milestone 2 — production chess presentation
- [ ] Sculpted, optimized faction-specific piece models
- [ ] Rigged fighter variants and bespoke idle / move / capture animations
- [ ] Cinematic camera cuts, hit reactions, particles and sound
- [ ] Three or more arenas: castle, dark arena and snow kingdom
- [ ] Menus, settings, save/load, move clocks and promotion picker

## Milestone 3 — stronger chess and analysis
- [ ] Integrate and validate a stronger UCI chess engine (Stockfish candidate)
- [ ] Difficulty presets based on calibrated strength, not only search depth
- [ ] PGN import/export and replay
- [ ] Move-by-move evaluation, best line, blunders and accuracy report
- [ ] Post-game analysis screen and training exercises

## Milestone 4 — connected play
- [ ] Online matchmaking and private rooms
- [ ] Server-authoritative move validation and reconnect handling
- [ ] Accounts, ratings, leaderboards and anti-cheat protections
- [ ] Cross-platform Android / Windows online matches

The checked items in Milestone 1 are source-level implementations. Unity Editor playtesting and distributable platform builds are intentionally not marked complete until they are actually run and verified.
