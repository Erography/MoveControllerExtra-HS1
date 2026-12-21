using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;

// 2.1: "what does this button do?" A left-click on the i button, then a click on any button: a pop-up explains it,
// and the button does nothing else. While a button is being picked, every button that can be explained has a blue
// outline, the one under the mouse is filled, a question mark follows the mouse and the i button is lit. Esc, Enter
// or a click on anything else cancels. The pop-up stays until the next click, Esc or Enter.
// (A right-click on the i button opens the info window.)
internal partial class MoveCtrlWindow
{
	private sealed class HelpItem
	{
		public RectTransform rt;

		public string title;

		// the lines, in English; a function when they depend on a setting
		public Func<string[]> lines;

		// goes into {0} of the title and the lines (the axis)
		public string arg = "";
	}

	private static readonly Color HelpColor = new Color(0.13f, 0.5f, 1f, 1f);

	private const float HelpWidth = 290f;

	private readonly List<HelpItem> helpItems = new List<HelpItem>();

	// covers the whole screen while picking, so the click reaches nothing else
	private RectTransform helpLayer;

	private readonly List<Image> helpFrames = new List<Image>();

	private Image helpHover;

	private RectTransform helpCursor;

	private RectTransform helpPopup;

	private Text helpText;

	private Image helpPicked;

	private bool helpPicking;

	// 2.2: Alt+click on i: picking goes on after each explanation, until Esc, Enter or a click elsewhere
	private bool helpSticky;

	// picked or cancelled; the layer stays until the mouse button is let go
	private bool helpReleasing;

	private int helpStartFrame;

	private HelpItem helpOver;

	internal bool HelpOpen => helpPicking || helpReleasing || ((Object)(object)helpPopup != (Object)null && ((Component)helpPopup).gameObject.activeSelf);

	private bool HelpTakesMouse => helpPicking || helpReleasing;

	// ---- set up (end of SpawnGUI) ----

	private void BuildHelp()
	{
		Transform transform = ((Component)GUI).transform;
		// (the EventTrigger keeps the wheel from reaching the bone selection)
		helpLayer = NewRect("HelpLayer", transform, typeof(CanvasRenderer), typeof(Image), typeof(EventTrigger));
		Stretch(helpLayer);
		Image component = ((Component)helpLayer).GetComponent<Image>();
		((Graphic)component).color = new Color(1f, 1f, 1f, 0f);
		((Graphic)component).raycastTarget = true;
		helpHover = NewImage("Hover", (Transform)helpLayer, UiArt.RoundBox, new Color(HelpColor.r, HelpColor.g, HelpColor.b, 0.35f));
		helpHover.type = (Image.Type)1;
		helpCursor = NewRect("QuestionMark", (Transform)helpLayer, typeof(CanvasRenderer), typeof(Image));
		Image component2 = ((Component)helpCursor).GetComponent<Image>();
		component2.sprite = UiArt.Dot;
		((Graphic)component2).color = HelpColor;
		((Graphic)component2).raycastTarget = false;
		Text text = NewText("Text", (Transform)helpCursor, "?", 14, (TextAnchor)4);
		text.resizeTextForBestFit = false;
		text.fontStyle = (FontStyle)1;
		((Graphic)text).color = Color.white;
		Stretch(((Graphic)text).rectTransform);
		((Component)helpLayer).gameObject.SetActive(false);
		// the pop-up, in the style of the messages over the buttons; the explained button keeps an outline
		helpPicked = NewImage("HelpPicked", transform, UiArt.RoundFrame, HelpColor);
		helpPicked.type = (Image.Type)1;
		((Component)helpPicked).gameObject.SetActive(false);
		helpPopup = NewRect("HelpPopup", transform, typeof(CanvasRenderer), typeof(Image));
		Image component3 = ((Component)helpPopup).GetComponent<Image>();
		component3.sprite = UiArt.RoundBox;
		component3.type = (Image.Type)1;
		((Graphic)component3).color = new Color(0.16f, 0.16f, 0.18f, 0.96f);
		((Graphic)component3).raycastTarget = false;
		helpText = NewText("Text", (Transform)helpPopup, "", 13, (TextAnchor)0);
		helpText.resizeTextForBestFit = false;
		helpText.supportRichText = true;
		((Graphic)helpText).color = Color.white;
		Stretch(((Graphic)helpText).rectTransform);
		((Graphic)helpText).rectTransform.offsetMin = new Vector2(10f, 7f);
		((Graphic)helpText).rectTransform.offsetMax = new Vector2(-10f, -7f);
		((Component)helpPopup).gameObject.SetActive(false);
		FillHelp();
	}

