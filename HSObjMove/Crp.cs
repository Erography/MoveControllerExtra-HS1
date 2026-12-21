using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using BoneInfo = Studio.OCIChar.BoneInfo;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;

// 2.2: the C R P box (Copy / Reset / Paste Transform, like HSUS's three buttons) in Reset XYZ's place, the pencil in
// the title bar, the small move / rotate / scale handle buttons and the tools menu's bottom row (handles + close X).
//  left-click   = Copy Transform: position, rotation and scale of the driving bone / node, or the first object
//  middle-click = Reset Transform (as on the Copy/Paste tab)
//  right-click  = Paste Transform onto everything selected, as far as each can take it (FK bones: rotation)
internal partial class MoveCtrlWindow
{
	private Button CrpButton;

	private Button PencilButton;

	private Button toolsCloseButton;

	// 2.2-b9: the options window's X
	private Button flyoutCloseButton;

	// small handle buttons: icon colour for the game's current handle mode, and for the others
	private static readonly Color GizmoOn = new Color(0.08f, 0.08f, 0.1f, 1f);

	// 2.2-b10: the text colour (the title bar's); GizmoOn stays darker for the handle mode in use
	private Color GizmoOff => TextOn;

	private sealed class TransformClip
	{
		internal Vector3 pos;

		internal Vector3 rot;

		internal Vector3 scale;

		internal bool hasPos;

		internal bool hasRot;

		internal bool hasScale;
	}

	private TransformClip transformClip;

