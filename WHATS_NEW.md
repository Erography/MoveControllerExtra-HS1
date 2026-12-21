# Move Controller Extra: what's new

Move Controller Extra continues the HS1 fix build of Move Controller (1.4.2-hs1.9, below). The DLL keeps its
name, `MoveController.dll`, and all settings carry over.

## 2.2 (release)
Move Controller Extra 2.2 by EroGraphy: the test builds 2.2-b1 to 2.2-b11 below, released.
- **Edit layout** (pencil in the title bar): drag the buttons to new places in either layout. The window has an
  area for large boxes, one for small buttons and (horizontal) a column for the title bar, sliders and handle
  buttons; a button takes the size of the area it is dropped in, buttons in the way swap or are pushed aside, and
  empty rows and columns close up so the window shrinks. The handle buttons can also take three cells of the
  small buttons area, side by side or upright (right-click or the mouse wheel while dragging them switches).
  Enter, Esc or the pencil: done.
- **Hidden buttons tray** (right-click on the pencil): hidden buttons live here and still work. It snaps to the
  screen edges and docks to the window or the tools menu. Default layout puts every button back.
- **Compact window** (options), in both layouts: short sliders with their icon on the knob; horizontal with a
  narrow two-row title block (X, i, pencil, wrench, gear, as the full title bar reads).
- **New buttons:** C R P (Copy / Reset / Paste Transform with the left / middle / right mouse button, like the
  HSUS buttons) in Reset XYZ's place; in the tray Reset XYZ, Copy xform, Paste xform, Reset xform and Add to T/L.
- **Add to Timeline** (Kinematics tab, or the tray): Timeline tracks for everything selected in one go, one undo
  step in Timeline. Needs mucski's Timeline 2.1.0 or newer.
- **Ctrl+click on Select Opposite or Add Opposite** mirrors the driving bone's limb (hand with fingers, arm or
  leg) onto the other side. Taking the opposite side out of the selection (Ctrl+click on Add Opposite before)
  is now a right-click on Add Opposite.
- **Alt+click on i** keeps explaining: click one button after another; Esc, Enter or a click elsewhere ends it.
- **Move XZ / Move Y:** right-drag turns the selected characters / items (Move Y around Y, Move XZ around X,
  Alt+right-drag around Z); Space+drag on Move XZ moves along X only, Space+right-drag along Z only.
- **Grey Rotate X / Y / Z:** Ctrl+drag turns everything selected around the crosshair; Alt+drag is Orbit on that
  axis.
- **Options:** an "Options" heading and an X; Single-click to type, Driving node circle and Compact window are
  new. Move crosshair moved to a menu on the Look / Walk box (double-click).
- **Tools menu:** the FK & IK tab is now Kinematics; small handle buttons and an X at the bottom of both tabs.
- Middle-click on a slider resets it; angles show a degree sign; all grey text and icons in one colour.
- Window places, tools menu places, the tray and edited layouts are kept in UserData\MoveController\window.ini
  instead of modprefs.ini (moved over by themselves).
- Fix: pressing another box while an input box was open could leave the mouse cursor hidden.
- Fix: Esc that closes an input box, edit mode, a menu or the explanations no longer opens the game's "exit?"
  dialog when it is held a little longer.
- Translations (Japanese, Korean, Chinese Simplified and Traditional, Russian) for everything new.

## 2.2-b11 (test build)
- Horizontal window: the Options window opens 10 units further right; the compact window opens it in the same
  place (clear of the game's icons when the window is at the screen's left edge).
- Compact horizontal: the title block is 2 units taller, with 2 more between "Move" and its icons; the sliders
  sit 1-2 units lower and 1 closer together; the handle buttons stay where they were.

## 2.2-b10 (test build)
- **Compact window** (Options; was "Compact horizontal") for both layouts. Horizontal: a narrow
  left column with a two-row title block ("Move", then gear, wrench, pencil, i, X equally spaced), short
  sliders with their icon on the knob and the handle buttons; in edit mode these three move up and down as in
  the full horizontal window; a thin dark strip at the right end for dragging. Vertical: the two short sliders
  side by side in one row. modprefs compactWindow (replaces compactHorizontalWindow, which is deleted).
- Move XZ: Space+drag along the world X axis only, Space+right-drag along Z only; Alt+right-drag rotates around
  the world Z axis (was Space+right-drag).
- Rotate X / Y / Z (grey boxes): Ctrl+drag = all selected turn around the crosshair; Alt+drag = Orbit (around
  the first one, or the pinned pivot) on that world axis. Ctrl doesn't slow these drags down.
- Options: "Driving node circle" (on by default; modprefs drivingNodeCircle). "Move crosshair on look/walk"
  moved to a menu on the Look / Walk box (double-click); the box's drag now starts when the mouse moves.
- Angles show a degree sign when it fits.
- All grey text, numbers and icons on the light panels in the title bar's colour (the arcs at full strength,
  checkbox ticks, X buttons, slot letters too); the title bar's own signs and the pop-ups are unchanged.
- Button explanations reworded.

## 2.2-b9 (test build)
- Fix: with Single-click to type on, pressing another box while an input box was open (e.g. two scale boxes) left
  the mouse cursor hidden. The open input box is now applied before the new drag starts, and a hidden cursor
  without a drag in progress is always given back.
- Compact horizontal: all title buttons on the right strip (gear, wrench, pencil, i, X); the left strip is a third
  as wide, only for dragging the window. The window is about 14 units shorter.
- Options window: an X at the top right (as on the tools menu); options can take two lines with the checkbox
  level with the first ("Move crosshair on / look/walk").
