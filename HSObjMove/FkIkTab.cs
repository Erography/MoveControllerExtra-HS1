using System;
using System.Collections.Generic;
using System.Reflection;
using Studio;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;
using IKInfo = Studio.OCIChar.IKInfo;
using BoneGroup = Studio.OIBoneInfo.BoneGroup;

// 2.0-b25: the tools menu's tabs (Copy/Paste, FK & IK) and the FK & IK tab, after the user's sketch.
//  FK    enable bar; Animation Ref. (the game's FK "Anime" button: the animation's pose into FK) and IK Mirror
//        (the game's "reflect IK" button: IK handles onto the pose on screen); per part: on / off (left box) and
//        nodes shown / hidden (right box); hands also pick a hand pattern (< 3 >) and apply it to the FK hand
//        (arrow): the pattern's finger pose goes into the FK hand bones, the FK hand is switched on.
//  IK    enable bar; Animation Ref. (IK handles onto the animation's pose) and FK Mirror (the pose on screen into
//        FK); per part on / off, Collective = all.
//  FK & IK   both on at once (the game turns one off when the other goes on).
//  DragDoll  on / off.
//  Move / Rotate / Scale handles (the game's three gizmo buttons).
// Everything works on all selected characters (or the one being posed); the boxes show the first one.
// The copies are one undo step each.
internal partial class MoveCtrlWindow
{
	private sealed class Bar
	{
		public Button button;

		public Image back;

		public Text title;

		public Text state;

		public Image ring;

		public Image dot;

		public bool on;
	}

	private sealed class HandCopy
	{
		public OCIChar chara;

		public int side;

		public int oldPtn;

		public int frame;
	}

	private const string TabKey = "MoveController.hs1.toolsTab";

	private int toolsTab;

	private Button clipTabButton;

	private Button fkTabButton;

	private RectTransform clipPage;

	private RectTransform fkPage;

	private Bar fkBar;

	private Bar ikBar;

	private Bar fkIkBar;

	private Bar dragDollBar;

	private Button fkAnimButton;

	private Button fkMirrorButton;

	private Button ikAnimButton;

	private Button ikMirrorButton;

	private readonly CheckRow[] fkOnRows = new CheckRow[7];

	private readonly CheckRow[] fkNodeRows = new CheckRow[7];

	// Collective, Body, Right hand, Left hand, Right foot, Left foot
	private readonly CheckRow[] ikRows = new CheckRow[6];

	// activeIK index of each IK row (after Collective)
	private static readonly int[] IkRowIndex = new int[5] { 0, 3, 4, 1, 2 };

	private readonly Button[] handApply = new Button[2];

	private readonly Button[] handPrev = new Button[2];

	private readonly Button[] handNext = new Button[2];

	private readonly Text[] handNum = new Text[2];

	// 2.0-b26: a click on the number opens an input box (like the value lines in the main window)
	private readonly ValueBox[] handBox = new ValueBox[2];

	// the input-popup text colour, for the titles on the dark bars
	private static readonly Color BarText = new Color(0.92f, 0.92f, 0.92f, 1f);

	// picked hand pattern per side (handAnimeCtrl index: 0 = left, 1 = right)
	private readonly int[] handPick = new int[2];

	private OCIChar handPickChar;

	private readonly Button[] gizmoButtons = new Button[3];

	private readonly List<OCIChar> fkAnimCopy = new List<OCIChar>();

	private readonly List<OCIChar> ikAnimCopy = new List<OCIChar>();

	private readonly List<HandCopy> handCopies = new List<HandCopy>();

	private static FieldInfo handAnimatorField;

	// Body | Right hand | Left hand | Neck: the parts the game's FK copies use
	private const BoneGroup FkCopyGroups = (BoneGroup)353;

	// all five IK parts
	private const BoneGroup IkCopyGroups = (BoneGroup)31;

	// ---- tabs ----

	private void BuildTabs(RectTransform panel)
	{
		clipTabButton = Clone(ResetButton, "TabCopyPaste");
		fkTabButton = Clone(ResetButton, "TabFkIk");
		PlaceButton(clipTabButton, (Transform)panel, ToolsWidth / 4f + 1.5f, 13f, ToolsWidth / 2f - 5f, 21f, Translation.T("Copy/Paste"), delegate
		{
			SetTab(0);
		});
		PlaceButton(fkTabButton, (Transform)panel, ToolsWidth * 3f / 4f - 1.5f, 13f, ToolsWidth / 2f - 5f, 21f, Translation.T("Kinematics"), delegate
		{
			SetTab(1);
		});
		SetEnabled(clipTabButton, true);
		SetEnabled(fkTabButton, true);
		clipPage = Page(panel, "CopyPastePage");
		fkPage = Page(panel, "FkIkPage");
		int tab = 0;
		try
		{
			tab = PlayerPrefs.GetInt(TabKey, 0);
		}
		catch (Exception)
		{
		}
		toolsTab = -1;
		SetTab(Mathf.Clamp(tab, 0, 1));
	}

	private RectTransform Page(RectTransform panel, string name)
	{
		RectTransform rectTransform = NewRect(name, (Transform)panel);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		// 2.2-b4: everything on the tabs 2 px higher
		rectTransform.offsetMin = new Vector2(0f, 2f);
		rectTransform.offsetMax = new Vector2(0f, 2f);
		return rectTransform;
	}

