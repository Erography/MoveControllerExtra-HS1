Move Controller Extra 2.1  by EroGraphy
=======================================

A posing window for Honey Select StudioNEO. It moves, turns and scales the selected FK bones, IK nodes,
characters and items with drag boxes, works on many bones at once, and adds camera controls, copy and paste of
poses and characters, and an FK & IK panel. It continues Move Controller (1.4.2, and the HS1 fix builds
1.4.2-hs1.x). The DLL keeps its old name, MoveController.dll, and the settings of older builds carry over.

Words used here
  countermove / counterrotate     the second bone (or IK node) of a left/right pair moves with the first one,
                                  mirrored (the Counter switch)
  children keep their direction   the bones below the turned bone are turned back, so they keep pointing
                                  the same way (right-drag on the FK boxes)
  driving node                    with several bones selected, the one the others follow (yellow ring)
  crosshair                       the camera's focus point, the point the game's camera turns around

REQUIREMENTS
------------
- Honey Select with StudioNEO and IPA (the usual HS plugin loader), 0Harmony.dll in Plugins.
  Also works in the Unity 6 port (HoneySelect StudioNEOModern).
- Optional, used when installed:
    HSPE                 moving parts of items; Dynamics, Breasts and Blendshapes on the Copy/Paste tab;
                         Ctrl+click on Counter (mirror the pose)
    DragDoll             the window works with DragDoll's posing; DragDoll on / off on the FK & IK tab
    Animation Retarget   (Tanko) a pose pasted onto the other sex follows the copied character's animation
    NeoUIManager         the window follows its UI scale

INSTALL
-------
1. Back up Plugins\MoveController.dll if you have an older Move Controller (this one replaces it).
2. Optional: remove ExtraMoveAxis Plus / Pro. Move Controller Extra does most of what they do, but
   ExtraMoveAxis Pro still has some features of its own, so keep it if you use them.
3. Copy the Plugins folder from this zip into your game folder (the folder with StudioNEO_64.exe).
   You get Plugins\MoveController.dll and Plugins\PluginTranslation\MoveController\*.txt.
4. Start StudioNEO and press M (or the toolbar button).

UNINSTALL: delete Plugins\MoveController.dll and Plugins\PluginTranslation\MoveController.
The [MoveController] section in UserData\modprefs.ini can be deleted too.

THE WINDOW
----------
Opens with the toolbar button or the M key. It opens again at game start if it was open when the game was
closed, and keeps its place on the screen (also when NeoUIManager changes the UI scale).
Title bar: wrench = tools menu, gear = settings, i = explanations and the info window (see below), X = close.
Drag the window by its background or the title bar.

  [Move to Cam ] [      Move XZ       ] [Move Y ]
  [Reset XYZ   ] [                    ] [       ]
  [Orbit       ] [Rotate X] [Rotate Y] [Rotate Z]     grey: the world's axes
  [Anim        ] [Tilt    ] [FOV     ] [Look/Walk]    animation and camera
  [Move XZ     ] [X       ] [Y       ] [Z       ]     coloured Move row (own axes)
  [Free Rotate ] [FK X    ] [FK Y    ] [FK Z    ]     coloured Rotate row (own axes)
  [Scale XYZ   ] [Scale X ] [Scale Y ] [Scale Z ]
  [Copy Cam] [Paste Cam] [   Counter   ] [Select Opp.] [Add Opp.]
  Speed slider, Size slider (the arrow on the right puts a slider back to its default)

Boxes that have nothing to work on are greyed. Most boxes show a value line (position, rotation, scale,
animation speed, camera tilt, view angle) of the first selected bone, node or object.
Double-click a box with a value to type one: Enter or a click outside applies it to everything selected,
Esc cancels, Tab goes to the next line. One undo step.

Horizontal window (settings): the same boxes in two rows. The title bar is on the top left (X, i, wrench,
gear), the sliders under it and the game's move / rotate / scale handle buttons under the sliders. Each layout
keeps its own place on the screen.

i BUTTON
--------
Left-click on i, then on any button or box of the window, the tools menu or the settings: a pop-up explains
it. Esc, Enter or a click elsewhere cancels.
Right-click on i: the info window (keys and mouse buttons, and the version). It can be dragged anywhere; after
closing it (or the game) it opens in its usual place again.

SPEED KEYS (all drag boxes)
---------------------------
Ctrl+drag = slower (x0.5), Shift+drag = faster (x1.5). The values can be changed in modprefs.ini.
The Speed slider sets the drag speed of all boxes.

