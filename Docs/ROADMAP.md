# Development roadmap

## Milestone 1 — playable chess foundation
- [x] Unity 6 project scaffold for Android and Windows
- [x] Runtime 3D board and procedural placeholder pieces
- [x] Legal move generation, check, checkmate, stalemate
- [x] Castling, en-passant and four-choice pawn promotion
- [x] Threefold repetition and 50-move draw claims; automatic 75-move and fivefold repetition draws
- [x] FIDE-style repetition identity (only legally available en-passant rights affect position identity)
- [x] Local player vs AI and two-player pass-and-play
- [x] Move list, legal-move highlighting, reset and undo
- [x] Basic capture lunge, camera push and impact shockwave (placeholder effects)
- [x] Regression suite with standard perft positions
- [x] Editor script generates a main scene and adds it to Build Settings (source-level only)
- [ ] Validate the generated Unity scene in the actual Unity Editor
- [ ] Build and test Android APK and Windows player

## Milestone 2 — production chess presentation
- [x] Procedural faction-specific piece mesh generator with 12 individual FBX exports (Blender run not yet validated)
- [ ] Sculpted, optimized faction-specific production models
- [ ] Rigged fighter variants and bespoke idle / move / capture animations
- [ ] Cinematic camera cuts, hit reactions, particles and sound
- [x] Three selectable arena palettes: castle, dark arena and snow kingdom
- [x] Distinct procedural landmarks for castle and snow arena themes
- [ ] Full production arena layouts, unique props and environmental art
- [x] Promotion picker for queen, rook, bishop and knight
- [x] Compact portrait HUD and collapsible move history
- [x] Automatic match save/resume with move history, AI difficulty and arena preference
- [ ] Main menus, settings, manual save slots and move clocks

## Milestone 3 — stronger chess and analysis
- [ ] Integrate and validate a stronger UCI chess engine (Stockfish candidate)
- [ ] Difficulty presets based on calibrated strength, not only search depth
- [x] SAN move notation and PGN export
- [ ] PGN import and replay
- [ ] Move-by-move evaluation, best line, blunders and accuracy report
- [ ] Post-game analysis screen and training exercises

## Milestone 4 — connected play
- [ ] Online matchmaking and private rooms
- [ ] Server-authoritative move validation and reconnect handling
- [ ] Accounts, ratings, leaderboards and anti-cheat protections
- [ ] Cross-platform Android / Windows online matches

The checked items in Milestone 1 are source-level implementations. Unity Editor playtesting and distributable platform builds are intentionally not marked complete until they are actually run and verified.
