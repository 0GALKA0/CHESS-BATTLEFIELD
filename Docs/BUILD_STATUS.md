# Current verification status

Last verified source milestone:
- 34 regression assertions pass in GitHub Actions.
- Standard chess perft checks pass through depth 4 from the initial position, depth 3 on Kiwipete, and additional endgame / promotion positions.
- Tests cover pins, castling through attacked squares, en-passant legality, promotion, checkmate, stalemate and FEN serialization.
- The standalone AI returns a legal move in the test position.
- The Unity runtime controller and Editor scene-bootstrap scripts compile against a small compile-time Unity API stub surface.

Not yet verified:
- Opening the project in the actual Unity 6 Editor.
- Actual 3D rendering, touch/mouse interaction, camera feel and AI responsiveness on a phone.
- Android APK and Windows executable builds or device testing.
- Production character models, rigged combat animations, arenas, online multiplayer and post-game analysis.

The stub compile is a source-level guard only; it is not a substitute for importing, playing and building the project in Unity.