- Hidden buttons tray: X as on the tools menu, away from the edge; default order Reset XYZ, Copy xform, Paste
  xform, Reset xform, Add to T/L, handle buttons. A tray docked to the window no longer ends up over it when its
  side has no room (it goes to the nearest free side).
- Kinematics tab: "nodes" 4 units to the left.

## 2.2-b8 (test build)
- Window places, tools menu places, the hidden buttons tray and edited layouts are saved in their own file,
  `UserData\MoveController\window.ini`, no longer in modprefs.ini. The old entries move over by themselves the
  first time (and are deleted from modprefs.ini). Defaults aren't written: a layout put back to its default
  disappears from the file. Deleting the file resets all of it.
- Compact horizontal is switched only in the settings (no button under the tray any more); Default layout keeps
  the compact form and only puts the buttons back.
- The tray is as wide as the vertical window.
- Edit mode: its hint stays as long as the i button's (3 s); Enter ends edit mode too; the tools menu stays open.
- The i button's hint is drawn over the blue outlines.
- Settings: an "Options" heading; one evenly spaced line per option, in this order: Legacy controls style, Joint
  hinge, Joint rotation limits (indented), Move crosshair on look/walk, Single-click to type, Horizontal window,
  Compact horizontal (indented, greyed while the window is vertical).

## 2.2-b7 (test build)
- Four new buttons, in the hidden buttons tray to start with: **Copy xform**, **Paste xform**, **Reset xform**
  (as the HSUS buttons; the same clipboard as C R P) and **Add to T/L** (Add to Timeline). Drag them into the
  window like any other button. Saved layouts from b5/b6 get them in the tray.
- **Compact horizontal window** (settings, or the button under the tray in edit mode of the horizontal window):
  the title bar becomes two dark strips at the ends (left: i and X at the bottom; right: gear, wrench and pencil
  at the top), the handle buttons stand in a column and the Speed / Size sliders stand upright with their icon
  on the knob (middle-click: back to the default). The buttons keep the horizontal window's arrangement.
  modprefs compactHorizontalWindow. Default layout in the horizontal window returns to the full form.

## 2.2-b6 (test build)
- Edit mode fixes: buttons created later (C R P) or brought back from the tray lay over the edit-mode layer, so they
  acted instead of being dragged (also in the tray). The layer now covers every button; buttons coming back from
  the tray go back under the menus.
- Drop onto buttons: one button that fits the old place swaps as before; otherwise the buttons in the way are
  pushed aside (horizontal window: to the right; vertical window: down), so the big Move XZ / Move Y boxes can go
  over filled columns too.
- The blue drop box no longer blinks.
- The tray keeps its own order: a button dropped on another goes before or after it (left / right half).
- Horizontal window: handle buttons moved to the tray leave a gap in the left column; the title bar or the sliders
  can be moved into it, and the handle buttons come back into it.
- Tray: snaps to the screen edges and docks to the sides of the main window or the tools menu (tops and ends
  level), and then moves with it. In edit mode it
  moves out of the way of the larger window. Close X a little further from the edge.
- Settings: dragged by their empty space; they open in their usual place again.

## 2.2-b5 (test build)
- **Edit layout** (left-click on the pencil; pencil again or Esc: done). Each window layout (vertical,
  horizontal) has its own arrangement (saved in window.ini since b8).
  - Three areas that stay where they are: large buttons, small buttons, and the sliders / title bar / handle
    buttons. Empty cells show dashed, with one extra row (vertical) or column (horizontal) to drop into. A row or
    column without any button is removed, so the window shrinks; a partly empty one keeps its gap.
  - Drag a button onto a cell: it takes that area's size. In the small area, dropped near the line between two
    cells it becomes double width (like Counter). Onto another button: the two swap places (if the other fits in
    the old place).
  - Move / rotate / scale boxes (and Orbit) keep their size and go only into the large area or the tray. Move to
    Camera, C R P, Reset XYZ, Anim, Tilt, FOV, Look / Walk and the small buttons can go into either area or the tray.
  - Vertical window: the title bar and sliders are fixed (dimmed, with a padlock); the handle buttons can be
    dragged to a slot under the sliders. Horizontal window: the title bar, the sliders and the handle buttons can
    be reordered up and down in the left column.
- **Hidden buttons tray:** hidden buttons go here (by default: Reset XYZ, and in the vertical window the handle
  buttons). It opens with edit mode; outside edit mode right-click on the pencil opens or closes it, and its
  buttons work as usual. Dragged by its empty space; remembers its place and whether it is open. **Default layout** (in the tray during edit mode) puts the current layout back.

## 2.2-b4 (test build)
- Vertical window: title "Move", centred; the pencil moved to the right side, next to i (gear, wrench | Move |
  pencil, i, X).
- Tools menu: tabs 1 px and their contents 2 px higher; the handle buttons and close X 3 px higher.
- C R P: a shorter, wider mouse icon.

## 2.2-b3 (test build)
- **C R P box** in Reset XYZ's place (Copy / Reset / Paste Transform, like HSUS's buttons): left-click copies the
  position, rotation and scale of the driving bone or node, or the first selected object; right-click pastes them
  onto everything selected, as far as each can take it (FK bones: rotation), one undo step; middle-click = Reset
  Transform. Reset XYZ is off the window for now; the hidden buttons tray (next build) brings it back.
- **Pencil** in the title bar (vertical: gear, wrench, pencil | title | i, X; horizontal: X, i | Move | pencil,
  wrench, gear). Edit layout itself comes in the next test build. The horizontal title is now "Move".
