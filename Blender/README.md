# Blender asset generation

Requirements: Blender 3.6 or newer (Blender 4.x recommended), with Blender's FBX exporter available. In Blender 4.2+, install/enable the FBX I/O extension if `bpy.ops.export_scene.fbx` is unavailable.

1. Open Blender.
2. Switch to the Scripting workspace.
3. Open `Blender/generate_chess_assets.py` from this repository.
4. Press **Run Script**.
5. The script creates `Assets/Art/Generated/` and exports:
   - `Ivory_Pawn.fbx` through `Ivory_King.fbx`
   - `Obsidian_Pawn.fbx` through `Obsidian_King.fbx`
   - `ChessBattlefield_Assets.blend`, the editable source scene.

Each FBX contains one centered piece assembly with its metallic faction material and gold trim. Import the FBX files into Unity by keeping them under the project's `Assets/` folder.

The generator is syntax-checked in GitHub Actions and selects Eevee Next on newer Blender versions with a fallback to Eevee on Blender 3.6. The actual Blender export and Unity import still need to be run and visually inspected before these meshes can replace the runtime primitive pieces in a release build.