	private static void Stretch(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}

	private HelpItem Help(Component c, string title, params string[] lines)
	{
		HelpItem helpItem = new HelpItem();
		helpItem.title = title;
		// 2.2: "Double-click: type a value." reads "Click: type a value." while Single-click to type a number is on
		helpItem.lines = delegate
		{
			if (!Hs1Settings.SingleClickType || Array.IndexOf(lines, TypeValue) < 0)
			{
				return lines;
			}
			string[] array = (string[])lines.Clone();
			array[Array.IndexOf(lines, TypeValue)] = TypeValueSingle;
			return array;
		};
		if ((Object)(object)c != (Object)null)
		{
			helpItem.rt = (RectTransform)c.transform;
			helpItems.Add(helpItem);
		}
		return helpItem;
	}

	private void HelpAxis(Component c, string axis, string title, params string[] lines)
	{
		Help(c, title, lines).arg = axis;
	}

	private void HelpRow(CheckRow row, string title, params string[] lines)
	{
		if (row != null)
		{
			Help((Component)(object)row.button, title, lines);
		}
	}

	private const string TypeValue = "Double-click: type a value.";

	private const string TypeValueSingle = "Click: type a value.";

	// What every button says. Short: the info window has the details. Each line is a label of its own for the
	// translations (Translation.cs, "Explanations").
	private void FillHelp()
	{
		// title bar
		Help((Component)(object)CloseButton, "Close", "Closes the window. The toolbar button or the shortcut key opens it again.");
		Help((Component)(object)ToolsButton, "Tools menu", "Copy/Paste and Kinematics.", "Left-click / right-click: opens it left / right of the window (horizontal window: above / below). Again: closes it.", "Drag it by its empty space; close to the window it docks. Each click remembers its own place.", "Middle-click: back to the default places.");
		Help((Component)(object)PencilButton, "Edit layout", "Left-click: edit mode. Drag the buttons in or out of the hidden tray to hide or show them. Esc or Enter: done.", "Right-click: opens or closes the hidden buttons tray; the buttons in it work as usual.", "Handle buttons: also into the small buttons area (three cells). While dragging them, right-click or the wheel turns them upright or side by side.");
		Help((Component)(object)GearButton, "Settings", "Left-click: opens the settings above the window. Right-click: below it. Again: closes them.");
		// world
		Help((Component)(object)Move2CamButton, "Move to Camera", "Click: moves the selected characters / items to the camera's focus point (the crosshair).", "Right-click: the same, but they keep their distances to each other.");
		Help((Component)(object)CopyXfButton, "Copy Transform", "Click: copies the transform (position, rotation, scale) of the first selected object (the same clipboard as C R P).");
		Help((Component)(object)PasteXfButton, "Paste Transform", "Click: pastes the transform onto everything selected.");
		Help((Component)(object)ResetXfButton, "Reset Transform", "Click: resets all transforms (position 0, rotation 0, scale 1) for everything selected.");
		Help((Component)(object)AddTlButton, "Add to Timeline", "Click: adds Timeline tracks for everything selected: rotation for FK bones, position (and rotation for hands and feet) for IK nodes, position and rotation for characters and items.", "All of it is one undo step in Timeline. Needs Timeline 2.1.0 or newer.");
		Help((Component)(object)CrpButton, "Copy / Reset / Paste Transform", "Left-click: Copy Transform (position, rotation, scale) of the driving bone or first selected object.", "Middle-click: Reset Transform (position 0, rotation 0, scale 1) for everything selected.", "Right-click: Paste Transform onto everything selected.");
		Help((Component)(object)ResetButton, "Reset XYZ", "Click: sets the rotation of what is selected (bones, IK nodes, characters or items) to 0.", "Shift+click: the child bones keep their direction.", "Ctrl+click: Reset Transform (position 0, rotation 0 and scale 1 for everything selected).");
		Help((Component)(object)XZMoveButton, "Move XZ (world)", "Left-drag: moves the selected characters / items along the ground.", "Space+drag: along the X axis only.", "Space+right-drag: along the Z axis only.", "Alt+drag: moves them along the screen.", "Right-drag: rotates around the world X axis.", "Alt+right-drag: rotates around the world Z axis.", "Middle-click: X and Z to 0.", TypeValue);
		Help((Component)(object)YMoveButton, "Move Y (world)", "Left-drag: moves the selected characters / items up and down.", "Right-drag: rotates them around the Y axis.", "Middle-click: Y to 0 (the floor).", TypeValue);
		Help((Component)(object)OrbitButton, "Orbit", "Left-drag: the selected objects circle the pivot and turn along.", "Right-drag: they keep facing the same way.", "Middle-click: pins the selected bone, node or object as the pivot, or releases it.", "Double-click: opens the menu.");
		Button[] array = new Button[3] { XRotButton, YRotButton, ZRotButton };
		Button[] array2 = new Button[3] { FkXButton, FkYButton, FkZButton };
		Button[] array3 = new Button[3] { IkXButton, IkYButton, IkZButton };
		Button[] array4 = new Button[3] { ScaleXButton, ScaleYButton, ScaleZButton };
		for (int i = 0; i < 3; i++)
		{
			string axis = ((i == 0) ? "X" : ((i == 1) ? "Y" : "Z"));
			HelpAxis((Component)(object)array[i], axis, "Rotate {0} (world)", "Left-drag: turns the selected characters / items around the world's {0} axis.", "Right-drag: all selected turn around the first one.", "Ctrl+drag: all selected turn around the crosshair.", "Alt+drag: Orbit around the first one.", "Middle-click: this angle to 0.", TypeValue);
			HelpAxis((Component)(object)array3[i], axis, "Move {0} (own axes)", "Drag: moves the selected IK nodes, item parts, characters or items along their own {0} axis.", "Middle-click: resets it (not on IK nodes).", TypeValue);
			HelpAxis((Component)(object)array4[i], axis, "Scale {0}", "Left-drag: scales the selected characters / items, and all parented objects, along their own {0} axis.", "Right-drag: scales only the selected ones.", "Middle-click: back to 1 (Alt: only the selected ones).", TypeValue);
			HelpItem helpItem = Help((Component)(object)array2[i], "Rotate {0} (own axes)");
			helpItem.arg = axis;
			helpItem.lines = () => new string[4]
			{
				"Left-drag: turns the selected bones, IK nodes, characters or items around their own {0} axis.",
				Hs1Settings.LegacyControls ? "Right-drag: free turn, the child bones keep their direction (Shift: roll)." : "Right-drag: the same, but the child bones keep their direction.",
				"Middle-click: this angle to 0.",
				TypeValue
			};
		}
		// own axes, all together
		Help((Component)(object)NodeXZButton, "Move XZ (own axes)", "Drag: moves the selected IK nodes, item parts, characters or items along the ground.", "IK nodes and item parts: right-drag moves them along the screen.", "Middle-click: resets it (not on IK nodes).");
		Help((Component)(object)FreeRotateButton, "Free Rotate").lines = () => new string[4]
		{
			"Left-drag: turns what is selected freely, as seen from the camera.",
			"Right-drag: the same, but the child bones keep their direction.",
			Hs1Settings.LegacyControls ? "Shift+drag: rolls it around the view direction." : "Alt+drag: rolls it around the view direction.",
			"Middle-click: all angles to 0."
		};
		Help((Component)(object)ScaleAllButton, "Scale XYZ", "Left-drag: scales the selected characters / items, and all parented objects.", "Right-drag: scales only the selected ones.", "Middle-click: back to 1 (Alt+middle-click: only the selected ones).", TypeValue);
		// animation and camera
		Help((Component)(object)AnimControlButton, "Animation", "Left-drag: moves the animation back and forth.", "Right-drag: adjusts animation speed.", "Middle-click: restarts the animation.", TypeValue);
		Help((Component)(object)TiltButton, "Camera tilt", "Drag: rolls the camera.", "Middle-click: level again.", TypeValue);
		Help((Component)(object)FovButton, "Field of view", "Drag right: wider view. Drag left: narrower.", "Middle-click: the game's default.", TypeValue);
		Help((Component)(object)LookButton, "Look / Walk", "Left-drag: looks around from where the camera stands.", "Right-drag: walks. Alt+right-drag: flies where the camera looks.", "Middle-click: turns the camera to its focus point again.", "Double-click: opens the menu (Move crosshair).");
		Help((Component)(object)CopyCamButton, "Copy Camera", "Click: remembers the camera view.");
		Help((Component)(object)PasteCamButton, "Paste Camera", "Click: goes back to the remembered camera view.");
		// pairs
		HelpItem helpItem2 = Help((Component)(object)CounterButton, "Counterrotate / Countermove");
		helpItem2.arg = Hs1Settings.MirrorKeyLabel;
		helpItem2.lines = delegate
		{
			List<string> list = new List<string>();
			list.Add("Click: on / off. With both sides of a left / right pair selected, the second one moves the opposite way.");
			if (Hs1Settings.MirrorKeyLabel != "")
			{
				list.Add("{0}+drag: switches it for that drag only.");
			}
			list.Add("With several fingers of a hand selected, they spread.");
			list.Add("Ctrl+click: mirrors the pose of the selected characters, left and right swapped (HSPE's Swap Pose; needs HSPE).");
			return list.ToArray();
		};
		Help((Component)(object)SelectOppButton, "Select Opposite", "Click: selects the same bones or IK nodes on the other side instead.", "Ctrl+click: mirror opposite limb (the driving bone's hand with its fingers, arm or leg).");
		Help((Component)(object)AddOppButton, "Add Opposite", "Click: adds the same bones or IK nodes on the other side.", "Right-click: takes them out again.", "Ctrl+click: mirror opposite limb (the driving bone's hand with its fingers, arm or leg).");
		// sliders and the game's handles
		Help((Component)(object)speedRow[1], "Speed", "How fast all boxes react to dragging.", "Ctrl+drag on a box: slower. Shift+drag: faster.", "Middle-click: back to the default.");
		Help((Component)(object)sizeRow[1], "Node size", "Size of the FK nodes of all characters and items.", "Middle-click: back to the default.");
		Help((Component)(object)speedRow[2], "Reset slider", "Click: back to the default.");
		Help((Component)(object)sizeRow[2], "Reset slider", "Click: back to the default.");
		foreach (Button[] item in new Button[2][] { mainGizmoButtons, gizmoButtons })
		{
			Help((Component)(object)item[0], "Move", "Click: the game's movement handles.");
			Help((Component)(object)item[1], "Rotate", "Click: the game's rotation handles.");
			Help((Component)(object)item[2], "Scale", "Click: the game's scale handles.");
		}
		Help((Component)(object)toolsCloseButton, "Close", "Closes the tools menu.");
		// settings
		HelpRow(legacyRow, "Legacy controls style", "Mouse and key combinations as in the original Move Controller and ExtraMoveAxis.");
		HelpRow(hingeRow, "Joint hinge", "Knees, elbows and finger joints turn on one axis only.");
		HelpRow(limitsRow, "Joint rotation limits", "Those joints also stay in their natural range. Needs Joint hinge.");
		HelpRow(driverCircleRow, "Driving node circle", "A circle around the driving node: the bone, node or object the boxes act on first.");
		HelpRow(horizontalRow, "Horizontal window", "Shows the main window in two rows.");
		HelpRow(compactRow, "Compact window", "A smaller main window, horizontal or vertical: short sliders with their icon on the knob (middle-click resets them).");
		Help((Component)(object)flyoutCloseButton, "Close", "Closes the options (the gear opens them again).");
		HelpRow(singleClickRow, "Single-click to type", "One click (instead of a double-click) on a box with a value opens the input box.");
		// Copy/Paste tab
		Help((Component)(object)clipTabButton, "Copy/Paste", "Copies selections, characters, objects and world positions through six slots.");
		Help((Component)(object)fkTabButton, "Kinematics", "FK, IK and DragDoll switches, node visibility, hand patterns.");
		foreach (Button button in slotButtons)
		{
			Help((Component)(object)button, "Clipboard Slots", "Click: picks the slot that Copy and Paste use.", "Right-click: picks it and pastes it at once.", "Middle-click: empties it.", "B = bones, C = character, O = object, G = global.");
		}
		Help((Component)(object)CopySelButton, "Copy Selection", "Click: remembers which bones or IK nodes are selected.");
		Help((Component)(object)PasteSelButton, "Paste Selection", "Click: selects the same ones on the selected character or item.");
		foreach (string item2 in new string[3] { "Character", "Object", "Global Alignment" })
		{
			Help((Component)(object)((Transform)clipPage).Find(item2 + "All"), "All", "Click: checks or unchecks the whole group.");
		}
		HelpRow(charPoseRow, "Pose", "Pastes the animation, FK / IK, DragDoll, hands, expression and look. Works with Animation Retargeter if installed.");
		HelpRow(charStateRow, "State", "Pastes the outfit, clothes, accessories, eyes, mouth, tears, blush and fluids.");
		HelpRow(charPlaceRow, "Position", "Pastes where the character stands and faces.");
		HelpRow(charHspeRow, "Dynamics", "Pastes HSPE's dynamic bones (hair, clothes).");
		HelpRow(charBreastRow, "Breasts", "Pastes HSPE's breast dynamics.");
		HelpRow(charBlendRow, "Blendshapes", "Pastes HSPE's blend shapes (face, body, clothes).");
		Help((Component)(object)CopyCharButton, "Copy", "Click: copies everything about the selected character into the slot.");
		Help((Component)(object)PasteCharButton, "Paste", "Click: sets the checked parts on all selected characters.");
		HelpRow(objPosRow, "Position", "The object's position in its group.");
		HelpRow(objRotRow, "Rotation", "The object's rotation in its group.");
		HelpRow(objScaleRow, "Scale", "The object's scale.");
		HelpRow(globalPosRow, "Position", "The coordinates from the scene's origin.");
		HelpRow(globalRotRow, "Rotation", "The rotation from the scene's XYZ axes.");
		Help((Component)(object)CopyObjButton, "Copy", "Click: copies position, rotation and scale of the first selected object into the slot.");
		Help((Component)(object)PasteObjButton, "Paste", "Click: sets the checked parts on all selected objects.");
		Help((Component)(object)CopyGlobalButton, "Copy Global", "Click: copies where the selected bone, node or object is in the world.");
		Help((Component)(object)PasteGlobalButton, "Paste Global", "Click: puts everything selected there (FK bones: only the rotation).");
		Help((Component)(object)ResetTransformButton, "Reset Transform", "Click: position 0, rotation 0 and scale 1 for everything selected.");
		// FK & IK tab
		HelpBar(fkBar, "FK", "Click: FK on / off for the selected characters.");
		HelpBar(ikBar, "IK", "Click: IK on / off for the selected characters.");
		HelpBar(fkIkBar, "FK & IK", "Click: FK and IK on at the same time.");
		HelpBar(dragDollBar, "DragDoll", "Click: DragDoll on / off for the selected characters. Requires the DragDoll plugin.");
		Help((Component)(object)fkAnimButton, "Animation Ref.", "Click: copies the animation's pose into FK.");
		Help((Component)(object)fkMirrorButton, "IK Mirror", "Click: moves the IK handles onto the pose on screen.");
		Help((Component)(object)ikAnimButton, "Animation Ref.", "Click: moves the IK handles onto the animation's pose.");
		Help((Component)(object)ikMirrorButton, "FK Mirror", "Click: copies the pose on screen into FK.");
		Help((Component)(object)timelineButton, "Add to Timeline", "Click: adds Timeline tracks for everything selected: rotation for FK bones, position (and rotation for hands and feet) for IK nodes, position and rotation for characters and items.", "Shift+click: scale tracks too (characters and items).", "All of it is one undo step in Timeline. Needs Timeline 2.1.0 or newer.");
		string[] array5 = new string[7] { "Hair", "Neck", "Chest", "Body", "Right hand", "Left hand", "Skirt" };
		for (int j = 0; j < array5.Length; j++)
		{
			HelpRow(fkOnRows[j], array5[j], "FK of this part on / off.");
			HelpRow(fkNodeRows[j], array5[j], "Shows or hides this part's nodes.");
		}
		string[] array6 = new string[6] { "Collective", "Body", "Right hand", "Left hand", "Right foot", "Left foot" };
		for (int k = 0; k < array6.Length; k++)
		{
			HelpRow(ikRows[k], array6[k], (k == 0) ? "All IK parts on / off." : "IK of this part on / off.");
		}
		for (int l = 0; l < 2; l++)
		{
			Help((Component)(object)handApply[l], "Hand pattern", "Click: puts the picked pattern into the FK hand.");
			Help((Component)(object)handPrev[l], "Hand pattern", "Click: picks the previous pattern.");
			Help((Component)(object)handNext[l], "Hand pattern", "Click: picks the next pattern.");
			Help((Component)(object)((handBox[l] != null) ? handBox[l].button : null), "Hand pattern", "Click: type the pattern's number.");
		}
	}