- **Small move / rotate / scale handle buttons**, the size of the title bar icons: under the sliders in the
  horizontal window, and in a new bottom row of the tools menu on both tabs, with a close X at its right end.
- **Tools menu:** the FK & IK tab is now **Kinematics**; Add to Timeline is a full-width teal button at its bottom;
  Reset Transform on the Copy/Paste tab moved up to make room for the bottom row.
- **Middle-click on a slider** resets it (speed and node size, every layout).

## 2.2-b2 (test build)
- **Add to Timeline** (tools menu, FK & IK tab, right of the IK checkboxes): adds Timeline tracks for everything
  selected in one go, as one undo step in Timeline: rotation for FK bones; position (and rotation for hands and feet)
  for IK nodes; position and rotation for characters and items (Shift+click: scale too). Bones that already have the
  track are skipped. Needs mucski's Timeline 2.1.0 or newer (its new AddInterpolable call); without Timeline the
  button only says so. Temporary place until the customizable window.
- English only in the test builds; the translations came with the release.

## 2.2-b1 (test build)
- **Move XZ / Move Y (grey world boxes), right-drag rotates:** right-drag on Move Y turns the selected characters /
  items like Rotate Y; right-drag on Move XZ like Rotate X, and Space+right-drag on Move XZ like Rotate Z. Left-drag
  still moves them. One undo step per drag.
- **Single-click to type a number** (settings): one click instead of a double-click on a box with a value opens the
  input box. New modprefs key singleClickToType (off by default).
- **Ctrl+click on Select Opposite = mirror opposite limb:** the limb of the driving bone is copied, mirrored, onto the
  other side of the character. A hand or finger bone: the hand with all its fingers (and the hand pattern of that
  side); a shoulder or arm bone: shoulder, upper arm, elbow and wrist; a leg bone: upper leg, knee, ankle / foot and
  toes. Each bone's own bend is mirrored, so a hand keeps its shape on a differently posed arm. One undo step. FK
  only (the FK part has to be on to see it).
- Button explanations, the info window and the translations (ja, ko, ru, zh-CN, zh-TW) cover all of the above.

## 2.1 (release)
Move Controller Extra 2.1 by EroGraphy: the test builds 2.1-b1 to 2.1-b3 below, released.
- **Horizontal window** (settings): the main window in two rows with the same boxes; the game's move / rotate /
  scale handle buttons sit under the sliders. Each layout keeps its own place on the screen.
- **What does this button do?** Left-click the i button, then any button: a pop-up explains it. Right-click on i
  opens the full info window, which can now be dragged anywhere (it opens in its usual place again next time).
- **Tools menu** (wrench) can be dragged and docks to any side of the window; a left-click and a right-click on the
  wrench each remember their own place (middle-click: back to the defaults).
