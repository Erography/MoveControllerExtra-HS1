using System;
using System.Collections.Generic;
using System.Globalization;
using IllusionPlugin;
using UILib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// 2.1: the horizontal main window (settings: Horizontal window) and the tools menu that can be dragged and docked.
//
//  Horizontal window, after the user's sketch: two rows of the same boxes. Left: title bar (X and i on the left,
//  wrench and gear on the right), the two sliders, the game's move / rotate / scale handle buttons. Right: Counter,
//  Select / Add Opposite, Copy / Paste Camera. The vertical window is built first, as before; what the horizontal
//  one moves is noted down then and put back when the setting is switched off.
//
//  Tools menu: dragged by its empty space. Close to the main window it docks (it then moves with the window),
//  anywhere else it stays where it is on the screen. A left-click and a right-click on the wrench each have their
//  own place, and so does each layout; all are kept in modprefs.ini.
internal partial class MoveCtrlWindow
{
	// the vertical window (and the settings, the info window)
	private const float VerticalWidth = 201.6f + GridLeft;

	// horizontal window: the part left of the boxes, and its size (14 columns of boxes, two of small buttons)
	private const float HLeftWidth = 176f;

	private const float HGridX = GridLeft + HLeftWidth;

	private const float HWidth = HGridX + 700f + SmallSize * 2f + GridLeft;

	private const float HHeight = 100f + GridLeft * 2f;

	// the space between the window and what is docked to it
	private const float DockGap = 3f;

	// the tools menu docks (and lines up with an edge) within this many pixels
	private const float DockPixels = 22f;

	private const string ToolsRightKey = "MoveController.hs1.toolsRightClick";

	private bool horizontal;

	private CheckRow horizontalRow;

	private Image bottomLine;

	private RectTransform[] speedRow;

	private RectTransform[] sizeRow;

	private RectTransform titleBar;

	private Text titleText;

	// 2.2-b3: the vertical window's title (the horizontal one shows "Move")
	private string titleFull = "Move Controller";

	private readonly Button[] mainGizmoButtons = new Button[3];

	private bool shrunk;

	private sealed class RectState
	{
		public RectTransform rt;

		public Vector2 anchorMin;

		public Vector2 anchorMax;

		public Vector2 pivot;

		public Vector2 position;

		public Vector2 size;

		public RectState(RectTransform rt)
		{
			this.rt = rt;
			anchorMin = rt.anchorMin;
			anchorMax = rt.anchorMax;
			pivot = rt.pivot;
			position = rt.anchoredPosition;
			size = rt.sizeDelta;
		}

		public void Restore()
		{
			if ((Object)(object)rt != (Object)null)
			{
				rt.anchorMin = anchorMin;
				rt.anchorMax = anchorMax;
				rt.pivot = pivot;
				rt.sizeDelta = size;
				rt.anchoredPosition = position;
			}
		}
	}

	private readonly List<RectState> verticalRects = new List<RectState>();

	private int titleSize = 14;

	// The name of a setting that each layout has for itself.
	private string LayoutKey(string key)
	{
		return horizontal ? (key + "Horizontal") : key;
	}

	// ---- horizontal window ----

