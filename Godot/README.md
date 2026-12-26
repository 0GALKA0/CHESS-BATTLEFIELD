# CHESS: BATTLEFIELD — Godot edition

This is the new Godot 4 project. The legacy Unity project is retained in the repository for reference; the Android build path is being moved to Godot.

## Open locally
1. Install Godot 4.3 or newer.
2. Open this folder (the one containing project.godot).
3. Press F6/F5 to run the Main scene.

## Android
Install Godot export templates and Android export prerequisites (Android SDK, JDK 17, debug keystore). The export preset targets ARM64 APK. The GitHub Actions workflow will install Godot and Android tooling, export the APK, and publish a ZIP when configured and verified.

## Current prototype scope
Procedural 3D board and pieces, legal move selection, core move rules, local minimax opponent, three arena looks, capture impact and Bishop sniper tracer. This is a migration baseline; do not treat it as a feature-complete replacement until the full Unity feature set has been ported and tested.


## Latest development update

- Six distinct procedural idle motion profiles are implemented (Pawn, Knight, Bishop sniper, Rook, Queen, King).
- Six distinct procedural capture attack profiles are implemented, including the Knight leap, Rook slam, Queen sweep, King lunge, and Bishop aim/recoil.
- Capture targets now receive a fall/defeat reaction; Bishop captures add a visible tracer shot.
- Normal piece movement and castling rook movement animate before the board refresh.
- Selected-square and legal-destination markers are shown.
- Knight, Rook, Queen and King silhouettes have additional 3D geometry; Bishop retains its rifle and scope.
- Castle, Dark and Snow palettes now change board tile colors and arena pillars.

**Verification warning:** these changes have been committed, but this environment has not run the Godot editor or Android exporter. Treat the build as unverified until the GitHub Actions workflow completes successfully and the APK is installed and tested on a device. The current rules smoke test is a starting-position / e2-e4 regression check, not a complete chess-rules certification.


### Capture death effect

A captured piece now breaks apart into 22 small 3D fragments. The fragments burst outward and upward, spin independently, shrink, and fade away. The original model is removed after the burst. The same effect is used for ordinary captures and en-passant captures; the Bishop sniper shot is sequenced before the destruction burst.

This is a procedural real-time effect built from 3D meshes and tweens, not a pre-rendered animation. It is committed but still requires an actual Godot runtime and device test.