MOVE / RESET / GREY ROTATE (characters and items)
-------------------------------------------------
Move XZ          drag = move on the ground plane; Alt+drag = move in the screen plane
Move Y           drag = up / down
Move to Camera   moves the selected ones to the camera's focus point (the crosshair)
Reset XYZ        FK node selected: its rotation to 0 (Shift+click: the child bones keep their direction;
                 on the hips the spine and legs stay where they are). On a part of an item its position goes
                 back too. Rotatable IK node: its rotation to 0. No node selected: the rotation of the selected
                 characters / items to 0.
                 Ctrl+click: Reset Transform (see the tools menu).
Rotate X / Y / Z (grey)   turn around the world's axes (also objects parented to a bone).
                 Right-drag: all selected turn around the first one.
Middle-click     (released inside the box) Move XZ = world X and Z back to 0, Move Y = world Y back to 0 (the
                 floor), Rotate X / Y / Z = that angle of the world rotation back to 0. One undo step.

ORBIT
-----
Left-drag: the selected characters / items travel around a pivot and turn as they go (one rigid group).
Right-drag: they travel around it but keep facing the same way.
Pivot: Ctrl+click or middle-click Orbit pins the selected bone (the driving one), node or object as the pivot;
its name shows in the box. Again: releases it. Without a pin the first selected object is the pivot.
Double-click (left or right) opens the axis menu: Local (the pivot's axes) or Global (the world's), Crosshair
(around the camera's focus point; X and Z follow the camera and stay level with the ground), and X / Y / Z.
The tick, Enter or a click outside takes the choice; the X or Esc drops it. Remembered.

ANIM AND CAMERA ROW
-------------------
Anim        left-drag = play the animation back and forth; right-drag = animation speed of all selected
            characters (0 to 3); middle-click = restart the animation; double-click = type a speed
Tilt        drag = roll the camera; middle-click = level again
FOV         drag right = wider view, left = narrower; middle-click = the game's default view angle
Look / Walk left-drag = look around from where the camera stands; right-drag = walk (up / down = forward /
            back, left / right = sideways); Alt+right-drag = fly where the camera looks.
            Middle-click (or F) turns the camera, where it stands, to face its focus point again.
            The focus point stays where it is, unless "Move crosshair on look around or walk" is on.
Copy Cam / Paste Cam   keep a camera view and go back to it. The game keeps no undo for the camera.

COLOURED ROTATE ROW (FK node selected, or an IK node that can be rotated)
------------------------------------------------------------------------
FK X / Y / Z    left-drag   turn around that axis
                right-drag  same, the children keep their direction
Free Rotate     left-drag   free turn with the camera's axes (children turn along)
                right-drag  same, the children keep their direction
                Alt+drag    roll around the camera's view direction (left / right as above)
IK nodes have no children: left and right drag do the same.
The same drag closes (or opens) the joints of both arms: right-side bones are turned round where needed
(reverseDragAxes, not in the legacy style).
Middle-click    release inside the box = reset that axis (Free Rotate: all axes) to 0.
                Move away before releasing to cancel. Shift+middle = reset with the children keeping their
                direction.
No node selected: the row turns the selected characters / items around their own axes.
DragDoll on: a selected wrist or ankle sphere turns the FK bone behind it.

COLOURED MOVE ROW (IK node, a part of an item, or the gaze point)
----------------------------------------------------------------
X / Y / Z       drag = move along that axis (IK node: its X/Y/Z values; item part: the part's own axes)
Move XZ         left-drag = move on the ground plane; right-drag or Alt+drag = move in the screen plane
Middle-click    item parts only: release inside the box = put that axis back where the part was.
No node selected: the row moves the selected characters / items along their own axes.
Gaze point selected: the row moves it on the world's axes.
Item parts are moved through HSPE: the move is saved with the scene by HSPE and can be changed or reset in
HSPE's Bones page too. Without HSPE the move row stays off for item parts.

SCALE ROW
---------
Scale X / Y / Z, Scale XYZ (all together): drag right = bigger.
Left-drag: the objects parented to the selected ones scale along; right-drag: only the selected ones.
Middle-click: scale back to 1 (the parented objects keep their own size relative to the parent);
Alt+middle-click: resets only the selected objects.

COUNTER (counterrotate / countermove)
-------------------------------------
The Counter button at the bottom turns it on or off (a pop-up says which). Select both bones of a pair (for
example both thighs). The bone you selected first moves as usual, and the second one counterrotates: on the FK
X/Y/Z boxes it turns the opposite way on the axes listed in counterOppositeAxes and the same way on the others.
Free Rotate: the second bone's turn is the mirror image across the character's centre.
IK moves (countermove): the second node moves the opposite way on the axes in counterIkMoveAxes.
Space+drag uses the opposite of the switch for that drag.
Finger spread: with Counter on and two or more fingers of one hand selected, FK X / Y / Z spread the fingers
apart or close them (thumb and little finger turn opposite ways, the fingers between them less; selected
fingers of the other hand do the same).
Ctrl+click on Counter: mirrors the pose of the selected characters (left and right swapped, like HSPE's Swap
Pose; needs HSPE). One undo step in HSPE.

SELECT OPP. / ADD OPP.
----------------------
Select Opp.     each selected bone (or IK node) is swapped for its left/right partner; centre bones stay.
Add Opp.        the partners are added (1 hand selected -> both hands). Ctrl+click: takes them out.

SELECTING NODES (window open)
-----------------------------
Shift+click an FK node or an IK node in the scene: add it to the selection, or take it out. A selected node
shows rings (or arrows) instead of its ball: Shift+click on it or on its rings takes it out.
Click near another selected node: it becomes the driving node (yellow ring); the selection stays.
A plain click on another node selects it normally and drops the Shift+click extras.
Dragging the rings/arrows of a selected node turns/moves only that node (the selection stays).
Scroll over the window          every selected bone moves one bone along its chain (count stays the same)
Shift+scroll over the window    every chain grows (or shrinks) by one bone
Alt+scroll over the window      every chain becomes one bone, moved one bone along

TOOLS MENU (wrench)
-------------------
Left-click on the wrench opens it on the left of the window, right-click on the right (horizontal window:
top right and bottom right). The same click again closes it. Two tabs: Copy/Paste and FK & IK (the menu
remembers the open tab).
Drag the menu by its empty space. Let go of it close to the main window and it docks there (it then moves with
the window); anywhere else it stays where you put it. The left-click and the right-click each remember their
own place, in each layout, also after a restart. Middle-click on the wrench puts both back to the defaults.

Copy/Paste tab
  Clipboard slots   six slots. Click a slot to pick it (yellow frame): the Copy buttons write into it and the
                    Paste buttons read from it. Its letter shows what it holds: B = bones / IK nodes,
                    C = character, O = object, G = global. Right-click on a filled slot picks it and pastes it
                    at once (like its group's Paste button). Middle-click empties a slot. The slots last until
                    the game closes.
  B  Bones          Copy / Paste Selection: remembers the selected bones (or IK nodes) by name and selects them
                    again on the character or item selected later (also across characters, female and male).
  C  Character      Copy takes everything from the selected character; Paste sets only the checked parts on
                    every selected character:
                      Pose         animation, FK / IK (on / off, parts, every bone and node), DragDoll on /
                                   off, hands, expression, eye and neck look, gaze point
                      State        the outfit worn, clothes, accessories, eyes, mouth, tears, blush, fluids
                      Position     where the character stands (position and rotation)
                      Dynamics     HSPE's dynamic bones (hair, clothes)
                      Breasts      HSPE's breast dynamics
                      Blendshapes  HSPE's blend shapes (face, body, clothes)
                    Pose onto the other sex: IK as is, FK matched by bone name, and the animation through
                    Animation Retarget when it is installed (else not copied). Undo stops the Retarget group.
  O  Object         position, rotation and scale of the first selected object, pasted on all selected.
  G  Global Alignment   Copy Global takes the world position and rotation of the driving bone, the first IK
                    node, the gaze point or the first object; Paste Global puts the selected ones there
                    (FK bones: rotation only).
  Reset Transform   like HSUS: everything selected (objects, bones, IK nodes, the gaze point) goes to
                    position 0, rotation 0 and scale 1, where it has them.
  "All" in a group's title checks the whole group. Every paste and the reset are one undo step.

FK & IK tab (works on all selected characters; the boxes show the first one)
  FK bar            FK on / off. Animation Ref. = the animation's pose into FK; IK Mirror = the IK handles
                    onto the pose on screen.
  FK parts          Hair, Neck, Chest, Body, Right hand, Left hand, Skirt: left box = part on / off, right box =
                    its nodes shown / hidden. Hands: < > or a click on the number (type it) pick a hand
                    pattern; with the FK hand off it shows at once, with the FK hand on the arrow puts it into
                    the FK hand.
  IK bar            IK on / off. Animation Ref. = the IK handles onto the animation's pose; FK Mirror = the pose
                    on screen into FK. Parts: Collective, Body, hands, feet.
  FK & IK bar       FK and IK on at the same time.
  DragDoll bar      DragDoll on / off (when DragDoll is installed).
  Bottom            the game's move / rotate / scale handle buttons.

SETTINGS (gear; right-click opens them under the window)
--------------------------------------------------------
Horizontal window       the main window in two rows (see THE WINDOW).
Legacy controls style   the original Move Controller key and mouse combinations (off by default):
                        FK boxes: right-drag = free turn with the children keeping their direction,
                        Shift+right-drag = roll; Free Rotate: left = free turn, right = the same with the
                        children keeping their direction, Shift = roll; middle-click resets on press; no
                        Ctrl/Shift speed, no Alt+drag move; right-side bones are not turned round.
Joint hinge             knees, elbows, thumb tips and finger joints turn on one axis only (in Move Controller
                        and on the game's rings; rings that can't be used are hidden). On by default.
Joint rotation limits   those joints also stay in their natural range. On by default.
                        Only works while Joint hinge is on.
Move crosshair on look around or walk   the camera's focus point comes along with Look / Walk (off by
                        default).

UNDO
----
Every drag, reset, typed value and paste is ONE undo step, children and part positions included.
The camera boxes have no undo (the game keeps none for the camera).

MODPREFS.INI  (UserData\modprefs.ini, section [MoveController]; written at the first start)
------------
windowShortcut=M                    key for the window, e.g. M, Ctrl+M, Alt+F8, None
ctrlSpeedMultiplier=0.5             speed while Ctrl is held during a drag
shiftSpeedMultiplier=1.5            speed while Shift is held during a drag
language=auto                       auto = Windows language, en = English, or a file name (ja, ru, ko, ...)
jointHinge / jointRotationLimits / legacyControlsStyle / moveCrosshairOnLookWalk
                                    the settings checkboxes (saved when you click them)
hideObjectHandleWhenFkActive=True   hide the object's handle while an FK node is selected
handFingersKeepDirection=0.5        how far the fingers turn back when a hand is turned with its children
                                    keeping their direction: 0 = they turn with the hand, 0.5 = half way
                                    back, 1 = they keep their direction (any number between; None, Quarter,
                                    Half, Full also work). Thumbs always turn with the hand.
shiftClickMaxMovePixels=6           how far the mouse may move for a click on a node to count as a click
ikMoveSpeed=1                       IK node move speed: 0.5 = half as fast
counterOpposite=False               the Counter switch (saved when you click it)
counterToggleKey=Space              key that turns Counter round for one drag: Space, Tab, LeftAlt,
                                    Alt (either), Mouse3, Keypad0, ... (Unity key names) or None
counterIkMoveAxes=XYZ               axes on which the second IK node moves the opposite way (character's
                                    X = left/right, Y = up/down, Z = front/back). X = a true mirror image.
reverseDragAxes=default             FK bones that turn the other way in Move Controller, per axis.
                                    default = the built-in list. Own entries: "bone:axes", * = any text,
                                    the first matching entry counts, for example
                                    reverseDragAxes=cf_J_Mune*_R:X, default   (own entry first, then the list)
                                    The game's rings are not changed. Ignored in the legacy style.
counterOppositeAxes=default         with Counter on: axes on which the second bone of a pair turns
                                    the other way (either bone of a pair may be listed). Same format.
horizontalWindow=False              the Horizontal window setting
windowLeft / windowTop              where the window is (part of the screen; written when you move it);
                                    windowLeftHorizontal / windowTopHorizontal for the horizontal window
toolsPlaceLeftClick, toolsPlaceRightClick (and ...Horizontal)
                                    where the tools menu opens: "left start 0" (docked: side, alignment,
                                    offset) or "free 0.25 0.9" (part of the screen). Empty = the default.
clipCharPose, clipCharState, ...    the Copy/Paste tab's check boxes

TRANSLATIONS
------------
Japanese, Korean, Chinese (Simplified and Traditional) and Russian are included (AI translations;
corrections are welcome). They are in Plugins\PluginTranslation\MoveController. The language follows
Windows; set language=ru (for example) in modprefs.ini to choose one. A second game folder (such as the
Unity 6 port) has its own UserData\modprefs.ini. See TRANSLATION.md (GitHub page) to make your own.

TROUBLESHOOTING
---------------
output_log.txt (or the Unity 6 port's log) should say "[MoveController] Move Controller Extra 2.1 loaded".
The line "[MoveController] language ..." says which translation was used and which modprefs.ini was read.

CREDITS
-------
Move Controller Extra by EroGraphy, written with Claude (Anthropic).
Original Move Controller by Mikke, ExtraMoveAxis by ManlyMarco, ExtraMoveAxisPlus by Freelancer604,
HSPE by Joan6694 and Mucski. UILib window dragging from Joan6694's UILib. NeoUIManager-DeveloperKit
window repositioning by Gru8ster.
Ideas from ExtraMoveAxis Plus, ExtraMoveAxis Pro by asdf (Cerezita's workshop), VNGE SceneSaveState by
Keitaro and CountD360.

GitHub: https://github.com/Erography/MoveControllerExtra-HS1

LICENSE
-------
The changes of this HS1 update are released under the MIT license below. The original Move Controller and
ExtraMoveAxis code and their graphics remain the work of their authors.

MIT License

Copyright (c) 2026 EroGraphy

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