	// From SpawnGUI, when the vertical window is complete.
	private void InitLayout()
	{
		Transform val = ((Transform)movePanel).Find("Panel");
		titleBar = val as RectTransform;
		Transform val2 = ((Transform)movePanel).Find("Text");
		titleText = (((Object)(object)val2 != (Object)null) ? ((Component)val2).GetComponent<Text>() : null);
		if ((Object)(object)titleText != (Object)null)
		{
			titleSize = titleText.fontSize;
			// 2.2-b4: "Move" in both layouts, centred
			titleText.text = "Move";
			titleFull = titleText.text;
		}
		foreach (Button button in new Button[28]
		{
			Move2CamButton, ResetButton, XZMoveButton, YMoveButton, OrbitButton, XRotButton, YRotButton, ZRotButton, AnimControlButton, TiltButton,
			FovButton, LookButton, NodeXZButton, IkXButton, IkYButton, IkZButton, FreeRotateButton, FkXButton, FkYButton, FkZButton,
			ScaleAllButton, ScaleXButton, ScaleYButton, ScaleZButton, CopyCamButton, PasteCamButton, CounterButton, SelectOppButton
		})
		{
			Note((RectTransform)((Component)button).transform);
		}
		Note((RectTransform)((Component)AddOppButton).transform);
		Note((RectTransform)((Component)GearButton).transform);
		Note((RectTransform)((Component)ToolsButton).transform);
		Note((RectTransform)((Component)InfoButton).transform);
		Note((RectTransform)((Component)CloseButton).transform);
		// 2.2-b3
		Note((RectTransform)((Component)CrpButton).transform);
		Note((RectTransform)((Component)PencilButton).transform);
		Note(titleBar);
		Note(((Object)(object)titleText != (Object)null) ? ((Graphic)titleText).rectTransform : null);
		Note(orbitMenu);
		foreach (RectTransform item in speedRow)
		{
			Note(item);
		}
		foreach (RectTransform item2 in sizeRow)
		{
			Note(item2);
		}
		LoadToolsPlaces();
		// 2.2-b5: customizable layouts (EditLayout.cs), set up while the window is still in its built vertical state
		InitEditLayout();
		if (Hs1Settings.Horizontal)
		{
			ApplyLayout(true);
		}
		else
		{
			PlaceAll();
		}
	}

	private void Note(RectTransform rt)
	{
		if ((Object)(object)rt != (Object)null)
		{
			verticalRects.Add(new RectState(rt));
		}
	}

	// The settings checkbox. Each layout has its own place on the screen; the first time, the horizontal window
	// starts at the vertical one's top left corner (and is moved onto the screen where it sticks out).
	private void SetHorizontal(bool on)
	{
		if (on == horizontal || (Object)(object)movePanel == (Object)null)
		{
			return;
		}
		FinishGesture();
		CloseEditor(false);
		CloseOrbitMenu(false);
		HideToast();
		SavePanelPosition();
		ApplyLayout(on);
		if (TryPref(LayoutKey("windowLeft"), out var value) && TryPref(LayoutKey("windowTop"), out var value2))
		{
			screenPlace = new Vector2(value, value2);
		}
		PlacePanel();
		if (flyoutOpen)
		{
			PlaceFlyout();
		}
		if (toolsOpen)
		{
			PlaceTools();
		}
		if (infoOpen)
		{
			PlaceInfo();
		}
	}