- **Counter button** twice as wide, with a new icon. **Ctrl+click on Counter** mirrors the pose of the selected
  characters (HSPE's Swap Pose; needs HSPE).
- **Ctrl+click on Reset XYZ** = Reset Transform.
- **Copy/Paste tab:** Breasts is its own checkbox, apart from Dynamics.
- The settings are drawn over the tools menu; messages at the top of the screen show under their button.
- Translations (Japanese, Korean, Chinese Simplified and Traditional, Russian) for everything new.

## 2.1-b3 (test build)
- **Ctrl+click on Reset XYZ** = Reset Transform (position 0, rotation 0 and scale 1 for everything selected).
- **Horizontal window:** Orbit is back to the left of the grey Rotate X / Y / Z boxes.
- **Info window** (right-click on i): can be dragged anywhere (the wheel and the scroll bar still scroll it). It is not
  remembered: closed, with the main window hidden, or after a restart it opens in its usual place again.
- The hint shown while picking a button has a second line: right-click on i opens the full information window.
- Button explanations reworded; the Object and Global Position / Rotation checkboxes have their own explanations.
- **Translations** (ja, ko, ru, zh-CN, zh-TW) for everything new in 2.1 (AI translations).

## 2.1-b2 (test build)
- **Ctrl+click on Counter** mirrors the pose of the selected characters (left and right swapped): it runs HSPE's own
  Swap Pose, so the result and the undo step are HSPE's (one undo step per character). Needs HSPE.
- **Copy/Paste tab, Character:** **Breasts** is its own checkbox (HSPE's breast dynamics); **Dynamics** is now only
  the dynamic bones (hair, clothes). New modprefs key clipCharBreasts (on by default).
- **Horizontal window:** the settings open with their left edge at the gear (kept on the screen); the Orbit box is
  right of the grey Rotate X / Y / Z boxes.
- The settings are drawn over the tools menu (both layouts).

## 2.1-b1 (test build)
- **Counter button** (counterrotate / countermove): twice as wide, filling the space between Paste Camera and
  Select Opposite, with a new icon (an apple between two arrows).
- **What does this button do?** Left-click the i button, then click any button of the window, the settings or the
  tools menu: a pop-up explains it and the button does nothing else. While you pick, the buttons have a blue
  outline, the one under the mouse is filled, a question mark follows the mouse and the i button is lit. Esc,
  Enter, or a click on anything else cancels. The pop-up stays until the next click, Esc or Enter.
  Right-click on the i button opens the info window.
- **Horizontal window** (settings): the main window in two rows, with the same boxes. X and i are at the left end
  of the title bar, the wrench and the gear at its right end; the sliders are below it, and under them the game's
  move / rotate / scale handle buttons (also still on the FK & IK tab). The horizontal and the vertical window each
  keep their own place on the screen. On a screen too narrow for it the window is made just small enough.
- **Tools menu** (wrench): can be dragged by its empty space, in both layouts. Close to the main window it docks, on
  any side, and then moves along with it; elsewhere it stays where you put it. Horizontal window: left-click opens
  it over the right end of the window, right-click under it (vertical window: left / right, as before). Each click
  remembers its own place, separately for the two layouts, also after a restart of the game. Middle-click on the
  wrench: back to the default places. Without room on its side a docked menu goes to another side, as before.
- Pop-up messages at the top of the screen appear under their button instead of off the screen.
- New settings in modprefs.ini: horizontalWindow, windowLeftHorizontal / windowTopHorizontal, toolsPlaceLeftClick /
  toolsPlaceRightClick (and ...Horizontal).

## 2.0 (release)
Move Controller Extra 2.0 by EroGraphy: the test builds 2.0-b1 to 2.0-b34 below, released.
- Translations (Japanese, Korean, Chinese Simplified and Traditional, Russian) for every label of 2.0: the
  buttons, pop-up messages, settings, the Copy/Paste and FK & IK tabs, and the info window.
- Translation files: labels that contain " = " themselves (long info window texts) are now read correctly.
- Translations no longer clash with the game's English patch (UnityEngine.UI.Translation): it used to turn
  some translated labels back into English and shrink them (FK & IK tab: 右手 -> "Right hand", 髪 -> "Hair", ...).
  Move Controller's own texts now opt out of it; the game's other texts are translated as before.
- The translation template (en.txt) lists the labels by where they are shown; labels no longer used are gone.
- Info window: Character line tidied (State = the outfit worn, clothes, ...).
- Copy/Paste tab: right-click on a filled clipboard slot picks it and pastes it at once on what is selected (as
  its group's Paste button: the checked parts, one undo step). With nothing to paste on, a pop-up says so.
- Turned-round axes (reverseDragAxes default list) from the user's bone sheet: right-side bones turn round on
  Y and Z only. New: legs, ankles and toes, buttocks and buttocks (open); fingers and breasts were XYZ, mouth
  corner Z; left thumbs no longer turn round on X. Male bones now turn the same way as the female ones
  (shoulders, thumbs), so male finger spread works like the female one. Counter opposite: female buttocks Y and Z.
  If modprefs.ini has an own reverseDragAxes list (not "default"), it is kept as it is.
- Middle-click on the grey Move XZ, Move Y and Rotate X / Y / Z boxes (released inside the box) resets the
  selected characters / items on the world's axes: Move XZ = world X and Z to 0, Move Y = world Y to 0,
  Rotate = that angle of the world rotation to 0. One undo step.
- Unused code left over from earlier builds removed (no change in use).
- New readme, credits and license (MIT, Copyright (c) 2026 EroGraphy).
- ExtraMoveAxis Plus / Pro may stay installed: Move Controller Extra does most of what they do, but
  ExtraMoveAxis Pro still has some features of its own.

## 2.0-b34 (test build)
- Copy/Paste tab: the group letters (B, C, O, G) stay bold in a lighter grey, so they look like the group titles.

## 2.0-b33 (test build)
- Settings (gear): **Legacy controls style** is now the first option.

## 2.0-b32 (test build)
- **Window scale setting removed**: the window's size follows the game's UI scale (NeoUIManager) only. It still
  keeps its place on the screen when the UI is rescaled.
- **Copy/Paste tab:** each group shows its clipboard letter at its top left (B Bones, C Character, O Object,
  G Global), in the same style as the slots, so the slot letters (always English) can be read in any language.
- The information window is as wide as the main window.

## 2.0-b31 (test build)
- **Window position:** kept as where the window's top-left corner is on the screen (modprefs windowLeft /
  windowTop), and the window goes back there whenever its size on the screen changes: when NeoUIManager (or
  another mod) rescales the UI, also while the game is still starting, and when the screen size changes. It is
  then kept fully on the screen instead of being sent back to its default place. The first time, the place
  saved by older builds is taken over.
- **Window scale** in the settings (gear): click the number and type 50 to 200 %; middle-click sets 100 %. It is
  on top of the game's UI scale (NeoUIManager's slider still resizes the window too).

## 2.0-b30 (test build)
- **Animation Retarget:** pasting a pose onto several characters of the other sex puts them all into **one**
  Retarget group. A later paste or Undo on one of them takes only that character out of the group (an empty
  group is stopped).
- **Window position** is now also kept in UserData\modprefs.ini ([MoveController] windowX / windowY), which both
  the Unity 5 game and StudioNeoModern (Unity 6) keep, and it is saved the moment you let go of the window. Before,
  it reached the disk only when another setting was saved, so closing the game after moving the window lost it.
  The off-screen check now runs a few frames after the window opens (the canvas may not have its final size at
  the very start under Unity 6) and writes a log line if it ever moves the window back.

## 2.0-b29 (test build)
- **Wrench:** left-click opens the tools menu on the **left** of the window, right-click on the **right** (again
  on the same side closes it; with no room on that side it opens on the other one).
- Speed and Size sliders 2 units higher; Reset Transform centred between Global Alignment and the bottom edge.
- **Character Pose onto the other sex** (like VNGE): IK handles as they are, FK rotations matched by bone name
  (cf_… = cm_…; bones only one sex has are skipped), FK / IK / DragDoll switches and groups, expression, hand
  patterns the target has, eye / neck look. The animation can't be loaded across sexes; with **Animation
  Retarget** (Tanko) installed and the copied character still in the scene, the pasted character follows the
  copied character's animation through a Retarget group (shown in its window, Ctrl+F7, where it can be stopped).
  A later Pose paste onto that character, or Undo, stops the group Move Controller started.
- **Animation Ref.** (FK & IK tab) on a character that follows another one through Animation Retarget copies the
  pose it shows, like the game's button (it used to copy the character's own animation).

