# Move Controller Extra 2.2

A posing window for **Honey Select StudioNEO** by **EroGraphy**. It moves, turns and scales FK bones, IK nodes,
characters and items with drag boxes, works on many bones at once, and adds camera controls, copy and paste of
poses and characters, a Kinematics panel and layouts you arrange yourself. It continues Move Controller 1.4.2 and its HS1 fix builds
(1.4.2-hs1.x); the DLL keeps its old name, `MoveController.dll`, so it replaces the old one and keeps its
settings. It works together with HSPE, DragDoll, Animation Retarget and Timeline.

Players: see [MoveController_README.txt](MoveController_README.txt) for installing and using it, and
[WHATS_NEW.md](WHATS_NEW.md) for the changes. Download the ready-to-use zip from **Releases**.

## Features
- **Two layouts:** the usual vertical window, or a horizontal one in two rows; each also as a compact window.
- **Edit layout** (pencil): drag the buttons where you want them; hide the ones you don't need in the hidden
  buttons tray, where they still work. Each layout keeps its own arrangement.
- **Button explanations:** left-click the i button, then any button, to see what it does.
- **Drag boxes** in a 4 x 7 grid: Move XZ / Y, Move to Camera, C R P (Copy / Reset / Paste Transform), world
  Rotate X / Y / Z, coloured Move and Rotate rows on the selected node's (or object's) own axes, and a Scale row.
  More in the tray: Reset XYZ, Copy / Paste / Reset xform, Add to Timeline.
- **Value lines** under the boxes; double-click (or single-click, in the options) a box to type a value for
  everything selected.
- **Many bones at once:** Shift+click nodes in the scene, scroll along bone chains, grow chains; a yellow ring
  marks the driving node.
- **Counter**: the second bone of a left/right pair counterrotates (per-axis tables); finger spread with
  several fingers selected. Ctrl+click mirrors the pose of the selected characters (through HSPE). Ctrl+click
  on Select Opposite or Add Opposite mirrors one limb onto the other side.
- **Orbit**: selected objects travel around a pinned pivot, on local, world or camera axes (also Alt+drag on the
  grey Rotate boxes; Ctrl+drag turns everything around the crosshair).
- **Camera row**: Tilt, FOV, Look / Walk (look around and walk from where the camera stands), Copy / Paste
  Camera.
- **Anim box**: scrub the animation, change its speed, restart it.
- **Tools menu, Copy/Paste tab**: six clipboard slots for bone selections, characters (pose, state, position,
  HSPE dynamics, breasts and blend shapes; poses also onto the other sex, with Animation Retarget for the animation),
  objects and world alignment (right-click a slot to paste it at once); HSUS-style Reset Transform.
- The tools menu can be dragged and docks to any side of the window; it remembers its place.
- **Tools menu, Kinematics tab**: FK / IK and their parts on and off, node visibility, hand patterns, Animation
  Ref., IK / FK Mirror, FK and IK at once, DragDoll on / off, Add to Timeline (Timeline 2.1.0 or newer), the
  game's handle buttons.
- Joint hinge and natural rotation limits for knees, elbows and fingers; legacy controls style.
- Ctrl / Shift speed keys, middle-click reset, one undo step per drag or paste.
- The window follows NeoUIManager's UI scale and keeps its place on the screen. Window places and layouts are
  kept in `UserData\MoveController\window.ini`, not in modprefs.ini.
- Translations: Japanese, Korean, Chinese (Simplified, Traditional), Russian. See [TRANSLATION.md](TRANSLATION.md).
- Also runs in the Unity 6 port (StudioNEOModern).

## Building
1. Install Visual Studio 2022 or newer with the **.NET desktop development** workload.
2. Open `MoveControllerExtra.sln`.
3. Point the project at your game: change `GameDir` at the top of `MoveControllerExtra.csproj` to the folder
   that contains `StudioNEO_64.exe`. Or copy the game DLLs listed in `lib\PUT_GAME_DLLS_HERE.txt` into the
   `lib` folder.
4. Build the **Release** configuration (use **Rebuild** after changing an icon). `bin\Release\net35` then holds
   `MoveController.dll`, `PluginTranslation\MoveController\*.txt` and `MoveController_README.txt`.

The project references these game files (never included, never copied): `Plugins\0Harmony.dll` and, from
`StudioNEO_64_Data\Managed`, `Assembly-CSharp.dll`, `Assembly-CSharp-firstpass.dll`, `IllusionPlugin.dll`,
`UnityEngine.dll`, `UnityEngine.UI.dll` (plus `UnityEngine.UI.Translation.dll` when present). HSPE, DragDoll,
Animation Retarget, Timeline and NeoUIManager are reached at run time through reflection, not referenced.
Target: .NET Framework 3.5 (Unity 5.3).

## Source layout
- `HSObjMove/` the plugin: window (`MoveCtrlWindow.cs`), horizontal layout and tools menu docking (`Layout.cs`),
  edit layout and the hidden buttons tray (`EditLayout.cs`), compact window (`Compact.cs`), C R P and small icon
  buttons (`Crp.cs`), button explanations (`HelpPick.cs`), drag gestures, camera and Anim boxes, value boxes,
  Copy/Paste tab (`ClipboardTab.cs`), Kinematics tab (`FkIkTab.cs`), mirror opposite limb (`MirrorLimb.cs`),
  settings and game patches (`Hs1Patches.cs`), window.ini (`UiStore.cs`), translations, and the HSPE, DragDoll,
  Animation Retarget and Timeline links (`TimelineBridge.cs`)
- `UILib/` window dragging
- `Resources/objmoveresources.unity3d` the window's original UI bundle (embedded in the DLL)
- `Resources/Icons/` button icons (embedded in the DLL), drawn by `tools/make_icons.py`
- `PluginTranslation/MoveController/` language files

## Credits
Move Controller Extra by EroGraphy, written with Claude (Anthropic).
Original Move Controller by Mikke, ExtraMoveAxis by ManlyMarco, ExtraMoveAxisPlus by Freelancer604,
HSPE by Joan6694 and Mucski. UILib window dragging from Joan6694's UILib. NeoUIManager-DeveloperKit
window repositioning by Gru8ster. Timeline update by Mucski.
Ideas from ExtraMoveAxis Plus, ExtraMoveAxis Pro by asdf (Cerezita's workshop), VNGE SceneSaveState by Keitaro and CountD360.

## License
The changes of this HS1 update are released under the [MIT license](LICENSE), Copyright (c) 2026 EroGraphy.
The original Move Controller and ExtraMoveAxis code and their graphics remain the work of their authors.