	private void ApplyLayout(bool on)
	{
		horizontal = on;
		if ((Object)(object)bottomLine != (Object)null)
		{
			((Component)bottomLine).gameObject.SetActive(!on);
		}
		if (!on)
		{
			foreach (RectState verticalRect in verticalRects)
			{
				verticalRect.Restore();
			}
			if ((Object)(object)titleText != (Object)null)
			{
				titleText.fontSize = titleSize;
				titleText.text = titleFull;
			}
			foreach (Button button in mainGizmoButtons)
			{
				if ((Object)(object)button != (Object)null)
				{
					((Component)button).gameObject.SetActive(false);
				}
			}
			SetPanelSize(VerticalWidth, PanelHeight);
			// 2.2-b5: the user's layout
			PlaceAll();
			return;
		}
		// upper row, then lower row
		HBox(Move2CamButton, 0, 0);
		HBox(CrpButton, 0, 1);
		HBox(TiltButton, 1, 0);
		HBox(AnimControlButton, 1, 1);
		HBox(FovButton, 2, 0);
		HBox(LookButton, 2, 1);
		HBox(XZMoveButton, 3, 0, 2, 2);
		HBox(YMoveButton, 5, 0, 1, 2);
		HBox(NodeXZButton, 6, 0);
		HBox(IkXButton, 7, 0);
		HBox(IkYButton, 8, 0);
		HBox(IkZButton, 9, 0);
		HBox(OrbitButton, 6, 1);
		HBox(XRotButton, 7, 1);
		HBox(YRotButton, 8, 1);
		HBox(ZRotButton, 9, 1);
		HBox(FreeRotateButton, 10, 0);
		HBox(FkXButton, 11, 0);
		HBox(FkYButton, 12, 0);
		HBox(FkZButton, 13, 0);
		HBox(ScaleAllButton, 10, 1);
		HBox(ScaleXButton, 11, 1);
		HBox(ScaleYButton, 12, 1);
		HBox(ScaleZButton, 13, 1);
		HSmall(CounterButton, 0, 0, 2);
		HSmall(SelectOppButton, 0, 1);
		HSmall(AddOppButton, 1, 1);
		HSmall(CopyCamButton, 0, 2);
		HSmall(PasteCamButton, 1, 2);
		// title bar: X, i, title, pencil, wrench, gear
		float num = HLeftWidth - 4f;
		if ((Object)(object)titleBar != (Object)null)
		{
			SetRect(titleBar, new Vector2(0f, 1f), new Vector2(GridLeft + num / 2f, -12.4f), new Vector2(num, 20.6f));
		}
		if ((Object)(object)titleText != (Object)null)
		{
			titleText.fontSize = 13;
			// 2.2-b3: the pencil leaves room for a short title only
			titleText.text = "Move";
			SetRect(((Graphic)titleText).rectTransform, new Vector2(0f, 1f), new Vector2(GridLeft + num / 2f, -19.9f), new Vector2(num, 30f));
		}
		TitleButton(CloseButton, 0f, 10f);
		TitleButton(InfoButton, 0f, 27f);
		TitleButton(ToolsButton, 1f, -27f);
		TitleButton(GearButton, 1f, -10f);
		TitleButton(PencilButton, 1f, -44f);
		// sliders and, centred under them, the game's handle buttons
		HSlider(speedRow, 34.5f);
		HSlider(sizeRow, 56.5f);
		for (int i = 0; i < 3; i++)
		{
			if ((Object)(object)mainGizmoButtons[i] != (Object)null)
			{
				((Component)mainGizmoButtons[i]).gameObject.SetActive(true);
			}
		}
		// the axis menu over its box, inside the window
		Vector2 anchoredPosition = ((RectTransform)((Component)OrbitButton).transform).anchoredPosition;
		orbitMenu.anchoredPosition = new Vector2(anchoredPosition.x - 25f, 0f - HHeight / 2f);
		SetPanelSize(HWidth, HHeight);
		// 2.2-b5: the user's layout
		PlaceAll();
	}

	// Built while the Reset box they are copies of is still grey (from BuildBottomRow).
	private void BuildMainGizmoButtons()
	{
		for (int i = 0; i < 3; i++)
		{
			// 2.2-b3: small icons (Crp.cs)
			mainGizmoButtons[i] = SmallGizmo((Transform)movePanel, i, HSliderCenter + 26f * (float)(i - 1), 83f);
			((Component)mainGizmoButtons[i]).gameObject.SetActive(false);
		}
	}

	private static void HBox(Button b, int col, int row, int colSpan = 1, int rowSpan = 1)
	{
		Vector2 pos = new Vector2(HGridX + 50f * ((float)col + (float)colSpan / 2f), 0f - GridLeft - 50f * ((float)row + (float)rowSpan / 2f));
		SetRect((RectTransform)((Component)b).transform, new Vector2(0f, 1f), pos, new Vector2(50f * (float)colSpan, 50f * (float)rowSpan));
	}

	// Three small buttons are as tall as two boxes.
	private static void HSmall(Button b, int col, int row, int colSpan = 1)
	{
		Vector2 pos = new Vector2(HGridX + 700f + SmallSize * ((float)col + (float)colSpan / 2f), 0f - HHeight / 2f - SmallSize * (float)(row - 1));
		SetRect((RectTransform)((Component)b).transform, new Vector2(0f, 1f), pos, new Vector2(SmallSize * (float)colSpan, SmallSize));
	}

	// side: 0 = measured from the title bar's left end, 1 = from its right end
	private static void TitleButton(Button b, float side, float x)
	{
		RectTransform rectTransform = (RectTransform)((Component)b).transform;
		rectTransform.anchorMin = new Vector2(side, 0.5f);
		rectTransform.anchorMax = new Vector2(side, 0.5f);
		rectTransform.anchoredPosition = new Vector2(x, 0f);
	}

	private const float HSliderLeft = 28f;

	private const float HSliderRight = HLeftWidth - 24f;

	private const float HSliderCenter = (HSliderLeft + HSliderRight) / 2f;