## 2.0-b28 (test build)
- **Character, State:** now also sets the outfit the copied character wears (before the clothes states, which
  belong to it), and each clothes part / accessory is set on its own, so one that fails doesn't stop the rest.
  Every State paste writes a line to the output log ("State pasted: … -> …") to help if something still doesn't
  come over.
- **"HSPE stuff" is now "Dynamics".**
- **New Blendshapes box** (Character): HSPE's blend shape edits (face, body, clothes). Meshes are found by their
  place under the character, so the same clothes on another character match. In HS1 each clothes state (on,
  half off) is its own mesh, and HSPE keeps edits per mesh, so edits made on any state come over, also on a state
  that isn't showing on the other character. Like Dynamics, a paste replaces the other character's blend shape
  edits; Undo puts them back. Greyed out without HSPE.
- The Copy/Paste tab's groups, slots and Reset Transform sit a little closer to make room; the window size is
  unchanged.
- Copy always takes everything; Paste sets only the checked parts (as before).

## 2.0-b27 (test build)
- **Copy/Paste tab:** Character and Object buttons are now just **Copy** and **Paste**.
- **Character:** "Position / Rotation" is now **Position** (still position and rotation), and a new **HSPE stuff**
  box beside it copies HSPE's dynamic bones (hair, clothes) and breast dynamics. It uses HSPE's own scene-save
  data, so bones are found by their place under the character: the same hair or clothes on another character
  match, others are skipped. Pasting replaces the other character's HSPE dynamic bone / breast edits (edits the
  copied character didn't have are reset). Undo puts them back. Greyed out without HSPE.

## 2.0-b26 (test build)
- **FK & IK tab:**
  - Hand patterns: click the number to type one (Enter applies, Esc cancels). With the FK hand off, the pattern
    shows at once while you step or type, like the game's hand pattern chooser (and the number follows changes
    made in the game's panel); with the FK hand on, the arrow puts the pattern into the FK hand as before.
  - The titles on the dark bars use the input boxes' light text colour; "on" and "nodes" are darker.
  - The empty space beside the check boxes drags the window (the check boxes are only as wide as their labels;
    also on the Copy/Paste tab).
- **Right-click on the gear** opens the settings under the window (again: closes them).
- **Right-click on the info button** works like a left-click.

