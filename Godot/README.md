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