	private void HelpBar(Bar bar, string title, string line)
	{
		if (bar != null)
		{
			Help((Component)(object)bar.button, title, line);
		}
	}

	// ---- picking ----

	// Left-click on the i button.
	private void StartHelp(bool sticky = false)
	{
		if ((Object)(object)helpLayer == (Object)null || Busy || helpPicking)
		{
			return;
		}
		HideHelpPopup();
		CloseEditor(false);
		CloseOrbitMenu(false);
		helpPicking = true;
		helpSticky = sticky;
		helpReleasing = false;
		helpStartFrame = Time.frameCount;
		helpOver = null;
		((Component)helpLayer).gameObject.SetActive(true);
		((Transform)helpLayer).SetAsLastSibling();
		// the layer covers the whole screen; its unit is the canvas's, the window may be smaller (FitToScreen)
		int num = 0;
		foreach (HelpItem helpItem in helpItems)
		{
			if (!HelpShown(helpItem))
			{
				continue;
			}
			if (num == helpFrames.Count)
			{
				Image image = NewImage("Outline", (Transform)helpLayer, UiArt.ThinFrame, HelpColor);
				image.type = (Image.Type)1;
				helpFrames.Add(image);
			}
			((Component)helpFrames[num]).gameObject.SetActive(true);
			FrameAround(((Graphic)helpFrames[num]).rectTransform, helpItem.rt, 0f);
			num++;
		}
		for (int i = num; i < helpFrames.Count; i++)
		{
			((Component)helpFrames[i]).gameObject.SetActive(false);
		}
		((Component)helpHover).gameObject.SetActive(false);
		((Component)helpCursor).gameObject.SetActive(true);
		((Transform)helpCursor).SetAsLastSibling();
		PlaceHelpCursor();
		LightInfoButton(true);
		// the game's shortcuts and its exit dialog stay out of it (as while typing a value)
		SetInputNow(true);
		inputNowReleaseFrame = -1;
		ShowToast(sticky ? Translation.T("Click one button after another to see what they do (Esc: done)") : (Translation.T("Click a button to see what it does (Esc: cancel)") + "\n" + Translation.T("Right-click i: the full information window")), InfoButton, 3f);
		// 2.2-b8: over the blue outlines (the help layer covers the screen, above the window)
		((Transform)toast).SetParent((Transform)helpLayer, true);
		((Transform)toast).SetAsLastSibling();
	}