## 2.0-b25 (test build)
- **Tools menu tabs:** Copy/Paste and **FK & IK** (the menu remembers the open tab).
- **FK & IK tab** (works on all selected characters; the boxes show the first one):
  - **FK** bar switches FK on / off. **Animation Ref.** puts the animation's pose into FK (the game's FK
    "Anime" button); **IK Mirror** moves the IK handles onto the pose on screen (the game's "reflect IK").
  - FK parts Hair, Neck, Chest, Body, Right hand, Left hand, Skirt: left box = part on / off, right box = its
    nodes shown / hidden. Hands: **< >** pick a hand pattern, the **arrow** puts that pattern's finger pose into
    the FK hand (the FK hand switches on; the game's hand pattern stays as it was).
  - **IK** bar switches IK on / off. **Animation Ref.** moves the IK handles onto the animation's pose; **FK
    Mirror** puts the pose on screen into FK (the game's "reflect FK"). Parts: Collective (all), Body, hands, feet.
  - **FK & IK** bar: FK and IK on at the same time (the game normally turns one off when the other goes on).
    Off: FK goes off, IK stays. Test build: whether IK then works on top of FK depends on the order the game
    updates them.
  - **DragDoll** bar switches DragDoll on / off.
  - The game's **move / rotate / scale handle** buttons at the bottom; the one in use is lit.
  - Animation Ref., the mirrors and the hand patterns are one undo step each.

## 2.0-b24 (test build)
- **Clipboard slots:** clicking a slot picks it again (the slots and the "All" buttons were left greyed out). The
  picked slot has a yellow rounded outline.
- **Right-click on the wrench** opens the tools menu on the left of the window (right-click again closes it;
  a left-click opens it where it was before).
- **Character, Pose:** FK parts (hair, neck, chest, body, hands, skirt) come out as they were on the copied
  character (b23 switched the wrong parts on and off). **DragDoll:** a character with DragDoll on is copied as
  seen on screen; pasting switches DragDoll on or off on the other character to match (Undo puts DragDoll back
  as it was).
- **Reset Transform** works like HSUS's: everything selected (objects, FK bones, IK nodes, the gaze point) goes to
  position 0, rotation 0, scale 1, where it has them (FK bones: rotation only). One undo step.

## 2.0-b23 (test build)
- **Copy/Paste tab (tools menu):**
  - **Six clipboard slots.** Click a slot to pick it (yellow frame); the copy buttons write into the picked slot
    and the paste buttons read from it. The letter shows what a slot holds: B = bones / IK nodes, C = character,
    O = object, G = global. Middle-click empties a slot. The slots last until the game closes.
  - **Bones:** Copy / Paste Selection now use the picked slot.
  - **Character:** Copy Checked takes everything from the selected character; Paste Checked sets only the
    checked parts on every selected character. Pose = animation (and where it was), FK / IK (on / off, groups,
    every bone and node), hands, expression, eye and neck look, gaze point, animation speed / pattern /
    options / loop. State = clothes, accessories, eyes, mouth, blink, lip sync, tears, blush, skin shine,
    nipples, fluids. Position / Rotation = where the character stands. FK is pasted only between characters of
    the same sex (their bone lists differ).
  - **Object:** position, rotation and scale of the first selected object, pasted on all selected.
  - **Global Alignment:** Copy Global takes the world position and rotation of the driving FK bone, the first IK
    node, the gaze point or the first selected object. Paste Global puts the selected bones, nodes or objects
    there, whatever they are parented to (FK bones: rotation only).
  - **Reset Transform** (yellow): the selected objects go back to position 0, rotation 0, scale 1.
  - "All" in a group's title checks the whole group (or unchecks it when everything is checked). The check boxes
    are remembered.
  - Every paste and the reset are one undo step.

## 2.0-b22 (test build)
- **Driving node ring in Unity 6 (StudioNeoModern):** the ring hid itself because StudioNeoModern leaves the
  game's "show axis" setting off while it still draws the nodes. The ring now hides for the axis button only
  when the nodes really are not drawn (the node camera is off and the scene camera doesn't draw them either).
  Unity 5 works as before.

## 2.0-b21 (test build)
- **Thumbs, Counter opposite on:** X turns the other way (both thumbs, so a thumb pair still moves together).
- **Finger spread:** the Z box turns the other way while spreading; on X the other hand follows the Counter
  opposite table again (Y and Z keep the b20 fix), so both hands curl the same way.
- **Pop-up messages** for Select Opposite ("Opposite side selected"), Add Opposite ("Opposite side added") and
  Ctrl+click Add Opposite ("Opposite side removed").
- **Driving node ring (Unity 6):** when the ring stays hidden although there is a driving node, the output log
  now says why, once per reason (camera, node visibility, position, canvas).

## 2.0-b20 (test build)
- **Thumbs:** Y turns the other way on both hands (Counter opposite on or off); X and Z unchanged. This is in the
  built-in reverseDragAxes table; a modprefs line that says "default" picks it up by itself.
- **Finger spread:** works on FK X too. With fingers of both hands selected, the other hand now spreads (or
  closes) the same way as the first; while spreading it skips the Counter opposite table, which lists every
  finger as turning the other way.
- **Driving node ring (Unity 6 / StudioNeoModern):** placed with Studio's own scene camera instead of
  Camera.main, and from LateUpdate when the canvas callback does not run. The first time it shows, the output log
  says so (Unity version, camera, hook); an error in it is now logged once instead of hidden.

## 2.0-b19 (test build)
- **Finger spread:** with Counter opposite on and two or more fingers of one hand selected (any joints; the
  base joints are the usual choice), FK Y and FK Z spread the fingers apart or close them. Each finger turns by
  an even share from -1 (thumb side) to +1 (little finger side): 2 fingers +-1; 3 fingers -1, 0, +1; 4 fingers
  -1, -1/3, +1/3, +1; 5 fingers -1, -1/2, 0, +1/2, +1 (the middle finger stays). Several joints of one finger turn
  together. Fingers of the other hand that are selected too follow their partners, as Counter opposite always
  does. The directions follow the reverse-drag table (bone sheet). FK X and Free Rotate are unchanged.
- **Value lines:** move, rotate and scale values show the second and third decimal only when needed ("1.5",
  "1.25", "1.125"). The Anim speed now shows up to three decimals the same way.

## 2.0-b18 (test build)
- **Anim box:**
  - Left-drag plays the animation back and forth, as before.
  - **Right-drag** changes the animation speed of the selected characters (they all get the same speed, as with
    the game's speed slider), from 0 to 3 (or up to a faster speed already set, e.g. typed with HSUS). It follows
    the speed slider and Ctrl / Shift. One undo step per drag (the game's own speed undo).
  - **Middle-click** restarts the animation (the game's Restart).
  - The value line shows the speed (e.g. "0.9"); **double-click** to type one (0 or more).
  - New clapperboard icon (Resources\Icons\anim.png, drawn by tools\make_icons.py).

## 2.0-b17 (test build)
- **Settings: "Move crosshair on look around or walk"** (off by default; modprefs `moveCrosshairOnLookWalk`).
  On: the crosshair (the focus point the camera turns around) comes along with the camera. Looking around keeps
  it straight ahead of the camera, as far away as it was; walking and flying move camera and crosshair together.
  The camera then always faces the crosshair, so orbiting turns around what is in front of you and F works as in
  the game. Off: as before, the crosshair stays where it is and F / middle-click on Look / Walk turn the camera
  back to it.

## 2.0-b16 (test build)
- **F key after Look / Walk:** F now does what middle-click on Look / Walk does: the focus point goes to the
  selected object as usual, and the camera turns, where it stands, to face it (with nothing selected it turns
  to the focus point where it is). While the camera looks straight at its focus point (Look / Walk not used,
  or after a middle-click), F works exactly as before. b15's fix hooked the game's own shortcut keys, which
  HSStudioNEOAddon replaces, so it never ran; b16 watches the F key itself.

## 2.0-b15 (test build)
- **Look / Walk:** Alt+right-drag now flies where the camera looks (mouse up / down = forward / back along the
  view, left / right = sideways along the camera's own right). It used to move the camera up and down, which
  the game's middle-drag already does.
- **F key** (focus on the selected object) centres the object again after Look / Walk: the camera is put
  straight in front of the new focus point, as far away as it was.
- **Tilt:** drag direction reversed.
- **Yellow driving-node ring** hides with its node: when FK / IK is turned off for that part, or the game's
  axis button hides the nodes.
- **DragDoll wrist and ankle spheres:** with DragDoll on, the coloured Rotate row (FK X / Y / Z, Free Rotate)
  and Reset XYZ turn the FK bone behind the selected wrist or ankle sphere, as the game's rotate controls do.
  Right-drag keeps the fingers / toes pointing the same way; Counter opposite works with the other side's
  sphere. The value line shows that bone's rotation. The output log says which bone each sphere turns.

## 2.0-b14 (test build)
- **Camera boxes** (row 3) work now. Ctrl / Shift slow down / speed up as on the other boxes. The game keeps
  no undo for the camera, so these have none either (Copy / Paste Camera keeps a view).
  - **Tilt:** drag left / right rolls the camera; the picture turns the way the mouse goes. Middle-click:
    level again. The value line shows the tilt in degrees; double-click to type one.
  - **FOV:** drag right widens the view, left narrows it (1 up to the game's own limit). Middle-click: the
    game's default view angle. Double-click to type a value.
  - **Look / Walk:** left-drag looks around from where the camera stands. Right-drag walks: mouse up / down =
    forward / back on the level, left / right = sideways, at the speed slider's rate; with Alt, up / down
    moves the camera higher / lower. The focus point (the crosshair the camera turns around) stays where it
    is, so the camera can look past it; if it would end up behind the camera, it comes along in front of
    it. **Middle-click** turns the camera, where it stands, to face its focus point again.
- Info window: lines for the camera boxes.

## 2.0-b13 (test build)
- **Icons** (Resources\Icons, drawn by tools\make_icons.py and built into the DLL): wrench (bigger head,
  fatter handle), speed and size slider icons, slider reset buttons, Copy / Paste Camera, Counter opposite,
  Select / Add Opposite, camera tilt, FOV, Look / Walk (fills its box). Icons now take the window's text colour
  and grey out with their button like the text does.
- **Scale X / Y / Z:** bigger corner arrows.
- **Window:** the background and title bar end 2.1 px right of the boxes, as on the left (they stuck out 1.8 px
  further); the boxes stay put and the title stays centred on the title bar.
- The move / rotate / scale handle icons for the FK & IK tab are made too (not shown yet).

## 2.0-b12 (test build)
- Esc in an input box no longer opens the game's "Exit game?" dialog: the game's shortcuts stay blocked until
  the key is let go, and the dialog is held back right after an input box closes.

## 2.0-b11 (test build)
- **Input boxes:** Enter applies, Esc cancels and Tab switches the Move XZ lines (the input field used to
  swallow those keys). Every input box now has the same roomy lines and text as Move XZ, and is drawn over the
  boxes beside it.
- **Value lines:** rotations show three decimals like positions and scales. A number too wide for its box
  drops to two, then one decimal (only on screen; the input box shows three). Value lines keep one text size.
- **Move Y:** its value sits on the same line as Move XZ's X and Z; the down arrow moved up.
- **Layout:** the Scale row moved below the coloured Move and Rotate rows.

## 2.0-b10 (test build)
- **Value lines** under the boxes (Arial Narrow; if it isn't installed, the window's font, squeezed):
  - Move XZ (X left, Z right) and Move Y: the first selected object's position in the scene.
  - Rotate X / Y / Z (grey): its rotation in the scene.
  - Coloured Rotate row: the driving bone's rotation (or the first rotatable IK node, or the object's own).
  - Coloured Move row: the first IK node's position, the object's position in its parent, or the gaze point.
  - Scale X / Y / Z / XYZ: the object's scale (XYZ shows ~ and the average when the three differ).
- **Double-click a box with a value** to type one. Enter or a click outside applies it, Esc cancels, Tab
  switches between the X and Z lines of Move XZ. The value goes to every selected bone, node or object, as
  one undo step. A typed scale also scales the objects parented to them, like a scale reset does.
- **Gaze point:** when a character's gaze point is selected, the coloured Move row moves it on the world's
  axes (X / Y / Z boxes) or along the ground as seen from the camera (Move XZ box); the Rotate and Scale rows
  are greyed.

## 2.0-b9 (test build)
- **Orbit, Crosshair:** X and Z now follow the camera and stay level with the ground (Y is still straight up).
  X runs along the camera's right, so the objects come closer and go further as they orbit; Z runs along the
  camera's view, so they draw a circle on screen. The axes are taken when the drag starts.

## 2.0-b8 (test build)
- **Orbit**
  - **Middle-click Orbit** pins / releases the pivot too (same as Ctrl+click).
  - **Right-double-click Orbit** opens the menu too.
  - New menu layout: Local / Global, **Crosshair**, a line, X / Y / Z, then a tick and an X. Crosshair: all
    selected objects orbit around the camera's focus point (the crosshair), on the world's X / Y / Z; one
    selected object is enough.
  - The tick, Enter or a click outside the menu takes the choice over; the X or Esc drops it.
- **Driving node**
  - A click on another selected node's sphere (or near it) makes it the driving node; the selection stays.
  - The yellow ring no longer trails behind when the camera moves, is thinner, and is sized in the scene
    (three quarters of NodesConstraints' circle), so it grows and shrinks with the zoom and stays inside the
    green ring.

## 2.0-b7 (test build)
- **Orbit** works: the selected characters / items travel around a pivot. Left-drag: they turn as they
  travel (one rigid group); right-drag: they keep facing the same way.
  - Pivot: **Ctrl+click Orbit** pins the selected bone (the driving one), item node, IK node or object as the
    pivot; its name shows in the box. Ctrl+click again releases it. Without a pin, the first selected object
    is the pivot and stays where it is.
  - **Double-click Orbit**: axis menu, X / Y / Z and Local (the pivot's own axes) or Global (the world's).
    Remembered. A click outside closes it.
- **Driving node marker:** with two or more bones (or IK nodes) selected, a yellow ring marks the driving node
  (the one the game's rings turn). A plain click near another selected node's centre makes it the driving node.

## 2.0-b6 (test build)
- Middle-click on the Scale row also resets the objects parented to the selected ones, by the same ratio
  (their own size relative to the parent is kept). Alt+middle-click resets only the selected objects.

## 2.0-b5 (test build)
- Undo / redo of a scale drag (and middle-click scale reset) puts the sizes on screen right away, also on
  objects that are not selected (they used to look too big until clicked).
- The scale log line also shows how many workspace children the selected objects have.

## 2.0-b4 (test build)
- Scale row, left-drag: parented objects are now also found through the 3D hierarchy (not only the
  workspace tree), and their new size is applied at once. The log shows what was found:
  `[MoveController] scale with parented objects: ...`.

## 2.0-b3 (test build)
- Scaling and moving whole objects on the coloured rows: half the b2 speed.
- **Left-drag on the Scale row also scales the objects parented to the selected ones** (items on a
  character's bones, ...); right-drag scales only the selected objects, as before.
- Bottom row: the small buttons are a sixth of the window's box grid wide and as tall, so their gaps match the
  boxes'; Counter opposite stays in the middle.

## 2.0-b2 (test build)
- **Coloured rows on whole characters and items** (when no node is selected), along their own axes:
  Move X / Y / Z and Move XZ (their own ground plane), Rotate X / Y / Z, and the **Scale row** (Scale X / Y / Z,
  Scale XYZ = all together; drag right = bigger). Middle-click resets that axis (scale to 1). One undo step each.
- **Boxes that have nothing to work on are greyed**, now also Move XZ, Move Y, Move to Camera and the gray
  Rotate X / Y / Z when nothing is selected.

## 2.0-b1 (test build)
- **New window layout:** 4 x 7 boxes. Rows from the top: Move to Camera / Reset XYZ / Move XZ / Move Y,
  Orbit and global Rotate X Y Z, Anim and the camera boxes, Scale, Move (local axes), Rotate (local axes).
  Orbit, the camera boxes and the Scale row are greyed in this build; they work from later test builds.
- **Bottom row:** Copy Camera, Paste Camera, Counter opposite switch (was a checkbox), Select Opposite,
  Add Opposite. The speed and node size sliders moved from the settings to the bottom of the window.
- **Tools menu** (wrench in the title bar): Copy / Paste Selection and the bone counter for now.
- **Pop-up messages:** "Camera copied", "Counterrotate/Countermove ON" / "OFF".
- **The window opens again** if it was open when the game was closed, and sticks to the screen edges.
- **Global Rotate X / Y / Z** turn around the world axes, also for objects parented to a bone. Right-drag on
  any of them turns all selected objects around the first one (was Rotate Y only).
- **Ctrl+click Add Opposite** takes the opposite side out of the selection.
- **IK nodes** move at half the previous speed (`ikMoveSpeed` still multiplies it).
- **Node size slider** sets the FK sphere size of every character and item, moves the game's FK size slider
  along (and follows it), and is remembered.
- Optional icons: PNG files in `Resources\Icons` (see `ICONS.txt`) replace the text labels of the small buttons.

# Move Controller 1.4.2-hs1.9 (HS1 fix build)

Changes compared with the original Move Controller 1.4.2.

## Posing
- **FK X / Y / Z boxes:** left-drag turns the bone around that axis; right-drag does the same while the child
  bones keep their direction (the fingers turn back only part way, see `handFingersKeepDirection`).
- **Free Rotate:** free turn with the camera's axes; Alt+drag rolls. Also turns whole characters and items
  when no node is selected.
- **The same drag closes or opens both arms:** right-side bones are turned round where needed.
- **IK row:** move IK nodes along X / Y / Z or on the ground / screen plane; rotatable IK nodes use the FK row.
- **Parts of items** can be moved through HSPE (saved with the scene by HSPE).
- **Joint hinge and rotation limits** for knees, elbows, thumb tips and finger joints (also on the game's rings).
- **Speed keys:** Ctrl = slower, Shift = faster. Middle-click inside a box resets that axis.
- **One undo step** for every drag or reset.

## Many bones at once
- Shift+click FK or IK nodes in the scene to add them to the selection or take them out.
- Scroll over the window to move every selected bone along its chain; Shift+scroll grows the chains;
  Alt+scroll shrinks each to one bone. Each wrist is followed by its own fingers.
- **Counter opposite:** with both bones of a pair selected, the second one counterrotates (FK) or
  countermoves (IK). Space+drag turns it on or off for one drag. Which axes go the opposite way is set per
  bone (`counterOppositeAxes`).
- **Select / Add Opposite** and **Copy / Paste Selection** (works across characters, female and male).

## Window
- Closed at game start, opens with M or the toolbar button, remembers its position, about 35% see-through.
- Settings flyout (gear): Joint hinge, Joint rotation limits, Legacy controls style, Size and Speed sliders
  with reset buttons.
- Info window (i): keys and mouse buttons, and the version.
- Counter of selected bones; drag the window by the counter or the background.
- Translations: Japanese, Korean, Chinese (Simplified and Traditional), Russian.

## Compatibility
- Works with DragDoll (no jump-back after moving IK spheres) and HSPE.
- Replaces ExtraMoveAxis Plus / Pro.
- Runs in the Unity 6 port (StudioNEOModern).

## Known notes
- A second game folder (such as the Unity 6 port) has its own `UserData\modprefs.ini`; set `language`
  there too.