	// y = the row's centre, from the top
	private static void HSlider(RectTransform[] row, float y)
	{
		Vector2 topLeft = new Vector2(0f, 1f);
		row[0].anchorMin = topLeft;
		row[0].anchorMax = topLeft;
		row[0].pivot = new Vector2(0.5f, 0.5f);
		row[0].sizeDelta = new Vector2(20f, 20f);
		row[0].anchoredPosition = new Vector2(15f, 0f - y);
		row[1].anchorMin = topLeft;
		row[1].anchorMax = topLeft;
		row[1].pivot = new Vector2(0f, 0.5f);
		row[1].sizeDelta = new Vector2(HSliderRight - HSliderLeft, 20f);
		row[1].anchoredPosition = new Vector2(HSliderLeft, 0f - y);
		row[2].anchorMin = topLeft;
		row[2].anchorMax = topLeft;
		row[2].anchoredPosition = new Vector2(HLeftWidth - 11f, 0f - y);
	}

	// The window's top left corner stays where it is (in the window's own units: the canvas has no size yet while
	// the window is being built).
	private void SetPanelSize(float width, float height)
	{
		Vector2 sizeDelta = movePanel.sizeDelta;
		Vector2 pivot = movePanel.pivot;
		Vector3 localScale = ((Transform)movePanel).localScale;
		float num = (width - sizeDelta.x) * localScale.x;
		float num2 = (height - sizeDelta.y) * localScale.y;
		movePanel.sizeDelta = new Vector2(width, height);
		movePanel.anchoredPosition = movePanel.anchoredPosition + new Vector2(pivot.x * num, 0f - (1f - pivot.y) * num2);
	}

	// A screen narrower than the horizontal window (about 1420 pixels at the game's normal UI size): the window is
	// made just small enough. From PlacePanel.
	private void FitToScreen()
	{
		Transform parent = ((Transform)movePanel).parent;
		float num = (((Object)(object)parent != (Object)null) ? parent.lossyScale.x : 1f) * movePanel.rect.width;
		float num2 = ((horizontal && num > (float)Screen.width) ? ((float)Screen.width / num) : 1f);
		if (num2 < 1f || shrunk)
		{
			shrunk = num2 < 1f;
			((Transform)movePanel).localScale = new Vector3(num2, num2, 1f);
			placedScale = ((Transform)movePanel).lossyScale;
		}
	}

	// ---- things beside the window ----

	// 2.1: the settings' left edge: the window's (vertical) or the gear's (horizontal), kept on the screen.
	private float FlyoutX(Vector3[] window)
	{
		if (!horizontal || (Object)(object)GearButton == (Object)null)
		{
			return 0f;
		}
		float num = Mathf.Max(0.01f, ((Transform)movePanel).lossyScale.x);
		// 2.2-b11: where the gear's left edge is in the full horizontal window (title bar's right end - 10 = the
		// gear's centre), 10 further right; the compact window opens it in the same place (away from the game's
		// icons at the screen's left edge)
		float num2 = GridLeft + HLeftWidth - 4f - 10f - ((RectTransform)((Component)GearButton).transform).rect.width / 2f + 10f;
		float num3 = ((float)Screen.width - window[0].x) / num - VerticalWidth;
		return Mathf.Max(0f, Mathf.Min(num2, num3));
	}

	// Puts a panel at x / y (its top left corner, from the window's top left corner, y upwards); writes only changes.
	private static void PutBeside(RectTransform rt, float x, float y, float width, float height)
	{
		Vector2 val = new Vector2(0f, 1f);
		if (rt.anchorMin != val || rt.anchorMax != val || rt.pivot != val)
		{
			rt.anchorMin = val;
			rt.anchorMax = val;
			rt.pivot = val;
		}
		Vector2 val2 = new Vector2(width, height);
		if (rt.sizeDelta != val2)
		{
			rt.sizeDelta = val2;
		}
		Vector2 val3 = new Vector2(x, y);
		if ((rt.anchoredPosition - val3).magnitude > 0.01f)
		{
			rt.anchoredPosition = val3;
		}
	}

