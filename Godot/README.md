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


## Character and checkmate update — 2026-12-26

The procedural battlefield characters were revised to match the current design brief:

| Chess piece | Battlefield character | Distinctive look / equipment |
|---|---|---|
| Pawn | Light infantry swordsman | Light armor, short cape, one-handed sword |
| Rook | Heavy shield guardian | Broad armor, large decorated shield, sword |
| Knight | Mounted cavalry | Rider mounted on a warhorse; horse body, head, muzzle and four legs |
| Bishop | Sniper | Armored marksman with long rifle and scope |
| Queen | Legendary champion | Elite ornate armor, long cloak, tall crest/crown and oversized greatsword |
| King | Field commander | Royal command armor, crown and sword |

Both sides use the same silhouettes with separate light ivory/gold and dark charcoal/crimson materials.

### Combat and checkmate animations

- Pawn: quick forward sword strike.
- Rook: heavy overhead slam.
- Knight: mounted charge and horse leap.
- Bishop: aim, firing pause, recoil and tracer.
- Queen: broad greatsword sweep followed by a second cut.
- King: decisive forward lunge.
- Captured unit: 22-piece shatter burst.
- Checkmate: the losing king falls, while the winning unit performs a victory pose.

**Important limitation:** these characters are currently procedural meshes assembled from 3D primitives in Godot. They are more human-shaped and role-specific than the earlier chess-token silhouettes, but they are not yet detailed sculpted, skinned, externally rigged character assets. The horse and rider are currently a combined procedural assembly, not a separately rigged horse-and-rider animation system.

**First-device-test status:** the source changes are committed, but no successful Godot/Android workflow run has been returned for the latest commit. The APK and in-game animations therefore remain unverified. Do not treat this update as a confirmed installable release until the build succeeds and the APK is tested on Android.


## Combat animation direction — For Honor-inspired

The intended combat feel is weighty, grounded medieval melee combat inspired by the pacing and readability of For Honor, without copying its proprietary animation assets.

### Required animation phases
1. **Combat idle:** guarded stance, breathing, subtle weight shifts; mounted cavalry has separate horse movement.
2. **Anticipation:** feet and hips plant, shoulders turn, weapon draws back before an attack.
3. **Attack:** readable weapon arc with body rotation and footwork; attacks must not be represented by rotating the whole chess piece alone.
4. **Impact:** short hit-stop, weapon contact spark, defender recoil and directional stagger.
5. **Recovery:** weapon returns to guard and the fighter regains balance before the next turn.
6. **Defense:** guard raise, shield block, weapon parry and deflect reactions where the move context allows them.
7. **Defeat:** hit reaction followed by a grounded fall; the checkmated king receives a dedicated defeat sequence.
8. **Victory:** brief unique victory pose for the winning unit.

### Role-specific combat language
- Pawn: disciplined one-handed sword cuts, compact guard and short step-in.
- Rook: shield-first advance, shield bash, heavy counter-swing; slow and hard to stagger.
- Knight: mounted approach, horse step/charge, rider's lance or sword strike; horse and rider need coordinated separate rigs.
- Bishop: sniper remains a ranged specialist; controlled aim, shot, recoil and reload/bolt cycle rather than melee sword choreography.
- Queen: elite greatsword fighter; powerful diagonal cut, reverse cut, turning finisher and planted recovery.
- King: measured commander; guarded sword work, deliberate counter and authoritative finishing strike.

### Checkmate cinematic
The final move should briefly slow down, show the decisive strike, play a unique king hit reaction and fall, then show the winning piece's victory pose. Keep the camera framing readable on a phone and avoid a long unskippable cinematic.

### Technical requirement before claiming this is complete
The current Godot prototype uses root-node tweens and primitive meshes. Those cannot deliver authentic For Honor-like limb, weapon, horse gait, parry or contact animation. The next production step is to replace the prototype meshes with properly rigged humanoid/horse GLB assets, add AnimationPlayer/AnimationTree state machines and retarget authored or licensed motion clips. The current root-level attack/fall tweens are placeholders only; this section is the target specification, not a claim that the full system is already implemented or tested.


## Royal King and special game-state scenes — 2026-12-26

- The King now has a more opulent sovereign silhouette: layered ceremonial breastplate, broad mantle, long cloak with gold edging, raised crown details, jewel accents and a larger royal sword.
- Check is now shown explicitly in the status text and triggers a short defensive guard reaction on the threatened King.
- Checkmate now stages a decisive decapitation-style defeat beat: a separate crowned head prop arcs away, then the King falls; the winning piece performs its victory pose.
- Stalemate now triggers a surrounding scene: nearby enemy units close in slightly while the trapped King turns to look around. The result remains a draw.

These scenes are procedural approximations built from primitive meshes and root transforms. The detached head is a stylized head prop, not a detailed gore model. The project still needs Godot runtime validation; no successful Android build or device test is confirmed.