	private static bool HelpShown(HelpItem item)
	{
		return (Object)(object)item.rt != (Object)null && ((Component)item.rt).gameObject.activeInHierarchy;
	}

	// Puts rt (a child of something that covers the screen) around another part of the window.
	private void FrameAround(RectTransform rt, RectTransform target, float grow)
	{
		Vector3[] array = new Vector3[4];
		target.GetWorldCorners(array);
		Transform parent = ((Transform)rt).parent;
		Vector3 val = parent.InverseTransformPoint(array[0]);
		Vector3 val2 = parent.InverseTransformPoint(array[2]);
		rt.anchorMin = new Vector2(0.5f, 0.5f);
		rt.anchorMax = new Vector2(0.5f, 0.5f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(val2.x - val.x + grow, val2.y - val.y + grow);
		((Transform)rt).localPosition = new Vector3((val.x + val2.x) / 2f, (val.y + val2.y) / 2f, 0f);
	}

	private void LightInfoButton(bool on)
	{
		if ((Object)(object)InfoButton == (Object)null)
		{
			return;
		}
		ColorBlock colors = ((Selectable)InfoButton).colors;
		colors.normalColor = (on ? new Color(0.45f, 0.72f, 1f, 1f) : (infoOpen ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f)));
		((Selectable)InfoButton).colors = colors;
	}