	// The info window. Vertical window: beside it on the right, or on the left without room there; beyond a tools
	// menu docked on a side it goes to that side. Horizontal window: under (or over) its left end, beside the
	// settings or a tools menu docked there, and shorter when there is little room.
	private void PlaceInfo()
	{
		if ((Object)(object)info == (Object)null)
		{
			return;
		}
		if (infoLegacy != Hs1Settings.LegacyControls || infoSingleClick != Hs1Settings.SingleClickType)
		{
			FillInfo();
		}
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		float num = Mathf.Max(0.01f, ((Transform)movePanel).lossyScale.x);
		// 2.1: dragged somewhere: stays there on the screen (also while the window moves) until it is closed
		if (infoMoved)
		{
			if (!infoDragging)
			{
				Vector2 pos = new Vector2((infoScreen.x * (float)Screen.width - array[1].x) / num, (infoScreen.y * (float)Screen.height - array[1].y) / num);
				pos = OnScreen(pos, array, num, true, true, info.sizeDelta.x, info.sizeDelta.y);
				PutBeside(info, pos.x, pos.y, info.sizeDelta.x, info.sizeDelta.y);
			}
			return;
		}
		if (!horizontal)
		{
			bool flag = toolsOpen && (toolsSide == SideLeft || toolsSide == SideRight);
			float num2 = (flag ? (ToolsWidth + DockGap) : 0f);
			float num3 = (InfoWidth + 4f + num2) * num;
			bool flag2 = (flag ? (toolsSide == SideLeft) : (array[2].x + num3 > (float)Screen.width && array[0].x - num3 >= 0f));
			PutBeside(info, flag2 ? (0f - DockGap - num2 - InfoWidth) : (movePanel.rect.width + DockGap + num2), 0f, InfoWidth, PanelHeight);
			return;
		}
		float num4 = array[0].y / num - DockGap;
		float num5 = ((float)Screen.height - array[1].y) / num - DockGap;
		bool flag3 = num4 >= PanelHeight || num4 >= num5;
		float num6 = Mathf.Clamp(flag3 ? num4 : num5, 120f, PanelHeight);
		float num7 = 0f;
		if (flyoutOpen && flyoutBelow == flag3)
		{
			num7 = flyout.anchoredPosition.x + VerticalWidth + DockGap;
		}
		if (toolsOpen && toolsSide == (flag3 ? SideBelow : SideAbove))
		{
			float x = tools.anchoredPosition.x;
			if (x < num7 + InfoWidth && x + ToolsWidth > num7)
			{
				num7 = x + ToolsWidth + DockGap;
			}
		}
		PutBeside(info, num7, flag3 ? (0f - movePanel.rect.height - DockGap) : (num6 + DockGap), InfoWidth, num6);
	}

	// ---- 2.1: the info window can be dragged; it is not remembered ----

	private bool infoMoved;

	private bool infoDragging;

	// its top left corner, as a part of the screen's width and height
	private Vector2 infoScreen;

	// The scroll view is switched off while the window is dragged, so the drag moves it instead of scrolling.
	private void InitInfoDrag()
	{
		MovableWindow movableWindow = ((Component)info).gameObject.AddComponent<MovableWindow>();
		movableWindow.toDrag = info;
		movableWindow.onPointerDown += delegate(PointerEventData e)
		{
			if ((int)e.button == 0)
			{
				infoDragging = true;
				((Behaviour)infoScroll).enabled = false;
			}
		};
		movableWindow.onDrag += delegate
		{
			if (infoDragging)
			{
				infoMoved = true;
				Vector3[] array = new Vector3[4];
				info.GetWorldCorners(array);
				infoScreen = new Vector2(array[1].x / (float)Screen.width, array[1].y / (float)Screen.height);
			}
		};
		movableWindow.onPointerUp += delegate
		{
			infoDragging = false;
			((Behaviour)infoScroll).enabled = true;
		};
	}

	// ---- the tools menu: dragged, docked, remembered ----

	private const int SideFree = -1;

	private const int SideLeft = 0;

	private const int SideRight = 1;

	private const int SideAbove = 2;

	private const int SideBelow = 3;

	private static readonly string[] SideNames = new string[4] { "left", "right", "above", "below" };

	private static readonly string[] AlignNames = new string[3] { "start", "end", "offset" };

	private sealed class ToolsPlace
	{
		// SideFree: at `screen` (the top left corner as a part of the screen's width and height)
		public int side;