	private void SetTab(int tab)
	{
		if (tab == toolsTab)
		{
			return;
		}
		toolsTab = tab;
		if ((Object)(object)clipPage != (Object)null)
		{
			((Component)clipPage).gameObject.SetActive(tab == 0);
		}
		if ((Object)(object)fkPage != (Object)null)
		{
			((Component)fkPage).gameObject.SetActive(tab == 1);
		}
		// the open tab is light, the other one darker
		Tint(clipTabButton, (tab == 0) ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f));
		Tint(fkTabButton, (tab == 1) ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f));
		HideToast();
		try
		{
			PlayerPrefs.SetInt(TabKey, tab);
			PlayerPrefs.Save();
		}
		catch (Exception)
		{
		}
	}

	// ---- FK & IK tab layout ----

	private void BuildFkIk(RectTransform panel)
	{
		// FK
		fkBar = NewBar(panel, "FK", 40f, ToggleFk);
		fkAnimButton = Clone(ResetButton, "FkAnimRef");
		fkMirrorButton = Clone(ResetButton, "FkIkMirror");
		PlaceSmallHalf(fkAnimButton, panel, 0, 62f, Translation.T("Animation Ref."), delegate
		{
			QueueAnimCopy(fkAnimCopy);
		});
		PlaceSmallHalf(fkMirrorButton, panel, 1, 62f, Translation.T("IK Mirror"), IkFromPose);
		ColumnLabel(panel, Translation.T("on"), 15f, 80f);
		// 2.2-b9: 4 to the left
		ColumnLabel(panel, Translation.T("nodes"), ToolsWidth - 19f, 80f);
		string[] array = new string[7] { "Hair", "Neck", "Chest", "Body", "Right hand", "Left hand", "Skirt" };
		for (int i = 0; i < 7; i++)
		{
			int index = i;
			float top = 87f + 18f * (float)i;
			bool flag = i == 4 || i == 5;
			fkOnRows[i] = SmallCheck(panel, array[i], top, 6f, flag ? 100f : 26f, delegate(bool v)
			{
				SetFkPart(index, v);
			});
			fkNodeRows[i] = SmallCheck(panel, "", top, ToolsWidth - 24f, 6f, delegate(bool v)
			{
				SetFkNodes(index, v);
			});
			if (flag)
			{
				HandPicker(panel, (i == 4) ? 1 : 0, top + 9f);
			}
		}
		// IK
		ikBar = NewBar(panel, "IK", 225f, ToggleIk);
		ikAnimButton = Clone(ResetButton, "IkAnimRef");
		ikMirrorButton = Clone(ResetButton, "IkFkMirror");
		PlaceSmallHalf(ikAnimButton, panel, 0, 247f, Translation.T("Animation Ref."), delegate
		{
			QueueAnimCopy(ikAnimCopy);
		});
		PlaceSmallHalf(ikMirrorButton, panel, 1, 247f, Translation.T("FK Mirror"), FkFromPose);
		string[] array2 = new string[6] { "Collective", "Body", "Right hand", "Left hand", "Right foot", "Left foot" };
		for (int j = 0; j < 6; j++)
		{
			int index2 = j;
			ikRows[j] = SmallCheck(panel, array2[j], 262f + 18f * (float)j, 6f, 26f, delegate(bool v)
			{
				SetIkPart(index2, v);
			});
		}
		// 2.2-b3: bars a little higher; Add to Timeline full width under them; the handle buttons moved to the tools
		// menu's bottom row (Crp.cs, shared with the Copy/Paste tab)
		fkIkBar = NewBar(panel, "FK & IK", 380.5f, ToggleFkIk);
		dragDollBar = NewBar(panel, "DragDoll", 402.5f, ToggleDragDoll);
		BuildTimelineButton(panel);
	}

	// 2.1: also used by the horizontal window (mode 0 = move, 1 = rotate, 2 = scale; centre at x / y from the top left)
	private Button GizmoButton(Transform panel, int mode, float x, float y)
	{
		string icon = ((mode == 0) ? "gizmo_move" : ((mode == 1) ? "gizmo_rotate" : "gizmo_scale"));
		string label = ((mode == 0) ? "Move" : ((mode == 1) ? "Rotate" : "Scale"));
		Button button = Clone(ResetButton, "Gizmo" + label);
		PlaceButton(button, panel, x, y, 30f, 28f, "", delegate
		{
			SetGizmoMode(mode);
		});
		if (!SetIcon(button, icon, new Vector2(24f, 22f)))
		{
			SetLabel(button, Translation.T(label));
		}
		SetEnabled(button, true);
		return button;
	}

	// The button of the handles in use is light (from Update).
	private void UpdateGizmoButtons()
	{
		if (!IsVisible)
		{
			return;
		}
		int num = (Singleton<GuideObjectManager>.IsInstance() ? Singleton<GuideObjectManager>.Instance.mode : (-1));
		for (int i = 0; i < 3; i++)
		{
			Color color = ((i == num) ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f));
			// 2.2-b3: small dark icons (Crp.cs)
			color = ((i == num) ? GizmoOn : GizmoOff);
			if (toolsOpen)
			{
				Tint(gizmoButtons[i], color);
			}
			// 2.2-b5: in the window or the tray, in both layouts
			Tint(mainGizmoButtons[i], color);
		}
	}

	// A dark bar: title on the left, "enable" and a round switch on the right; a click toggles it.
	private Bar NewBar(RectTransform panel, string title, float y, Action onClick)
	{
		Bar bar = new Bar();
		RectTransform rectTransform = NewRect(title + "Bar", (Transform)panel, typeof(CanvasRenderer), typeof(Image), typeof(Button));
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = new Vector2(0f, 0f - y);
		rectTransform.sizeDelta = new Vector2(-8f, 20f);
		bar.back = ((Component)rectTransform).GetComponent<Image>();
		bar.back.sprite = UiArt.RoundBox;
		bar.back.type = (Image.Type)1;
		((Graphic)bar.back).color = new Color(0.24f, 0.24f, 0.27f, 0.95f);
		((Graphic)bar.back).raycastTarget = true;
		bar.button = ((Component)rectTransform).GetComponent<Button>();
		((Selectable)bar.button).targetGraphic = (Graphic)(object)bar.back;
		ColorBlock colors = ((Selectable)bar.button).colors;
		colors.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
		colors.highlightedColor = Color.white;
		colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
		colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);
		colors.fadeDuration = 0.05f;
		((Selectable)bar.button).colors = colors;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)bar.button).navigation = navigation;
		bar.title = NewText("Title", (Transform)rectTransform, Translation.T(title), 13, (TextAnchor)3);
		bar.title.fontStyle = (FontStyle)1;
		((Graphic)bar.title).color = BarText;
		RectTransform rectTransform2 = ((Graphic)bar.title).rectTransform;
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = new Vector2(0.55f, 1f);
		rectTransform2.offsetMin = new Vector2(8f, 0f);
		rectTransform2.offsetMax = Vector2.zero;
		bar.state = NewText("Enable", (Transform)rectTransform, Translation.T("enable:"), 12, (TextAnchor)5);
		((Graphic)bar.state).color = BarText;
		RectTransform rectTransform3 = ((Graphic)bar.state).rectTransform;
		rectTransform3.anchorMin = new Vector2(0.45f, 0f);
		rectTransform3.anchorMax = Vector2.one;
		rectTransform3.offsetMin = Vector2.zero;
		rectTransform3.offsetMax = new Vector2(-24f, 0f);
		bar.ring = NewImage("Ring", (Transform)rectTransform, UiArt.Circle, BarText);
		SetRect(((Graphic)bar.ring).rectTransform, new Vector2(1f, 0.5f), new Vector2(-13f, 0f), new Vector2(13f, 13f));
		bar.dot = NewImage("Dot", (Transform)rectTransform, UiArt.Dot, new Color(0.55f, 0.9f, 0.45f, 1f));
		SetRect(((Graphic)bar.dot).rectTransform, new Vector2(1f, 0.5f), new Vector2(-13f, 0f), new Vector2(8f, 8f));
		((Behaviour)bar.dot).enabled = false;
		((UnityEvent)bar.button.onClick).AddListener((UnityAction)delegate
		{
			if (!Busy && ((Selectable)bar.button).interactable)
			{
				onClick();
			}
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		return bar;
	}

	private void SetBar(Bar bar, bool enabled, bool on)
	{
		if (bar == null)
		{
			return;
		}
		if (((Selectable)bar.button).interactable != enabled)
		{
			((Selectable)bar.button).interactable = enabled;
			Color color = (enabled ? BarText : new Color(BarText.r, BarText.g, BarText.b, 0.4f));
			((Graphic)bar.title).color = color;
			((Graphic)bar.state).color = color;
			((Graphic)bar.ring).color = color;
		}
		on = on && enabled;
		if (bar.on != on || ((Behaviour)bar.dot).enabled != on)
		{
			bar.on = on;
			((Behaviour)bar.dot).enabled = on;
		}
	}

	private void PlaceSmallHalf(Button b, RectTransform panel, int col, float y, string label, UnityAction onClick)
	{
		PlaceButton(b, (Transform)panel, (col == 0) ? 52f : (ToolsWidth - 52f), y, 93f, 21f, label, onClick);
	}

	private void ColumnLabel(RectTransform panel, string text, float x, float y)
	{
		Text text2 = NewText("Column", (Transform)panel, text, 10, (TextAnchor)4);
		text2.resizeTextForBestFit = false;
		((Graphic)text2).color = TextOn;
		SetRect(((Graphic)text2).rectTransform, new Vector2(0f, 1f), new Vector2(x, 0f - y), new Vector2(36f, 12f));
	}

	// A check box row from `left` to `right` units from the panel's edges, 18 tall; an empty label = box only.
	private CheckRow SmallCheck(RectTransform panel, string label, float top, float left, float right, Action<bool> changed)
	{
		CheckRow checkRow = CheckBox(panel, (label == "") ? "" : Translation.T(label), top, false, changed);
		RectTransform rectTransform = (RectTransform)((Component)checkRow.button).transform;
		rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 18f);
		rectTransform.offsetMin = new Vector2(left, rectTransform.offsetMin.y);
		rectTransform.offsetMax = new Vector2(0f - right, rectTransform.offsetMax.y);
		checkRow.label.fontSize = 13;
		checkRow.label.resizeTextMaxSize = 13;
		ShrinkRow(checkRow);
		return checkRow;
	}

	// 2.0-b26: a check box row only as wide as its box and label, so the empty space after the label drags the
	// window (a click on a button never reaches the window's drag handler).
	private void ShrinkRow(CheckRow row)
	{
		if (row == null || (Object)(object)row.label == (Object)null || string.IsNullOrEmpty(row.label.text))
		{
			return;
		}
		RectTransform rectTransform = (RectTransform)((Component)row.button).transform;
		float num = ToolsWidth * (rectTransform.anchorMax.x - rectTransform.anchorMin.x);
		float num2 = 24f + row.label.preferredWidth + 6f;
		if (num2 < num - rectTransform.offsetMin.x + rectTransform.offsetMax.x)
		{
			rectTransform.offsetMax = new Vector2(rectTransform.offsetMin.x + num2 - num, rectTransform.offsetMax.y);
		}
	}

	private void SetRow(CheckRow row, bool enabled, bool value)
	{
		if (row == null)
		{
			return;
		}
		if (row.value != value)
		{
			row.value = value;
			((Behaviour)row.tick).enabled = value;
		}
		if (row.enabled != enabled)
		{
			row.enabled = enabled;
			((Selectable)row.button).interactable = enabled;
			((Graphic)row.label).color = (enabled ? TextOn : TextOff);
			((Graphic)row.box).color = (enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f));
			((Graphic)row.tick).color = new Color(TextOn.r, TextOn.g, TextOn.b, enabled ? 1f : 0.45f);
		}
	}

	// apply arrow, <, pattern number, > (centre y = y)
	private void HandPicker(RectTransform panel, int side, float y)
	{
		handApply[side] = Clone(ResetButton, "HandApply" + side);
		handPrev[side] = Clone(ResetButton, "HandPrev" + side);
		handNext[side] = Clone(ResetButton, "HandNext" + side);
		PlaceButton(handApply[side], (Transform)panel, 114f, y, 18f, 16f, "", delegate
		{
			ApplyHand(side);
		});
		PlaceButton(handPrev[side], (Transform)panel, 135f, y, 16f, 16f, "", delegate
		{
			StepHand(side, -1);
		});
		PlaceButton(handNext[side], (Transform)panel, 171f, y, 16f, 16f, "", delegate
		{
			StepHand(side, 1);
		});
		ArrowIcon(handApply[side], UiArt.TriLeft);
		ArrowIcon(handPrev[side], UiArt.ChevLeft);
		ArrowIcon(handNext[side], UiArt.ChevRight);
		// 2.0-b26: the number is a button: a click opens an input box
		RectTransform rectTransform = NewRect("HandPattern" + side, (Transform)panel, typeof(CanvasRenderer), typeof(Image), typeof(Button));
		SetRect(rectTransform, new Vector2(0f, 1f), new Vector2(153f, 0f - y), new Vector2(20f, 16f));
		Image component = ((Component)rectTransform).GetComponent<Image>();
		((Graphic)component).color = new Color(1f, 1f, 1f, 0f);
		((Graphic)component).raycastTarget = true;
		Button component2 = ((Component)rectTransform).GetComponent<Button>();
		((Selectable)component2).transition = (Selectable.Transition)0;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)component2).navigation = navigation;
		handNum[side] = NewText("Number", (Transform)rectTransform, "0", 13, (TextAnchor)4);
		handNum[side].resizeTextForBestFit = false;
		RectTransform rectTransform2 = ((Graphic)handNum[side]).rectTransform;
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = Vector2.zero;
		rectTransform2.offsetMax = Vector2.zero;
		ValueBox valueBox = new ValueBox();
		valueBox.button = component2;
		valueBox.kind = ValueKind.AnimSpeed;
		valueBox.axes = new int[1];
		valueBox.texts = new Text[0];
		valueBox.shown = new string[0];
		valueBox.raw = new string[0];
		valueBox.editPos = Vector2.zero;
		valueBox.editSize = new Vector2(40f, 24f);
		valueBox.integer = true;
		valueBox.read = () => (float)handPick[side];
		valueBox.apply = delegate(float v)
		{
			SetHandPick(side, Mathf.RoundToInt(v));
		};
		handBox[side] = valueBox;
		((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
		{
			if (!Busy)
			{
				OpenEditor(handBox[side]);
			}
		});
	}

	private void ArrowIcon(Button b, Sprite sprite)
	{
		Text text = MainText(b);
		if ((Object)(object)text != (Object)null)
		{
			((Component)text).gameObject.SetActive(false);
		}
		Image image = NewImage("Icon", ((Component)b).transform, sprite, TextOn);
		SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f));
		AddExtra(b, (Graphic)(object)image);
	}

	// ---- state, every frame while the tab is open ----

	private void UpdateFkIk()
	{
		if (!toolsOpen || toolsTab != 1 || (Object)(object)fkPage == (Object)null)
		{
			return;
		}
		OCIChar oCIChar = CharSource();
		bool flag = oCIChar != null && oCIChar.oiCharInfo != null;
		OICharInfo oICharInfo = (flag ? oCIChar.oiCharInfo : null);
		SetBar(fkBar, flag, flag && oICharInfo.enableFK);
		SetEnabled(fkAnimButton, flag);
		SetEnabled(fkMirrorButton, flag && oICharInfo.enableFK);
		for (int i = 0; i < 7; i++)
		{
			bool flag2 = flag && i < oICharInfo.activeFK.Length;
			SetRow(fkOnRows[i], flag2, flag2 && oICharInfo.activeFK[i]);
			SetRow(fkNodeRows[i], flag2, flag2 && NodesShown(oCIChar, FKCtrl.parts[i]));
		}
		if (oCIChar != handPickChar)
		{
			handPickChar = oCIChar;
			for (int j = 0; j < 2; j++)
			{
				handPick[j] = ((flag && oICharInfo.handPtn != null && j < oICharInfo.handPtn.Length) ? oICharInfo.handPtn[j] : 0);
				ShowHandPick(j);
			}
		}
		for (int k = 0; k < 2; k++)
		{
			// 2.0-b26: FK hand off: the number follows the game's hand pattern (also when it is changed there)
			if (flag && editBox != handBox[k] && !HandFkOn(oCIChar, k) && oICharInfo.handPtn != null && k < oICharInfo.handPtn.Length && handPick[k] != oICharInfo.handPtn[k])
			{
				handPick[k] = oICharInfo.handPtn[k];
				ShowHandPick(k);
			}
			if ((Object)(object)handNum[k] != (Object)null)
			{
				Button componentInParent = ((Component)handNum[k]).GetComponentInParent<Button>();
				if ((Object)(object)componentInParent != (Object)null)
				{
					((Selectable)componentInParent).interactable = flag;
				}
			}
			SetEnabled(handApply[k], flag);
			SetEnabled(handPrev[k], flag);
			SetEnabled(handNext[k], flag);
			if ((Object)(object)handNum[k] != (Object)null)
			{
				((Graphic)handNum[k]).color = (flag ? TextOn : TextOff);
			}
		}
		SetBar(ikBar, flag, flag && oICharInfo.enableIK);
		SetEnabled(ikAnimButton, flag);
		SetEnabled(ikMirrorButton, flag && oICharInfo.enableIK);
		bool flag3 = flag;
		for (int l = 0; l < IkRowIndex.Length; l++)
		{
			bool flag4 = flag && IkRowIndex[l] < oICharInfo.activeIK.Length && oICharInfo.activeIK[IkRowIndex[l]];
			SetRow(ikRows[l + 1], flag, flag4);
			flag3 = flag3 && flag4;
		}
		SetRow(ikRows[0], flag, flag3);
		SetBar(fkIkBar, flag, flag && oICharInfo.enableFK && oICharInfo.enableIK);
		bool available = DragDollBridge.Available;
		SetBar(dragDollBar, flag && available, flag && available && DragDollBridge.IsActive(oCIChar));
	}

	private static bool NodesShown(OCIChar c, BoneGroup group)
	{
		if (c == null || c.listBones == null)
		{
			return false;
		}
		foreach (BoneInfo listBone in c.listBones)
		{
			if (listBone != null && (Object)(object)listBone.guideObject != (Object)null && (listBone.boneGroup & group) != 0 && listBone.guideObject.visible)
			{
				return true;
			}
		}
		return false;
	}

	// ---- FK / IK switches ----

	private void ToggleFk()
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null)
		{
			return;
		}
		bool flag = !oCIChar.oiCharInfo.enableFK;
		foreach (OCIChar item in CharTargets())
		{
			Try(delegate
			{
				item.ActiveKinematicMode(OICharInfo.KinematicMode.FK, flag, false);
			});
		}
		RefreshCharPanels();
	}

	private void ToggleIk()
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null)
		{
			return;
		}
		bool flag = !oCIChar.oiCharInfo.enableIK;
		foreach (OCIChar item in CharTargets())
		{
			Try(delegate
			{
				item.ActiveKinematicMode(OICharInfo.KinematicMode.IK, flag, false);
			});
		}
		RefreshCharPanels();
	}

	// FK and IK both on: IK on (the game then turns FK off), then FK on again by hand, with its parts as they were.
	// Off: FK goes off, IK stays.
	private void ToggleFkIk()
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null)
		{
			return;
		}
		bool flag = !(oCIChar.oiCharInfo.enableFK && oCIChar.oiCharInfo.enableIK);
		foreach (OCIChar item in CharTargets())
		{
			Try(delegate
			{
				if (!flag)
				{
					item.ActiveKinematicMode(OICharInfo.KinematicMode.FK, false, false);
					return;
				}
				bool[] array = (bool[])item.oiCharInfo.activeFK.Clone();
				item.ActiveKinematicMode(OICharInfo.KinematicMode.IK, true, false);
				((Behaviour)item.fkCtrl).enabled = true;
				item.oiCharInfo.enableFK = true;
				for (int i = 0; i < array.Length && i < FKCtrl.parts.Length; i++)
				{
					item.ActiveFK(FKCtrl.parts[i], array[i], true);
				}
			});
		}
		RefreshCharPanels();
	}

	private void ToggleDragDoll()
	{
		foreach (OCIChar item in CharTargets())
		{
			DragDollBridge.Toggle(item);
		}
		RefreshCharPanels();
	}

	private void SetFkPart(int index, bool on)
	{
		foreach (OCIChar item in CharTargets())
		{
			Try(delegate
			{
				item.ActiveFK(FKCtrl.parts[index], on, false);
			});
		}
		RefreshCharPanels();
	}

	private void SetFkNodes(int index, bool shown)
	{
		BoneGroup group = FKCtrl.parts[index];
		foreach (OCIChar item in CharTargets())
		{
			if (item.listBones == null)
			{
				continue;
			}
			foreach (BoneInfo listBone in item.listBones)
			{
				if (listBone != null && (Object)(object)listBone.guideObject != (Object)null && (listBone.boneGroup & group) != 0)
				{
					listBone.guideObject.visible = shown;
				}
			}
		}
	}

	// row 0 = Collective (all five parts)
	private void SetIkPart(int row, bool on)
	{
		foreach (OCIChar item in CharTargets())
		{
			Try(delegate
			{
				if (row == 0)
				{
					for (int i = 0; i < 5; i++)
					{
						item.ActiveIK((BoneGroup)(1 << i), on, false);
					}
				}
				else
				{
					item.ActiveIK((BoneGroup)(1 << IkRowIndex[row - 1]), on, false);
				}
			});
		}
		RefreshCharPanels();
	}

	private void SetGizmoMode(int mode)
	{
		try
		{
			StudioScene studioScene = Object.FindObjectOfType<StudioScene>();
			if ((Object)(object)studioScene != (Object)null)
			{
				studioScene.OnClickMode(mode);
			}
			else
			{
				Singleton<GuideObjectManager>.Instance.mode = mode;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] handle mode: " + ex.Message));
		}
	}

	private static void Try(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] FK & IK: " + ex.Message));
		}
	}

	// ---- copies (undo: the FK rotations / IK handles that changed) ----

	private static void SnapFk(OCIChar c, Dictionary<ChangeAmount, Vector3> rot)
	{
		if (c.listBones == null)
		{
			return;
		}
		foreach (BoneInfo listBone in c.listBones)
		{
			if (listBone != null && (Object)(object)listBone.guideObject != (Object)null && listBone.guideObject.changeAmount != null)
			{
				rot[listBone.guideObject.changeAmount] = listBone.guideObject.changeAmount.rot;
			}
		}
	}

	private static void SnapIk(OCIChar c, Dictionary<ChangeAmount, Vector3> pos, Dictionary<ChangeAmount, Vector3> rot)
	{
		if (c.listIKTarget == null)
		{
			return;
		}
		foreach (IKInfo item in c.listIKTarget)
		{
			if (item != null && (Object)(object)item.guideObject != (Object)null && item.guideObject.changeAmount != null)
			{
				pos[item.guideObject.changeAmount] = item.guideObject.changeAmount.pos;
				rot[item.guideObject.changeAmount] = item.guideObject.changeAmount.rot;
			}
		}
	}

	private static void AddChanges(List<AmountCommand.Item> list, Dictionary<ChangeAmount, Vector3> before, int field)
	{
		foreach (KeyValuePair<ChangeAmount, Vector3> item in before)
		{
			Vector3 val = ((field == 0) ? item.Key.pos : item.Key.rot);
			list.Add(new AmountCommand.Item(item.Key, field, item.Value, val));
		}
	}

	// IK Mirror (FK part): the IK handles move onto the pose on screen (the game's "reflect IK").
	private void IkFromPose()
	{
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		foreach (OCIChar item in CharTargets())
		{
			Dictionary<ChangeAmount, Vector3> dictionary = new Dictionary<ChangeAmount, Vector3>();
			Dictionary<ChangeAmount, Vector3> dictionary2 = new Dictionary<ChangeAmount, Vector3>();
			SnapIk(item, dictionary, dictionary2);
			Try(delegate
			{
				item.ikCtrl.CopyBone(IkCopyGroups);
			});
			AddChanges(list, dictionary, 0);
			AddChanges(list, dictionary2, 1);
		}
		NodeGesture.Push(AmountCommand.Of(list));
		ShowToast(Translation.T("IK handles moved to the pose"), fkMirrorButton);
	}

	// FK Mirror (IK part): the pose on screen goes into FK (the game's "reflect FK").
	private void FkFromPose()
	{
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		foreach (OCIChar item in CharTargets())
		{
			Dictionary<ChangeAmount, Vector3> dictionary = new Dictionary<ChangeAmount, Vector3>();
			SnapFk(item, dictionary);
			Try(delegate
			{
				item.fkCtrl.CopyBone(FkCopyGroups);
			});
			AddChanges(list, dictionary, 1);
		}
		NodeGesture.Push(AmountCommand.Of(list));
		ShowToast(Translation.T("Pose copied to FK"), ikMirrorButton);
	}

	// Animation Ref.: done in LateUpdate, like the game, right after the animation has been evaluated again.
	private void QueueAnimCopy(List<OCIChar> queue)
	{
		foreach (OCIChar item in CharTargets())
		{
			if (!queue.Contains(item))
			{
				queue.Add(item);
			}
		}
	}

	private void StepHand(int side, int add)
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null || oCIChar.handAnimeCtrl == null || side >= oCIChar.handAnimeCtrl.Length || (Object)(object)oCIChar.handAnimeCtrl[side] == (Object)null)
		{
			return;
		}
		int max = oCIChar.handAnimeCtrl[side].max;
		if (max <= 0)
		{
			return;
		}
		int num = handPick[side] + add;
		SetHandPick(side, (num < 0) ? (max - 1) : (num % max));
	}

	// 2.0-b26: like the game's hand pattern chooser: a character whose FK hand is off shows the pattern at once;
	// with the FK hand on, the arrow applies it.
	private void SetHandPick(int side, int ptn)
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null || oCIChar.handAnimeCtrl == null || side >= oCIChar.handAnimeCtrl.Length || (Object)(object)oCIChar.handAnimeCtrl[side] == (Object)null)
		{
			return;
		}
		int max = oCIChar.handAnimeCtrl[side].max;
		handPick[side] = ((max > 0) ? Mathf.Clamp(ptn, 0, max - 1) : 0);
		ShowHandPick(side);
		bool flag = false;
		foreach (OCIChar item in CharTargets())
		{
			if (!HandFkOn(item, side) && item.handAnimeCtrl != null && side < item.handAnimeCtrl.Length && item.oiCharInfo.handPtn[side] != handPick[side])
			{
				Try(delegate
				{
					item.ChangeHandAnime(side, handPick[side]);
				});
				flag = true;
			}
		}
		if (flag)
		{
			RefreshCharPanels();
		}
	}

	// the FK hand of this side (handAnimeCtrl 0 = left, 1 = right) is on and FK is on
	private static bool HandFkOn(OCIChar c, int side)
	{
		if (c == null || c.oiCharInfo == null || !c.oiCharInfo.enableFK)
		{
			return false;
		}
		int num = Array.IndexOf(FKCtrl.parts, (side == 1) ? BoneGroup.RightHand : BoneGroup.LeftHand);
		return num >= 0 && num < c.oiCharInfo.activeFK.Length && c.oiCharInfo.activeFK[num];
	}

	private void ShowHandPick(int side)
	{
		if ((Object)(object)handNum[side] != (Object)null)
		{
			handNum[side].text = handPick[side].ToString();
		}
	}

	// The picked pattern's finger pose goes into the FK hand (next LateUpdate); the FK hand is switched on and the
	// hand pattern goes back to what it was.
	private void ApplyHand(int side)
	{
		foreach (OCIChar item in CharTargets())
		{
			if (item.handAnimeCtrl == null || side >= item.handAnimeCtrl.Length || (Object)(object)item.handAnimeCtrl[side] == (Object)null)
			{
				continue;
			}
			handCopies.RemoveAll((HandCopy h) => h.chara == item && h.side == side);
			HandCopy handCopy = new HandCopy();
			handCopy.chara = item;
			handCopy.side = side;
			handCopy.oldPtn = item.oiCharInfo.handPtn[side];
			handCopy.frame = Time.frameCount;
			HandCopy copy = handCopy;
			Try(delegate
			{
				item.ChangeHandAnime(side, handPick[side]);
			});
			handCopies.Add(copy);
		}
	}

	// 2.0-b29: characters that follow another one through the Animation Retargeter: their pose is copied just
	// before the frame is drawn (after the Retargeter has placed the bones), with no new animation evaluation
	// (that would give the character's own animation), like the game's own button.
	private readonly List<OCIChar> fkRenderCopy = new List<OCIChar>();

	private readonly List<OCIChar> ikRenderCopy = new List<OCIChar>();

	private void MoveRetargeted(List<OCIChar> from, List<OCIChar> to)
	{
		for (int num = from.Count - 1; num >= 0; num--)
		{
			if (RetargetBridge.IsTarget(from[num]))
			{
				if (!to.Contains(from[num]))
				{
					to.Add(from[num]);
				}
				from.RemoveAt(num);
			}
		}
	}

	// From willRenderCanvases.
	private void RunRenderCopies()
	{
		if (fkRenderCopy.Count == 0 && ikRenderCopy.Count == 0)
		{
			return;
		}
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		bool flag = fkRenderCopy.Count > 0;
		foreach (OCIChar item in fkRenderCopy)
		{
			if (item == null || (Object)(object)item.charInfo == (Object)null)
			{
				continue;
			}
			Dictionary<ChangeAmount, Vector3> dictionary = new Dictionary<ChangeAmount, Vector3>();
			SnapFk(item, dictionary);
			Try(delegate
			{
				item.fkCtrl.CopyBone(FkCopyGroups);
			});
			AddChanges(list, dictionary, 1);
		}
		fkRenderCopy.Clear();
		foreach (OCIChar item2 in ikRenderCopy)
		{
			if (item2 == null || (Object)(object)item2.charInfo == (Object)null)
			{
				continue;
			}
			Dictionary<ChangeAmount, Vector3> dictionary2 = new Dictionary<ChangeAmount, Vector3>();
			Dictionary<ChangeAmount, Vector3> dictionary3 = new Dictionary<ChangeAmount, Vector3>();
			SnapIk(item2, dictionary2, dictionary3);
			Try(delegate
			{
				item2.ikCtrl.CopyBone(IkCopyGroups);
			});
			AddChanges(list, dictionary2, 0);
			AddChanges(list, dictionary3, 1);
		}
		ikRenderCopy.Clear();
		NodeGesture.Push(AmountCommand.Of(list));
		RefreshCharPanels();
		ShowToast(flag ? Translation.T("Animation pose copied to FK") : Translation.T("IK handles moved to the animation pose"), flag ? fkAnimButton : ikAnimButton);
	}

	// From LateUpdate.
	private void RunPendingCopies()
	{
		if (fkAnimCopy.Count == 0 && ikAnimCopy.Count == 0 && handCopies.Count == 0)
		{
			return;
		}
		MoveRetargeted(fkAnimCopy, fkRenderCopy);
		MoveRetargeted(ikAnimCopy, ikRenderCopy);
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		foreach (OCIChar item in fkAnimCopy)
		{
			if (item == null || (Object)(object)item.charInfo == (Object)null)
			{
				continue;
			}
			Dictionary<ChangeAmount, Vector3> dictionary = new Dictionary<ChangeAmount, Vector3>();
			SnapFk(item, dictionary);
			Try(delegate
			{
				EvaluateAnimation(item, true);
				item.fkCtrl.CopyBone(FkCopyGroups);
			});
			AddChanges(list, dictionary, 1);
		}
		bool flag = fkAnimCopy.Count > 0;
		fkAnimCopy.Clear();
		foreach (OCIChar item2 in ikAnimCopy)
		{
			if (item2 == null || (Object)(object)item2.charInfo == (Object)null)
			{
				continue;
			}
			Dictionary<ChangeAmount, Vector3> dictionary2 = new Dictionary<ChangeAmount, Vector3>();
			Dictionary<ChangeAmount, Vector3> dictionary3 = new Dictionary<ChangeAmount, Vector3>();
			SnapIk(item2, dictionary2, dictionary3);
			Try(delegate
			{
				EvaluateAnimation(item2, false);
				item2.ikCtrl.CopyBone(IkCopyGroups);
			});
			AddChanges(list, dictionary2, 0);
			AddChanges(list, dictionary3, 1);
		}
		bool flag2 = ikAnimCopy.Count > 0;
		ikAnimCopy.Clear();
		bool flag3 = false;
		for (int num = handCopies.Count - 1; num >= 0; num--)
		{
			HandCopy copy = handCopies[num];
			// the pattern was loaded during Update; its animator is evaluated here
			if (Time.frameCount < copy.frame)
			{
				continue;
			}
			handCopies.RemoveAt(num);
			OCIChar chara = copy.chara;
			if (chara == null || (Object)(object)chara.charInfo == (Object)null)
			{
				continue;
			}
			flag3 = true;
			Dictionary<ChangeAmount, Vector3> dictionary4 = new Dictionary<ChangeAmount, Vector3>();
			SnapFk(chara, dictionary4);
			BoneGroup group = ((copy.side == 1) ? BoneGroup.RightHand : BoneGroup.LeftHand);
			int fkIndex = Array.IndexOf(FKCtrl.parts, group);
			Try(delegate
			{
				HandAnimeCtrl handAnimeCtrl = chara.handAnimeCtrl[copy.side];
				if (((Behaviour)handAnimeCtrl).enabled)
				{
					Animator handAnimator = HandAnimator(handAnimeCtrl);
					if ((Object)(object)handAnimator != (Object)null)
					{
						handAnimator.Update(0f);
					}
					// the pattern's finger rotations onto the hand bones (what the game does every LateUpdate)
					handAnimeCtrl.LateUpdate();
				}
				else
				{
					EvaluateAnimation(chara, false);
				}
				chara.fkCtrl.CopyBone(group);
				if (fkIndex >= 0 && fkIndex < chara.oiCharInfo.activeFK.Length && !chara.oiCharInfo.activeFK[fkIndex])
				{
					chara.ActiveFK(group, true, false);
				}
				if (chara.oiCharInfo.handPtn[copy.side] != copy.oldPtn)
				{
					chara.ChangeHandAnime(copy.side, copy.oldPtn);
				}
			});
			AddChanges(list, dictionary4, 1);
		}
		NodeGesture.Push(AmountCommand.Of(list));
		if (flag || flag2 || flag3)
		{
			RefreshCharPanels();
		}
		if (flag)
		{
			ShowToast(Translation.T("Animation pose copied to FK"), fkAnimButton);
		}
		else if (flag2)
		{
			ShowToast(Translation.T("IK handles moved to the animation pose"), ikAnimButton);
		}
		else if (flag3)
		{
			ShowToast(Translation.T("Hand pattern copied to FK"), null);
		}
	}

	// The animation's pose on the bones now (FK / IK may already have changed them this frame); with hands, the
	// hand patterns on top, as the game shows them.
	private static void EvaluateAnimation(OCIChar c, bool hands)
	{
		try
		{
			if ((Object)(object)c.charAnimeCtrl != (Object)null && (Object)(object)c.charAnimeCtrl.animator != (Object)null)
			{
				c.charAnimeCtrl.animator.Update(0f);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] animation evaluate: " + ex.Message));
		}
		if (!hands || c.handAnimeCtrl == null)
		{
			return;
		}
		HandAnimeCtrl[] handAnimeCtrl = c.handAnimeCtrl;
		foreach (HandAnimeCtrl val in handAnimeCtrl)
		{
			if ((Object)(object)val != (Object)null && ((Behaviour)val).enabled)
			{
				try
				{
					val.LateUpdate();
				}
				catch (Exception)
				{
				}
			}
		}
	}

	private static Animator HandAnimator(HandAnimeCtrl ctrl)
	{
		try
		{
			if (handAnimatorField == null)
			{
				handAnimatorField = typeof(HandAnimeCtrl).GetField("animator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			return (handAnimatorField == null) ? null : (handAnimatorField.GetValue(ctrl) as Animator);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