	// The topmost panel under the mouse decides: what lies under it can't be picked through it.
	private HelpItem HelpAt(Vector2 screen)
	{
		RectTransform rectTransform = null;
		// 2.2-b5: the tray lies over the window
		foreach (RectTransform item in new RectTransform[5] { info, flyout, tools, tray, movePanel })
		{
			if ((Object)(object)item != (Object)null && ((Component)item).gameObject.activeInHierarchy && Contains(item, screen))
			{
				rectTransform = item;
				break;
			}
		}
		if ((Object)(object)rectTransform == (Object)null)
		{
			return null;
		}
		foreach (HelpItem helpItem in helpItems)
		{
			if (HelpShown(helpItem) && ((Transform)helpItem.rt).IsChildOf((Transform)rectTransform) && Contains(helpItem.rt, screen))
			{
				return helpItem;
			}
		}
		return null;
	}

	private void PlaceHelpCursor()
	{
		float num = Mathf.Max(0.01f, ((Transform)helpLayer).lossyScale.x);
		helpCursor.sizeDelta = new Vector2(18f, 18f);
		((Transform)helpCursor).position = new Vector3(Input.mousePosition.x + 12f + 10f * num, Input.mousePosition.y - 12f - 8f * num, ((Transform)helpLayer).position.z);
	}