		// docked: 0 = level with the window's top (or left) edge, 1 = with its bottom (or right) edge, 2 = `offset`
		// units from the top (or left) edge
		public int align;

		public float offset;

		public Vector2 screen;
	}

	// [vertical / horizontal window, left-click / right-click on the wrench]
	private readonly ToolsPlace[,] toolsPlaces = new ToolsPlace[2, 2];

	// where it is now: one of the sides, or SideFree
	private int toolsSide = SideFree;

	private bool toolsDragging;

	private ToolsPlace CurrentToolsPlace => toolsPlaces[horizontal ? 1 : 0, (!toolsForceLeft) ? 1 : 0];

	// Vertical window: left-click = on the left, right-click = on the right. Horizontal window: left-click = over its
	// right end, right-click = under it.
	private static ToolsPlace DefaultToolsPlace(bool wide, bool right)
	{
		ToolsPlace toolsPlace = new ToolsPlace();
		toolsPlace.side = (wide ? (right ? SideBelow : SideAbove) : (right ? SideRight : SideLeft));
		toolsPlace.align = (wide ? 1 : 0);
		return toolsPlace;
	}

	private static string ToolsPlaceKey(bool wide, bool right)
	{
		return (right ? "toolsPlaceRightClick" : "toolsPlaceLeftClick") + (wide ? "Horizontal" : "");
	}