	private void BuildCrp()
	{
		CrpButton = Clone(ResetButton, "CopyResetPaste");
		Text text = MainText(CrpButton);
		if ((Object)(object)text != (Object)null)
		{
			text.text = "C R P";
			text.resizeTextForBestFit = false;
			text.fontSize = 15;
			text.alignment = (TextAnchor)4;
			SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -11f), new Vector2(48f, 18f));
		}
		Image image = NewImage("Mouse", ((Component)CrpButton).transform, UiArt.Mouse, TextOff);
		image.preserveAspect = true;
		SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(30f, 30f));
		AddExtra(CrpButton, (Graphic)(object)image);
		EventTrigger eventTrigger = TriggerOf(CrpButton);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if (!((Selectable)CrpButton).interactable || Busy)
			{
				return;
			}
			int button = (int)((PointerEventData)data).button;
			if (button == 0)
			{
				CopyTransform();
			}
			else if (button == 1)
			{
				PasteTransform();
			}
			else
			{
				ResetTransform(CrpButton);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate
		{
			if (((Selectable)CrpButton).interactable)
			{
				pressColor(CrpButton);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate
		{
			liftColor(CrpButton);
		}));
		((Selectable)CrpButton).interactable = true;
		SetEnabled(CrpButton, false);
		Box(CrpButton, 0, 1, 1, 1);
		// Reset XYZ starts in the hidden buttons tray (EditLayout.cs)
	}

	// 2.2-b7: single buttons for the hidden buttons tray (HSUS-style Copy / Paste / Reset Transform, Add to Timeline)
	private Button CopyXfButton;

	private Button PasteXfButton;

	private Button ResetXfButton;

	private Button AddTlButton;

	private void BuildXformButtons()
	{
		CopyXfButton = TextBox("CopyXform", Translation.T("Copy\nxform"), delegate
		{
			CopyTransform(CopyXfButton);
		});
		PasteXfButton = TextBox("PasteXform", Translation.T("Paste\nxform"), delegate
		{
			PasteTransform(PasteXfButton);
		});
		ResetXfButton = TextBox("ResetXform", Translation.T("Reset\nxform"), delegate
		{
			ResetTransform(ResetXfButton);
		});
		AddTlButton = TextBox("AddToTimeline", Translation.T("Add to\nT/L"), delegate
		{
			AddSelectedToTimeline(AddTlButton);
		});
	}

	// A large box with a two-line text that acts on a left click (a copy of the still grey Reset XYZ box).
	private Button TextBox(string name, string label, UnityAction onClick)
	{
		Button b = Clone(ResetButton, name);
		SetLabel(b, label);
		((UnityEvent)b.onClick).AddListener(delegate
		{
			if (!Busy)
			{
				onClick();
			}
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		TriggerOf(b).triggers.Add(getScrollTrigger());
		((Selectable)b).interactable = true;
		SetEnabled(b, false);
		Box(b, 0, 1, 1, 1);
		return b;
	}

	private void UpdateXformButtons()
	{
		bool flag = fkSelected || ikSelected.Count > 0 || AllSelected.Count > 0;
		SetEnabled(CopyXfButton, flag);
		SetEnabled(PasteXfButton, flag && transformClip != null);
		SetEnabled(ResetXfButton, flag);
		SetEnabled(AddTlButton, true);
	}

	private void BuildPencil(Transform titleParent)
	{
		// 2.2-b4: right of the title, next to i (vertical window)
		PencilButton = IconButton("EditLayout", titleParent, UiArt.Pencil, new Vector2(1f, 0.5f), new Vector2(-47f, 0f), 15f);
		// 2.2-b5: left-click = edit mode (EditLayout.cs), right-click = the hidden buttons tray
		((UnityEvent)PencilButton.onClick).AddListener((UnityAction)delegate
		{
			SetEditMode(!editMode);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		TriggerOf(PencilButton).triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 1 && !editMode)
			{
				SetTrayOpen(!trayOpen);
				EventSystem.current.SetSelectedGameObject((GameObject)null);
			}
		}));
	}

	// The selected bones, else the selected IK nodes / item parts / gaze point, else the selected characters / items.
	private List<GuideObject> TransformTargets()
	{
		List<GuideObject> list = new List<GuideObject>();
		if (fkSelected)
		{
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				if (orderedBoneInfo != null && (Object)(object)orderedBoneInfo.guideObject != (Object)null)
				{
					list.Add(orderedBoneInfo.guideObject);
				}
			}
		}
		else if (ikSelected.Count > 0)
		{
			foreach (GuideObject item in ikSelected)
			{
				if ((Object)(object)item != (Object)null)
				{
					list.Add(item);
				}
			}
		}
		else
		{
			foreach (ObjectCtrlInfo item2 in AllSelected)
			{
				if (item2 != null && (Object)(object)item2.guideObject != (Object)null)
				{
					list.Add(item2.guideObject);
				}
			}
		}
		return list;
	}

	private void CopyTransform(Button near = null)
	{
		near = near ?? CrpButton;
		List<GuideObject> list = TransformTargets();
		GuideObject guideObject = Driver();
		if ((Object)(object)guideObject == (Object)null || !list.Contains(guideObject))
		{
			guideObject = ((list.Count > 0) ? list[0] : null);
		}
		if ((Object)(object)guideObject == (Object)null || guideObject.changeAmount == null)
		{
			ShowToast(Translation.T("Select bones, IK nodes, characters or items first"), near);
			return;
		}
		ChangeAmount changeAmount = guideObject.changeAmount;
		transformClip = new TransformClip
		{
			pos = changeAmount.pos,
			rot = changeAmount.rot,
			scale = changeAmount.scale,
			hasPos = guideObject.enablePos,
			hasRot = guideObject.enableRot,
			hasScale = guideObject.enableScale
		};
		ShowToast(Translation.T("Transform copied"), near);
	}

	private void PasteTransform(Button near = null)
	{
		near = near ?? CrpButton;
		if (transformClip == null)
		{
			ShowToast(Translation.T("Copy a transform first (left-click)"), near);
			return;
		}
		List<GuideObject> list = TransformTargets();
		if (list.Count == 0)
		{
			ShowToast(Translation.T("Nothing selected to paste on"), near);
			return;
		}
		List<EqualsInfo> list2 = new List<EqualsInfo>();
		List<EqualsInfo> list3 = new List<EqualsInfo>();
		List<EqualsInfo> list4 = new List<EqualsInfo>();
		foreach (GuideObject item in list)
		{
			ChangeAmount changeAmount = item.changeAmount;
			if (changeAmount == null)
			{
				continue;
			}
			if (transformClip.hasPos && item.enablePos && changeAmount.pos != transformClip.pos)
			{
				list2.Add(EqInfo(item.dicKey, changeAmount.pos, transformClip.pos));
				changeAmount.pos = transformClip.pos;
			}
			if (transformClip.hasRot && item.enableRot && changeAmount.rot != transformClip.rot)
			{
				list3.Add(EqInfo(item.dicKey, changeAmount.rot, transformClip.rot));
				changeAmount.rot = transformClip.rot;
			}
			if (transformClip.hasScale && item.enableScale && changeAmount.scale != transformClip.scale)
			{
				list4.Add(EqInfo(item.dicKey, changeAmount.scale, transformClip.scale));
				changeAmount.scale = transformClip.scale;
			}
		}
		List<ICommand> list5 = new List<ICommand>();
		if (list2.Count > 0)
		{
			list5.Add((ICommand)(object)new GuideCommand.MoveEqualsCommand(list2.ToArray()));
		}
		if (list3.Count > 0)
		{
			list5.Add((ICommand)(object)new GuideCommand.RotationEqualsCommand(list3.ToArray()));
		}
		if (list4.Count > 0)
		{
			list5.Add((ICommand)(object)new GuideCommand.ScaleEqualsCommand(list4.ToArray()));
		}
		if (list5.Count > 0)
		{
			NodeGesture.Push((list5.Count == 1) ? list5[0] : new CombinedCommand(list5));
		}
		ShowToast(Translation.T("Transform pasted"), near);
	}

	private static EqualsInfo EqInfo(int key, Vector3 oldValue, Vector3 newValue)
	{
		EqualsInfo equalsInfo = new EqualsInfo();
		equalsInfo.dicKey = key;
		equalsInfo.oldValue = oldValue;
		equalsInfo.newValue = newValue;
		return equalsInfo;
	}

	// 2.2: the game's move / rotate / scale handle buttons as small dark icons (the size of the title bar's).
	// x / y = centre from the top left of the parent.
	private Button SmallGizmo(Transform parent, int mode, float x, float y)
	{
		string text = ((mode == 0) ? "gizmo_move" : ((mode == 1) ? "gizmo_rotate" : "gizmo_scale"));
		Button button = IconButton("Gizmo" + mode, parent, Icons.Get(text) ?? UiArt.Gear, new Vector2(0f, 1f), new Vector2(x, 0f - y), 16f);
		SmallIconColours(button);
		((UnityEvent)button.onClick).AddListener((UnityAction)delegate
		{
			SetGizmoMode(mode);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		return button;
	}

	// Icon buttons on the light panel: the icon's own colour is set from outside (GizmoOn / GizmoOff), the button
	// only darkens it on hover and press.
	private static void SmallIconColours(Button b)
	{
		ColorBlock colors = ((Selectable)b).colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
		colors.pressedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
		((Selectable)b).colors = colors;
	}

	// Bottom row of the tools menu, shared by both tabs: the three handle buttons in the middle, the close X right.
	private void BuildToolsBottomRow(RectTransform panel)
	{
		for (int i = 0; i < 3; i++)
		{
			gizmoButtons[i] = SmallGizmo((Transform)panel, i, ToolsWidth / 2f + 26f * (float)(i - 1), ToolsBottomRow);
		}
		toolsCloseButton = IconButton("CloseTools", (Transform)panel, UiArt.Cross, new Vector2(0f, 1f), new Vector2(ToolsWidth - 14f, 0f - ToolsBottomRow), 15f);
		SmallIconColours(toolsCloseButton);
		Tint(toolsCloseButton, GizmoOff);
		((UnityEvent)toolsCloseButton.onClick).AddListener((UnityAction)delegate
		{
			SetTools(false);
			Remember(ToolsKey, false);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
	}

	// centre of the tools menu's bottom row, from its top
	private const float ToolsBottomRow = 442f;
}