	// From Update.
	private void UpdateHelp()
	{
		bool flag = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
		bool flag2 = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
		if (helpReleasing)
		{
			if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2) && !Input.GetMouseButtonUp(0) && !Input.GetMouseButtonUp(1) && !Input.GetMouseButtonUp(2))
			{
				helpReleasing = false;
				((Component)helpLayer).gameObject.SetActive(false);
			}
			return;
		}
		if (!helpPicking)
		{
			if (HelpOpen && (flag || flag2))
			{
				HideHelpPopup();
				if (flag)
				{
					inputGuardUntil = Time.frameCount + 10;
				}
			}
			return;
		}
		PlaceHelpCursor();
		if (Time.frameCount <= helpStartFrame)
		{
			return;
		}
		if (flag)
		{
			if (helpSticky)
			{
				HideHelpPopup();
			}
			EndPicking();
			return;
		}
		Vector2 screen = (Vector2)Input.mousePosition;
		HelpItem helpItem = HelpAt(screen);
		// 2.2: Alt+click on i: the open pop-up stays on top; over it nothing is picked, and a click on it does nothing
		bool flag4 = helpSticky && ((Component)helpPopup).gameObject.activeSelf && Contains(helpPopup, screen);
		if (flag4)
		{
			helpItem = null;
		}
		if (helpItem != helpOver)
		{
			helpOver = helpItem;
			((Component)helpHover).gameObject.SetActive(helpItem != null);
			if (helpItem != null)
			{
				FrameAround(((Graphic)helpHover).rectTransform, helpItem.rt, -2f);
			}
		}
		if (!flag2 || flag4)
		{
			return;
		}
		// a click: the button under the mouse is explained, anything else cancels (the i button too; its right-click
		// opens the info window as usual)
		bool flag3 = Input.GetMouseButtonDown(1) && Contains((RectTransform)((Component)InfoButton).transform, screen);
		// 2.2: Alt+click on i: the button is explained and picking goes on (the pop-up over the outlines, so it can
		// be read)
		if (helpSticky && helpItem != null)
		{
			HideToast();
			ShowHelpPopup(helpItem);
			return;
		}
		if (helpSticky)
		{
			HideHelpPopup();
		}
		EndPicking();
		if (helpItem != null)
		{
			ShowHelpPopup(helpItem);
		}
		else if (flag3)
		{
			SetInfo(!infoOpen);
		}
	}

	// The outlines go at once; the (invisible) layer stays until the mouse button is let go, so that the rest of the
	// click does not reach the button under it.
	private void EndPicking()
	{
		if (!helpPicking)
		{
			return;
		}
		helpPicking = false;
		helpSticky = false;
		helpReleasing = true;
		helpOver = null;
		foreach (Image helpFrame in helpFrames)
		{
			((Component)helpFrame).gameObject.SetActive(false);
		}
		((Component)helpHover).gameObject.SetActive(false);
		((Component)helpCursor).gameObject.SetActive(false);
		HideToast();
		LightInfoButton(false);
		inputNowReleaseFrame = Time.frameCount;
		inputGuardUntil = Time.frameCount + 10;
	}

	// ---- the pop-up ----

	private static string HelpLine(string english, string arg)
	{
		string text = Translation.T(english);
		return (arg == "") ? text : text.Replace("{0}", arg);
	}

	// "Left-drag: ...": the part up to the first colon (also the wide one of Japanese and Chinese) in light blue
	private static string TintAction(string line)
	{
		int num = line.IndexOfAny(new char[2] { ':', '：' });
		return (num > 0 && num < 40) ? ("<color=#9cccffff>" + line.Substring(0, num + 1) + "</color>" + line.Substring(num + 1)) : line;
	}

	private void ShowHelpPopup(HelpItem item)
	{
		List<string> list = new List<string>();
		list.Add("<b>" + HelpLine(item.title, item.arg) + "</b>");
		foreach (string english in item.lines())
		{
			list.Add(TintAction(HelpLine(english, item.arg)));
		}
		helpText.text = string.Join("\n", list.ToArray());
		((Component)helpPopup).gameObject.SetActive(true);
		((Component)helpPicked).gameObject.SetActive(true);
		((Component)helpPicked).transform.SetAsLastSibling();
		((Transform)helpPopup).SetAsLastSibling();
		FrameAround(((Graphic)helpPicked).rectTransform, item.rt, 2f);
		// as wide as the longest line needs, at most HelpWidth
		float num = Mathf.Min(HelpWidth, Mathf.Ceil(helpText.preferredWidth) + 22f);
		TextGenerationSettings generationSettings = helpText.GetGenerationSettings(new Vector2(num - 20f, 0f));
		float num2 = Mathf.Ceil(helpText.cachedTextGeneratorForLayout.GetPreferredHeight(helpText.text, generationSettings) / Mathf.Max(0.01f, helpText.pixelsPerUnit)) + 16f;
		helpPopup.anchorMin = new Vector2(0.5f, 0.5f);
		helpPopup.anchorMax = new Vector2(0.5f, 0.5f);
		helpPopup.pivot = new Vector2(0.5f, 0.5f);
		helpPopup.sizeDelta = new Vector2(num, num2);
		// over the button, or under it where there is no room; on the screen
		float num3 = Mathf.Max(0.01f, ((Transform)helpPopup).lossyScale.x);
		Vector3[] array = new Vector3[4];
		item.rt.GetWorldCorners(array);
		float num4 = num * num3 / 2f;
		float num5 = num2 * num3 / 2f;
		float num6 = 5f * num3;
		float num7 = array[1].y + num6 + num5;
		if (num7 + num5 > (float)Screen.height)
		{
			num7 = array[0].y - num6 - num5;
		}
		num7 = Mathf.Max(num7, num5 + 2f);
		float num8 = Mathf.Max(num4 + 2f, Mathf.Min((array[0].x + array[2].x) / 2f, (float)Screen.width - num4 - 2f));
		((Transform)helpPopup).position = new Vector3(num8, num7, ((Transform)helpPopup).position.z);
	}

	private void HideHelpPopup()
	{
		if ((Object)(object)helpPopup != (Object)null)
		{
			((Component)helpPopup).gameObject.SetActive(false);
			((Component)helpPicked).gameObject.SetActive(false);
		}
	}

	// The window closes.
	private void CancelHelp()
	{
		HideHelpPopup();
		EndPicking();
		if (helpReleasing)
		{
			helpReleasing = false;
			((Component)helpLayer).gameObject.SetActive(false);
		}
	}
}