	private void LoadToolsPlaces()
	{
		toolsForceLeft = !Remembered(ToolsRightKey);
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				ToolsPlace toolsPlace = null;
				try
				{
					toolsPlace = ReadToolsPlace(UiStore.Get(ToolsPlaceKey(i == 1, j == 1)));
				}
				catch (Exception)
				{
				}
				toolsPlaces[i, j] = toolsPlace ?? DefaultToolsPlace(i == 1, j == 1);
			}
		}
	}

	// "free 0.25 0.9" or "above end 0"
	private static ToolsPlace ReadToolsPlace(string text)
	{
		string[] array = (text ?? "").Trim().Split(' ');
		if (array.Length != 3)
		{
			return null;
		}
		ToolsPlace toolsPlace = new ToolsPlace();
		float result;
		if (!float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result))
		{
			return null;
		}
		if (array[0] == "free")
		{
			float result2;
			if (!float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result2))
			{
				return null;
			}
			toolsPlace.side = SideFree;
			toolsPlace.screen = new Vector2(result2, result);
			return toolsPlace;
		}
		toolsPlace.side = Array.IndexOf(SideNames, array[0]);
		toolsPlace.align = Array.IndexOf(AlignNames, array[1]);
		toolsPlace.offset = result;
		return (toolsPlace.side >= 0 && toolsPlace.align >= 0) ? toolsPlace : null;
	}

	private void SaveToolsPlace()
	{
		string text = ToolsPlaceText(CurrentToolsPlace);
		try
		{
			// 2.2-b8: window.ini (UiStore); the default place is not written
			if (text == ToolsPlaceText(DefaultToolsPlace(horizontal, !toolsForceLeft)))
			{
				UiStore.Remove(ToolsPlaceKey(horizontal, !toolsForceLeft));
			}
			else
			{
				UiStore.Set(ToolsPlaceKey(horizontal, !toolsForceLeft), text);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not save the tools menu's place: " + ex.Message));
		}
	}

	private static string ToolsPlaceText(ToolsPlace p)
	{
		return (p.side == SideFree) ? ("free " + InvText(p.screen.x) + " " + InvText(p.screen.y)) : (SideNames[p.side] + " " + AlignNames[p.align] + " " + InvText(p.offset));
	}

	// Middle-click on the wrench: both places of this layout as they were at first, and the menu open.
	private void ResetToolsPlace()
	{
		if (Busy)
		{
			return;
		}
		bool flag = toolsForceLeft;
		for (int i = 0; i < 2; i++)
		{
			toolsPlaces[horizontal ? 1 : 0, i] = DefaultToolsPlace(horizontal, i == 1);
			toolsForceLeft = i == 0;
			SaveToolsPlace();
		}
		toolsForceLeft = flag;
		SetTools(true);
		Remember(ToolsKey, true);
		EventSystem.current.SetSelectedGameObject((GameObject)null);
	}

	private void InitToolsDrag()
	{
		MovableWindow movableWindow = ((Component)tools).gameObject.AddComponent<MovableWindow>();
		movableWindow.toDrag = tools;
		movableWindow.onPointerDown += delegate
		{
			toolsDragging = true;
			HideToast();
		};
		movableWindow.onDrag += delegate
		{
			DockTools();
		};
		movableWindow.onPointerUp += delegate
		{
			toolsDragging = false;
			SaveToolsPlace();
		};
	}

	// Where a docked tools menu goes (its top left corner from the window's, y upwards).
	private Vector2 DockedAt(int side, ToolsPlace place)
	{
		float width = movePanel.rect.width;
		float height = movePanel.rect.height;
		if (side == SideLeft || side == SideRight)
		{
			float num = ((place.align == 0) ? 0f : ((place.align == 1) ? (height - PanelHeight) : place.offset));
			return new Vector2((side == SideLeft) ? (0f - DockGap - ToolsWidth) : (width + DockGap), 0f - num);
		}
		float x = ((place.align == 0) ? 0f : ((place.align == 1) ? (width - ToolsWidth) : place.offset));
		return new Vector2(x, (side == SideAbove) ? (DockGap + PanelHeight) : (0f - height - DockGap));
	}

	// How much room is missing for it on that side of the window (pixels; 0 or less: it fits).
	private static float Missing(int side, Vector3[] window, float scale)
	{
		float num = (ToolsWidth + DockGap) * scale - 1f;
		float num2 = (PanelHeight + DockGap) * scale - 1f;
		return side switch
		{
			SideLeft => num - window[0].x,
			SideRight => window[2].x + num - (float)Screen.width,
			SideAbove => window[1].y + num2 - (float)Screen.height,
			_ => num2 - window[0].y,
		};
	}

	// Every frame while it is open (and not being dragged). Docked: on its side of the window, or, without room
	// there, on the opposite side, then on one of the others; kept on the screen along that side. Not docked: where
	// it is on the screen, also while the window is moved.
	private void PlaceTools()
	{
		if ((Object)(object)tools == (Object)null)
		{
			return;
		}
		if (toolsDragging)
		{
			if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
			{
				return;
			}
			toolsDragging = false;
		}
		ToolsPlace currentToolsPlace = CurrentToolsPlace;
		float num = ((Transform)movePanel).lossyScale.x;
		if (currentToolsPlace == null || num < 0.01f)
		{
			return;
		}
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		Vector2 pos;
		if (currentToolsPlace.side == SideFree)
		{
			toolsSide = SideFree;
			pos = new Vector2((currentToolsPlace.screen.x * (float)Screen.width - array[1].x) / num, (currentToolsPlace.screen.y * (float)Screen.height - array[1].y) / num);
			pos = OnScreen(pos, array, num, true, true);
		}
		else
		{
			int side = currentToolsPlace.side;
			int[] array2 = ((side < SideAbove) ? new int[4] { side, 1 - side, SideAbove, SideBelow } : new int[4] { side, 5 - side, SideRight, SideLeft });
			int num2 = side;
			foreach (int num3 in array2)
			{
				if (Missing(num3, array, num) <= 0f)
				{
					num2 = num3;
					break;
				}
				// no room anywhere: the side with the most room
				if (Missing(num3, array, num) < Missing(num2, array, num))
				{
					num2 = num3;
				}
			}
			bool flag = Missing(num2, array, num) > 0f;
			toolsSide = num2;
			pos = DockedAt(toolsSide, currentToolsPlace);
			bool flag2 = toolsSide < SideAbove;
			// along the side it slides to stay on the screen; with no room anywhere it covers part of the window
			pos = OnScreen(pos, array, num, flag || !flag2, flag || flag2);
		}
		PutBeside(tools, pos.x, pos.y, ToolsWidth, PanelHeight);
	}

	// The same place moved onto the screen (the top left corner counts when it is larger than the screen).
	private static Vector2 OnScreen(Vector2 pos, Vector3[] window, float scale, bool sideways, bool updown)
	{
		return OnScreen(pos, window, scale, sideways, updown, ToolsWidth, PanelHeight);
	}

	private static Vector2 OnScreen(Vector2 pos, Vector3[] window, float scale, bool sideways, bool updown, float width, float height)
	{
		float num = window[1].x + pos.x * scale;
		float num2 = window[1].y + pos.y * scale;
		if (sideways)
		{
			float num3 = Mathf.Max(0f, Mathf.Min(num, (float)Screen.width - width * scale));
			pos.x += (num3 - num) / scale;
		}
		if (updown)
		{
			float num4 = Mathf.Min((float)Screen.height, Mathf.Max(num2, height * scale));
			pos.y += (num4 - num2) / scale;
		}
		return pos;
	}

	// While it is dragged (MovableWindow has just put it under the mouse): docks when one of its edges is close to
	// the window's and they are side by side, and lines up with the window's other edges; otherwise it is free and
	// sticks to the screen's edges like the window itself.
	private void DockTools()
	{
		float num = ((Transform)movePanel).lossyScale.x;
		if (num < 0.01f)
		{
			return;
		}
		ToolsPlace currentToolsPlace = CurrentToolsPlace;
		Vector2 anchoredPosition = tools.anchoredPosition;
		float width = movePanel.rect.width;
		float height = movePanel.rect.height;
		float num2 = DockPixels / num;
		// how much of the two lies side by side
		float num3 = Mathf.Min(0f, anchoredPosition.y) - Mathf.Max(0f - height, anchoredPosition.y - PanelHeight);
		float num4 = Mathf.Min(width, anchoredPosition.x + ToolsWidth) - Mathf.Max(0f, anchoredPosition.x);
		float[] array = new float[4]
		{
			(num3 > 15f) ? Mathf.Abs(anchoredPosition.x + ToolsWidth + DockGap) : float.MaxValue,
			(num3 > 15f) ? Mathf.Abs(anchoredPosition.x - width - DockGap) : float.MaxValue,
			(num4 > 15f) ? Mathf.Abs(anchoredPosition.y - PanelHeight - DockGap) : float.MaxValue,
			(num4 > 15f) ? Mathf.Abs(anchoredPosition.y + height + DockGap) : float.MaxValue
		};
		int num5 = SideFree;
		for (int i = 0; i < 4; i++)
		{
			if (array[i] <= num2 && (num5 == SideFree || array[i] < array[num5]))
			{
				num5 = i;
			}
		}
		currentToolsPlace.side = num5;
		toolsSide = num5;
		if (num5 == SideFree)
		{
			Vector3[] array2 = new Vector3[4];
			tools.GetWorldCorners(array2);
			float num6 = 0f;
			float num7 = 0f;
			if (Mathf.Abs(array2[0].x) <= SnapPixels)
			{
				num6 = 0f - array2[0].x;
			}
			else if (Mathf.Abs((float)Screen.width - array2[2].x) <= SnapPixels)
			{
				num6 = (float)Screen.width - array2[2].x;
			}
			if (Mathf.Abs(array2[0].y) <= SnapPixels)
			{
				num7 = 0f - array2[0].y;
			}
			else if (Mathf.Abs((float)Screen.height - array2[1].y) <= SnapPixels)
			{
				num7 = (float)Screen.height - array2[1].y;
			}
			if (num6 != 0f || num7 != 0f)
			{
				((Transform)tools).position = ((Transform)tools).position + new Vector3(num6, num7, 0f);
			}
			currentToolsPlace.screen = new Vector2((array2[1].x + num6) / (float)Screen.width, (array2[1].y + num7) / (float)Screen.height);
			return;
		}
		bool flag = num5 < SideAbove;
		float num8 = (flag ? (0f - anchoredPosition.y) : anchoredPosition.x);
		float num9 = (flag ? (height - PanelHeight) : (width - ToolsWidth));
		currentToolsPlace.offset = 0f;
		if (Mathf.Abs(num8) <= num2)
		{
			currentToolsPlace.align = 0;
		}
		else if (Mathf.Abs(num8 - num9) <= num2)
		{
			currentToolsPlace.align = 1;
		}
		else
		{
			currentToolsPlace.align = 2;
			currentToolsPlace.offset = num8;
		}
		Vector2 pos = DockedAt(num5, currentToolsPlace);
		PutBeside(tools, pos.x, pos.y, ToolsWidth, PanelHeight);
	}
}
