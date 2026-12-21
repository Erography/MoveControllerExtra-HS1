using System;
using System.Collections.Generic;
using System.Globalization;
using IllusionPlugin;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// 2.2-b5: customizable windows. Each layout (vertical, horizontal) has its own placement of the buttons, saved in
// modprefs (layoutVertical / layoutHorizontal). Three areas that never move: large buttons (vertical: 4 columns, rows
// grow; horizontal: 2 rows, columns grow), small buttons (vertical: 6 columns; horizontal: 3 rows) and misc (title
// bar, sliders, handle buttons). A row / column that is completely empty is removed, so the window shrinks.
// Hidden buttons live in the tray: a separate panel that is dragged by its empty space and remembers its place and
// whether it is open; the buttons in it keep working.
// Edit mode (pencil): an overlay takes the mouse over the window and the tray; a button is dragged to a cell and
// takes the size of that area (small area: between two cells = double width). Move / rotate / scale boxes keep their
// size and only go to the large area or the tray; the handle buttons go to the misc area or the tray; the title bar
// and the sliders are fixed in the vertical window and can be reordered in the horizontal one.
internal partial class MoveCtrlWindow
{
	private enum LArea
	{
		Large,
		Small,
		Tray,
		Misc,
		None
	}

	// kind: 0 = move / rotate / scale box (fixed size, large area or tray), 1 = any area, 2 = handle buttons
	private sealed class LItem
	{
		internal string id;

		internal RectTransform rt;

		internal int kind;

		internal int dw = 1;

		internal int dh = 1;

		internal Vector2 design;
	}

	private sealed class Spot
	{
		internal LArea area;

		internal int c;

		internal int r;

		internal int w = 1;

		internal int h = 1;

		internal Spot Copy()
		{
			return new Spot
			{
				area = area,
				c = c,
				r = r,
				w = w,
				h = h
			};
		}
	}

	private sealed class LModel
	{
		internal readonly Dictionary<string, Spot> spots = new Dictionary<string, Spot>();

		// horizontal window: top-to-bottom order of the left column ("title", "sliders", "gizmos")
		internal readonly List<string> misc = new List<string>();
	}

	private readonly List<LItem> litems = new List<LItem>();

	private readonly Dictionary<string, LItem> litemById = new Dictionary<string, LItem>();

	private LModel vModel;

	private LModel hModel;

	private bool editMode;

	private RectTransform gizmoRow;

	// 2.2-b6: everything before this marker is a button (or the title bar, sliders); the edit-mode overlay, the
	// tray, menus and pop-ups come after it, so a button that comes back from the tray goes back under them
	private RectTransform buttonsEnd;

	// vertical window: the built y of the slider rows and the line above them (for a window with 7 large rows and
	// one small row), to move them up or down with the rows
	private readonly List<KeyValuePair<RectTransform, float>> sliderBase = new List<KeyValuePair<RectTransform, float>>();

	private const float VSliderBaseTop = 22.8f + 350f + SmallSize;

	// geometry of the last placement (from the window's top left, y down), for the drop targets
	private float gLargeTop;

	private float gSmallTop;

	private float gAfterSmall;

	private float gSmallLeft;

	private int gLargeN;

	private int gSmallN;

	private float gMiscSlotTop;

	private LModel Cur => horizontal ? hModel : vModel;

	// ---- tray ----

	private RectTransform tray;

	private RectTransform trayContent;

	private Text trayHint;

	private Button trayDefaultButton;

	private Button trayCloseButton;

	private RectTransform trayOverlay;

	private bool trayOpen;

	private bool trayHasPlace;

	// 2.2-b6: 0 = free (trayScreen, snapped to the screen edges while dragged), 1 = docked to the window, 2 = docked
	// to the tools menu; side 0 left, 1 right, 2 above, 3 below; offset along that edge in window units
	private int trayDock;

	private Vector2 trayToolsLast;

	private int trayDockSide;

	private float trayDockOffset;

	private Vector2 trayScreen;

	private bool trayDragging;

	private Vector2 trayDragOffset;

	// 2.2-b8: the tray as wide as the vertical window
	private const float TrayPad = (VerticalWidth - 200f) / 2f;

	private const float TrayHeader = 24f;

	private const int TrayColumns = 4;

	// ---- edit mode overlay and drag ----

	private RectTransform editOverlay;

	private readonly List<Image> slotImages = new List<Image>();

	private readonly List<Image> dimImages = new List<Image>();

	private Image dropMark;

	private LItem dragItem;

	private string dragMisc;

	private Spot dragTarget;

	private bool dragValid;

	private static readonly Color SlotColor = new Color(0.45f, 0.72f, 1f, 0.95f);

	private static readonly Color DropOk = new Color(0.45f, 0.72f, 1f, 0.45f);

	private static readonly Color DropBad = new Color(1f, 0.4f, 0.35f, 0.45f);

	private readonly Dictionary<string, Sprite> dashSprites = new Dictionary<string, Sprite>();

	// ---------------------------------------------------------------- set-up

	// After InitLayout, while the window still has its built vertical positions.
	private void InitEditLayout()
	{
		Item("move2cam", Move2CamButton, 1, 1, 1, false);
		Item("crp", CrpButton, 1, 1, 1, false);
		Item("reset", ResetButton, 1, 1, 1, false);
		Item("movexz", XZMoveButton, 0, 2, 2, false);
		Item("movey", YMoveButton, 0, 1, 2, false);
		Item("orbit", OrbitButton, 0, 1, 1, false);
		Item("rotx", XRotButton, 0, 1, 1, false);
		Item("roty", YRotButton, 0, 1, 1, false);
		Item("rotz", ZRotButton, 0, 1, 1, false);
		Item("anim", AnimControlButton, 1, 1, 1, false);
		Item("tilt", TiltButton, 1, 1, 1, false);
		Item("fov", FovButton, 1, 1, 1, false);
		Item("look", LookButton, 1, 1, 1, false);
		Item("nodexz", NodeXZButton, 0, 1, 1, false);
		Item("ikx", IkXButton, 0, 1, 1, false);
		Item("iky", IkYButton, 0, 1, 1, false);
		Item("ikz", IkZButton, 0, 1, 1, false);
		Item("freerot", FreeRotateButton, 0, 1, 1, false);
		Item("fkx", FkXButton, 0, 1, 1, false);
		Item("fky", FkYButton, 0, 1, 1, false);
		Item("fkz", FkZButton, 0, 1, 1, false);
		Item("scale", ScaleAllButton, 0, 1, 1, false);
		Item("scalex", ScaleXButton, 0, 1, 1, false);
		Item("scaley", ScaleYButton, 0, 1, 1, false);
		Item("scalez", ScaleZButton, 0, 1, 1, false);
		Item("copycam", CopyCamButton, 1, 1, 1, true);
		Item("pastecam", PasteCamButton, 1, 1, 1, true);
		Item("counter", CounterButton, 1, 2, 1, true);
		Item("selopp", SelectOppButton, 1, 1, 1, true);
		Item("addopp", AddOppButton, 1, 1, 1, true);
		// 2.2-b7
		Item("copyxf", CopyXfButton, 1, 1, 1, false);
		Item("pastexf", PasteXfButton, 1, 1, 1, false);
		Item("resetxf", ResetXfButton, 1, 1, 1, false);
		Item("addtl", AddTlButton, 1, 1, 1, false);
		// the horizontal window's handle buttons, as one row
		gizmoRow = NewRect("GizmoRow", (Transform)movePanel);
		gizmoRow.anchorMin = new Vector2(0f, 1f);
		gizmoRow.anchorMax = new Vector2(0f, 1f);
		gizmoRow.pivot = new Vector2(0.5f, 0.5f);
		gizmoRow.sizeDelta = new Vector2(78f, 22f);
		for (int i = 0; i < 3; i++)
		{
			if (!((Object)(object)mainGizmoButtons[i] == (Object)null))
			{
				RectTransform rectTransform = (RectTransform)((Component)mainGizmoButtons[i]).transform;
				((Transform)rectTransform).SetParent((Transform)gizmoRow, false);
				rectTransform.anchorMin = new Vector2(0f, 1f);
				rectTransform.anchorMax = new Vector2(0f, 1f);
				rectTransform.anchoredPosition = new Vector2(13f + 26f * (float)i, -11f);
				((Component)mainGizmoButtons[i]).gameObject.SetActive(true);
			}
		}
		LItem lItem = new LItem
		{
			id = "gizmos",
			rt = gizmoRow,
			kind = 2,
			dw = 2,
			dh = 1,
			design = new Vector2(78f, 22f)
		};
		litems.Add(lItem);
		litemById[lItem.id] = lItem;
		foreach (RectTransform[] array in new RectTransform[2][] { speedRow, sizeRow })
		{
			foreach (RectTransform rectTransform2 in array)
			{
				if ((Object)(object)rectTransform2 != (Object)null)
				{
					sliderBase.Add(new KeyValuePair<RectTransform, float>(rectTransform2, rectTransform2.anchoredPosition.y));
				}
			}
		}
		if ((Object)(object)bottomLine != (Object)null)
		{
			sliderBase.Add(new KeyValuePair<RectTransform, float>(((Graphic)bottomLine).rectTransform, ((Graphic)bottomLine).rectTransform.anchoredPosition.y));
		}
		buttonsEnd = NewRect("ButtonsEnd", (Transform)movePanel);
		((Transform)buttonsEnd).SetSiblingIndex(((Transform)tools).GetSiblingIndex());
		foreach (LItem litem in litems)
		{
			if ((Object)(object)((Transform)litem.rt).parent == (Object)(object)movePanel && ((Transform)litem.rt).GetSiblingIndex() > ((Transform)buttonsEnd).GetSiblingIndex())
			{
				((Transform)litem.rt).SetSiblingIndex(((Transform)buttonsEnd).GetSiblingIndex());
			}
		}
		vModel = LoadModel(false);
		hModel = LoadModel(true);
		BuildTray();
		// 2.2-b7
		InitCompact();
		BuildEditOverlay();
		InitFlyoutDrag();
		// explanations of the tray's own buttons (the others are set up before the tray exists)
		Help((Component)(object)trayDefaultButton, "Default layout", "Click: puts every button of this window layout back in its first place.");
		Help((Component)(object)trayCloseButton, "Close", "Closes the hidden buttons tray (right-click on the pencil opens it again).");
	}

	private void Item(string id, Button b, int kind, int dw, int dh, bool small)
	{
		if ((Object)(object)b == (Object)null)
		{
			return;
		}
		LItem lItem = new LItem
		{
			id = id,
			rt = (RectTransform)((Component)b).transform,
			kind = kind,
			dw = dw,
			dh = dh,
			design = (small ? new Vector2(SmallSize * (float)dw, SmallSize) : new Vector2(50f * (float)dw, 50f * (float)dh))
		};
		litems.Add(lItem);
		litemById[id] = lItem;
	}

	// ---------------------------------------------------------------- default layouts and saving

	private static LModel DefaultModel(bool hor)
	{
		LModel lModel = new LModel();
		if (!hor)
		{
			Put(lModel, "move2cam", LArea.Large, 0, 0, 1, 1);
			Put(lModel, "crp", LArea.Large, 0, 1, 1, 1);
			Put(lModel, "movexz", LArea.Large, 1, 0, 2, 2);
			Put(lModel, "movey", LArea.Large, 3, 0, 1, 2);
			string[] array = new string[5] { "orbit", "anim", "nodexz", "freerot", "scale" };
			string[][] array2 = new string[5][]
			{
				new string[3] { "rotx", "roty", "rotz" },
				new string[3] { "tilt", "fov", "look" },
				new string[3] { "ikx", "iky", "ikz" },
				new string[3] { "fkx", "fky", "fkz" },
				new string[3] { "scalex", "scaley", "scalez" }
			};
			for (int i = 0; i < 5; i++)
			{
				Put(lModel, array[i], LArea.Large, 0, 2 + i, 1, 1);
				for (int j = 0; j < 3; j++)
				{
					Put(lModel, array2[i][j], LArea.Large, 1 + j, 2 + i, 1, 1);
				}
			}
			Put(lModel, "copycam", LArea.Small, 0, 0, 1, 1);
			Put(lModel, "pastecam", LArea.Small, 1, 0, 1, 1);
			Put(lModel, "counter", LArea.Small, 2, 0, 2, 1);
			Put(lModel, "selopp", LArea.Small, 4, 0, 1, 1);
			Put(lModel, "addopp", LArea.Small, 5, 0, 1, 1);
			// 2.2-b9: tray order Reset XYZ, Copy / Paste / Reset xform, Add to T/L, handle buttons
			Put(lModel, "reset", LArea.Tray, 0, 0, 1, 1);
			Put(lModel, "gizmos", LArea.Tray, 5, 0, 2, 1);
			Put(lModel, "copyxf", LArea.Tray, 1, 0, 1, 1);
			Put(lModel, "pastexf", LArea.Tray, 2, 0, 1, 1);
			Put(lModel, "resetxf", LArea.Tray, 3, 0, 1, 1);
			Put(lModel, "addtl", LArea.Tray, 4, 0, 1, 1);
		}
		else
		{
			Put(lModel, "move2cam", LArea.Large, 0, 0, 1, 1);
			Put(lModel, "crp", LArea.Large, 0, 1, 1, 1);
			Put(lModel, "tilt", LArea.Large, 1, 0, 1, 1);
			Put(lModel, "anim", LArea.Large, 1, 1, 1, 1);
			Put(lModel, "fov", LArea.Large, 2, 0, 1, 1);
			Put(lModel, "look", LArea.Large, 2, 1, 1, 1);
			Put(lModel, "movexz", LArea.Large, 3, 0, 2, 2);
			Put(lModel, "movey", LArea.Large, 5, 0, 1, 2);
			string[] array3 = new string[4] { "nodexz", "ikx", "iky", "ikz" };
			string[] array4 = new string[4] { "orbit", "rotx", "roty", "rotz" };
			string[] array5 = new string[4] { "freerot", "fkx", "fky", "fkz" };
			string[] array6 = new string[4] { "scale", "scalex", "scaley", "scalez" };
			for (int k = 0; k < 4; k++)
			{
				Put(lModel, array3[k], LArea.Large, 6 + k, 0, 1, 1);
				Put(lModel, array4[k], LArea.Large, 6 + k, 1, 1, 1);
				Put(lModel, array5[k], LArea.Large, 10 + k, 0, 1, 1);
				Put(lModel, array6[k], LArea.Large, 10 + k, 1, 1, 1);
			}
			Put(lModel, "counter", LArea.Small, 0, 0, 2, 1);
			Put(lModel, "selopp", LArea.Small, 0, 1, 1, 1);
			Put(lModel, "addopp", LArea.Small, 1, 1, 1, 1);
			Put(lModel, "copycam", LArea.Small, 0, 2, 1, 1);
			Put(lModel, "pastecam", LArea.Small, 1, 2, 1, 1);
			Put(lModel, "reset", LArea.Tray, 0, 0, 1, 1);
			Put(lModel, "gizmos", LArea.Misc, 0, 0, 2, 1);
			Put(lModel, "copyxf", LArea.Tray, 1, 0, 1, 1);
			Put(lModel, "pastexf", LArea.Tray, 2, 0, 1, 1);
			Put(lModel, "resetxf", LArea.Tray, 3, 0, 1, 1);
			Put(lModel, "addtl", LArea.Tray, 4, 0, 1, 1);
		}
		lModel.misc.Add("title");
		lModel.misc.Add("sliders");
		FixMiscList(lModel);
		return lModel;
	}

	private static void Put(LModel m, string id, LArea a, int c, int r, int w, int h)
	{
		m.spots[id] = new Spot
		{
			area = a,
			c = c,
			r = r,
			w = w,
			h = h
		};
	}

	private static string LayoutKey2(bool hor)
	{
		return hor ? "layoutHorizontal" : "layoutVertical";
	}

	private void SaveModel(bool hor)
	{
		LModel lModel = (hor ? hModel : vModel);
		if (lModel == null)
		{
			return;
		}
		try
		{
			// 2.2-b8: in window.ini (UiStore), and only when it differs from the default layout
			string text = ModelText(lModel);
			LModel lModel2 = DefaultModel(hor);
			Normalize(lModel2, hor);
			if (text == ModelText(lModel2) || text == ModelText(DefaultModel(hor)))
			{
				UiStore.Remove(LayoutKey2(hor));
			}
			else
			{
				UiStore.Set(LayoutKey2(hor), text);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not save the layout: " + ex.Message));
		}
	}

	private static string ModelText(LModel m)
	{
		List<string> list = new List<string> { "1" };
		foreach (KeyValuePair<string, Spot> spot in m.spots)
		{
			Spot value = spot.Value;
			list.Add(spot.Key + "=" + (int)value.area + "," + value.c + "," + value.r + "," + value.w + "," + value.h);
		}
		list.Add("misc=" + string.Join(",", m.misc.ToArray()));
		return string.Join(";", list.ToArray());
	}

	// A saved layout, or the default one when there is none or it doesn't fit (overlaps, unknown areas). Buttons a
	// saved layout doesn't know (from a newer version) go to their default place if it is free, else to the tray.
	private LModel LoadModel(bool hor)
	{
		LModel lModel = DefaultModel(hor);
		string text = "";
		try
		{
			text = UiStore.Get(LayoutKey2(hor));
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrEmpty(text))
		{
			return lModel;
		}
		try
		{
			string[] array = text.Split(';');
			if (array.Length < 2 || array[0] != "1")
			{
				return lModel;
			}
			LModel lModel2 = new LModel();
			string[] array2 = array;
			foreach (string text2 in array2)
			{
				int num = text2.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string text3 = text2.Substring(0, num);
				string text4 = text2.Substring(num + 1);
				if (text3 == "misc")
				{
					string[] array3 = text4.Split(',');
					foreach (string text5 in array3)
					{
						if ((text5 == "title" || text5 == "sliders" || text5 == "gizmos" || text5 == "gap") && !lModel2.misc.Contains(text5))
						{
							lModel2.misc.Add(text5);
						}
					}
				}
				else if (litemById.ContainsKey(text3))
				{
					string[] array4 = text4.Split(',');
					if (array4.Length == 5)
					{
						Spot spot = new Spot
						{
							area = (LArea)int.Parse(array4[0], CultureInfo.InvariantCulture),
							c = int.Parse(array4[1], CultureInfo.InvariantCulture),
							r = int.Parse(array4[2], CultureInfo.InvariantCulture),
							w = int.Parse(array4[3], CultureInfo.InvariantCulture),
							h = int.Parse(array4[4], CultureInfo.InvariantCulture)
						};
						if (spot.area < LArea.Large || spot.area > LArea.Misc || spot.c < 0 || spot.r < 0 || spot.w < 1 || spot.h < 1 || spot.w > 3 || spot.h > 3)
						{
							return lModel;
						}
						lModel2.spots[text3] = spot;
					}
				}
			}
			foreach (LItem litem in litems)
			{
				if (lModel2.spots.TryGetValue(litem.id, out var value) && !Allowed(litem, value.area, hor))
				{
					return lModel;
				}
			}
			foreach (LItem litem2 in litems)
			{
				if (!lModel2.spots.ContainsKey(litem2.id))
				{
					Spot spot2 = lModel.spots[litem2.id].Copy();
					if (spot2.area == LArea.Large || spot2.area == LArea.Small)
					{
						if (Overlaps(lModel2, spot2, null).Count > 0)
						{
							spot2 = new Spot
							{
								area = LArea.Tray,
								c = 999
							};
						}
					}
					lModel2.spots[litem2.id] = spot2;
				}
			}
			foreach (KeyValuePair<string, Spot> spot3 in lModel2.spots)
			{
				if ((spot3.Value.area == LArea.Large || spot3.Value.area == LArea.Small) && (Overlaps(lModel2, spot3.Value, spot3.Key).Count > 0 || !InBounds(spot3.Value, hor)))
				{
					return lModel;
				}
			}
			if (!lModel2.misc.Contains("title"))
			{
				lModel2.misc.Insert(0, "title");
			}
			if (!lModel2.misc.Contains("sliders"))
			{
				lModel2.misc.Insert(1, "sliders");
			}
			FixMiscList(lModel2);
			Normalize(lModel2, hor);
			return lModel2;
		}
		catch (Exception ex2)
		{
			Debug.LogWarning((object)("[MoveController] layout not read, default used: " + ex2.Message));
			return lModel;
		}
	}

	// The left column of the horizontal window always has three places: title bar, sliders, and the handle buttons
	// or, when they are in the tray, a gap of their size (2.2-b6: the others can move into it).
	private static void FixMiscList(LModel m)
	{
		bool flag = m.spots.ContainsKey("gizmos") && m.spots["gizmos"].area == LArea.Misc;
		string text = (flag ? "gizmos" : "gap");
		string item = (flag ? "gap" : "gizmos");
		int num = m.misc.IndexOf(item);
		if (num >= 0)
		{
			m.misc.RemoveAt(num);
			if (!m.misc.Contains(text))
			{
				m.misc.Insert(num, text);
			}
		}
		if (!m.misc.Contains(text))
		{
			m.misc.Add(text);
		}
		while (m.misc.IndexOf(text) != m.misc.LastIndexOf(text))
		{
			m.misc.RemoveAt(m.misc.LastIndexOf(text));
		}
	}

	private static bool Allowed(LItem it, LArea a, bool hor)
	{
		switch (it.kind)
		{
		case 0:
			return a == LArea.Large || a == LArea.Tray;
		case 2:
			// 2.2 release: also three cells of the small area, side by side or upright
			return a == LArea.Misc || a == LArea.Tray || a == LArea.Small;
		default:
			return a == LArea.Large || a == LArea.Small || a == LArea.Tray;
		}
	}

	private static bool InBounds(Spot s, bool hor)
	{
		if (s.area == LArea.Large)
		{
			return hor ? (s.r + s.h <= 2) : (s.c + s.w <= 4);
		}
		if (s.area == LArea.Small)
		{
			return (s.h == 1 || s.h == 3) && (hor ? (s.r + s.h <= 3) : (s.c + s.w <= 6));
		}
		return true;
	}

	// The items whose cells overlap the spot (same area), apart from skip.
	private static List<string> Overlaps(LModel m, Spot s, string skip)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, Spot> spot in m.spots)
		{
			if (!(spot.Key == skip))
			{
				Spot value = spot.Value;
				if (value.area == s.area && value.c < s.c + s.w && s.c < value.c + value.w && value.r < s.r + s.h && s.r < value.r + value.h)
				{
					list.Add(spot.Key);
				}
			}
		}
		return list;
	}

	// Removes rows (vertical) / columns (horizontal) without any button, and numbers the tray from 0.
	private static void Normalize(LModel m, bool hor)
	{
		foreach (LArea item in new LArea[2]
		{
			LArea.Large,
			LArea.Small
		})
		{
			SortedDictionary<int, int> sortedDictionary = new SortedDictionary<int, int>();
			foreach (Spot value2 in m.spots.Values)
			{
				if (value2.area == item)
				{
					int num = (hor ? value2.c : value2.r);
					int num2 = (hor ? value2.w : value2.h);
					for (int i = 0; i < num2; i++)
					{
						sortedDictionary[num + i] = 0;
					}
				}
			}
			int num3 = 0;
			List<int> list = new List<int>(sortedDictionary.Keys);
			foreach (int item2 in list)
			{
				sortedDictionary[item2] = num3++;
			}
			foreach (Spot value3 in m.spots.Values)
			{
				if (value3.area == item)
				{
					if (hor)
					{
						value3.c = sortedDictionary[value3.c];
					}
					else
					{
						value3.r = sortedDictionary[value3.r];
					}
				}
			}
		}
		List<Spot> list2 = new List<Spot>();
		foreach (Spot value4 in m.spots.Values)
		{
			if (value4.area == LArea.Tray)
			{
				list2.Add(value4);
			}
		}
		list2.Sort((Spot a, Spot b) => a.c.CompareTo(b.c));
		for (int j = 0; j < list2.Count; j++)
		{
			list2[j].c = j;
		}
	}

	private static int Extent(LModel m, LArea a, bool hor)
	{
		int num = 0;
		foreach (Spot value in m.spots.Values)
		{
			if (value.area == a)
			{
				num = Mathf.Max(num, hor ? (value.c + value.w) : (value.r + value.h));
			}
		}
		return num;
	}

	// ---------------------------------------------------------------- placement

	// Puts every button where the current layout says and sizes the window. From ApplyLayout and after each change.
	private void PlaceAll()
	{
		LModel cur = Cur;
		if (cur == null || (Object)(object)movePanel == (Object)null)
		{
			return;
		}
		bool flag = horizontal;
		int num = (editMode ? 1 : 0);
		// 2.2-b10: what the compact windows show differently (Compact.cs)
		SetCompactParts();
		// the handle buttons live in their own row (in the window or the tray)
		foreach (Button mainGizmoButton in mainGizmoButtons)
		{
			if ((Object)(object)mainGizmoButton != (Object)null)
			{
				((Component)mainGizmoButton).gameObject.SetActive(true);
			}
		}
		// 2.2 release: the handle buttons side by side, as in the left column and the tray (the small area
		// arranges them itself below)
		ArrangeGizmos(false, 26f);
		gLargeN = Extent(cur, LArea.Large, flag) + num;
		gSmallN = Extent(cur, LArea.Small, flag) + num;
		bool flag2 = cur.spots["gizmos"].area == LArea.Misc;
		float width;
		float height;
		if (!flag)
		{
			gLargeTop = 22.8f;
			gSmallTop = gLargeTop + 50f * (float)gLargeN;
			gAfterSmall = gSmallTop + SmallSize * (float)gSmallN;
			float num2 = VSliderBaseTop - gAfterSmall;
			foreach (KeyValuePair<RectTransform, float> item in sliderBase)
			{
				item.Key.anchoredPosition = new Vector2(item.Key.anchoredPosition.x, item.Value + num2);
			}
			// 2.2-b10: compact: the sliders side by side in one row
			height = PlaceVerticalSliders(gAfterSmall);
			gMiscSlotTop = height;
			if (flag2 || editMode)
			{
				height += 26f;
			}
			width = VerticalWidth;
			if (flag2)
			{
				SetMiscRect(gizmoRow, VerticalWidth / 2f, gMiscSlotTop + 12f);
			}
		}
		else
		{
			gLargeTop = GridLeft;
			gSmallLeft = HGrid + 50f * (float)gLargeN;
			width = gSmallLeft + SmallSize * (float)gSmallN + GridLeft;
			height = HHeight;
			float num3 = 1f;
			// 2.2-b10: the compact window's left column works the same way, narrower
			bool compactH = CompactH;
			foreach (string item2 in cur.misc)
			{
				switch (item2)
				{
				case "title":
					if (compactH)
					{
						PlaceCompactTitle(num3);
						num3 += MiscHeight(item2);
						break;
					}
					if ((Object)(object)titleBar != (Object)null)
					{
						titleBar.anchoredPosition = new Vector2(titleBar.anchoredPosition.x, 0f - (num3 + 11.4f));
					}
					if ((Object)(object)titleText != (Object)null)
					{
						((Graphic)titleText).rectTransform.anchoredPosition = new Vector2(((Graphic)titleText).rectTransform.anchoredPosition.x, 0f - (num3 + 18.9f));
					}
					num3 += 22.5f;
					break;
				case "sliders":
					if (compactH)
					{
						PlaceCompactSlider(speedRow, GridLeft + 2f, num3 + 10f, CMiscW - 4f);
						PlaceCompactSlider(sizeRow, GridLeft + 2f, num3 + 31f, CMiscW - 4f);
					}
					else
					{
						HSlider(speedRow, num3 + 11f);
						HSlider(sizeRow, num3 + 33f);
					}
					num3 += MiscHeight(item2);
					break;
				case "gizmos":
					SetMiscRect(gizmoRow, compactH ? (GridLeft + CMiscW / 2f) : HSliderCenter, num3 + MiscHeight(item2) / 2f);
					num3 += MiscHeight(item2);
					break;
				case "gap":
					num3 += MiscHeight(item2);
					break;
				}
			}
			if (compactH)
			{
				width += CRightW + 1f;
				PlaceRightStrip(width);
			}
		}
		foreach (LItem litem in litems)
		{
			Spot spot = cur.spots[litem.id];
			if (spot.area == LArea.Tray)
			{
				continue;
			}
			if (litem.kind == 2)
			{
				if ((Object)(object)((Transform)litem.rt).parent != (Object)(object)movePanel)
				{
					BackToWindow(litem.rt);
				}
				((Component)litem.rt).gameObject.SetActive(true);
				((Transform)litem.rt).localScale = Vector3.one;
				// 2.2 release: in the small area one icon per cell, side by side or upright
				if (spot.area == LArea.Small)
				{
					ArrangeGizmos(spot.h == 3, SmallSize);
					Rect rect = CellRect(spot);
					SetMiscRect(litem.rt, rect.center.x, rect.center.y);
				}
				continue;
			}
			float num4;
			float num5;
			float num6;
			float num7;
			if (spot.area == LArea.Large)
			{
				num4 = 50f * (float)spot.w;
				num5 = 50f * (float)spot.h;
				if (!flag)
				{
					num6 = (ColCenter[Mathf.Min(spot.c, 3)] + ColCenter[Mathf.Min(spot.c + spot.w - 1, 3)]) / 2f;
					num7 = gLargeTop + 50f * (float)spot.r + 25f * (float)spot.h;
				}
				else
				{
					num6 = HGrid + 50f * ((float)spot.c + (float)spot.w / 2f);
					num7 = GridLeft + 50f * ((float)spot.r + (float)spot.h / 2f);
				}
			}
			else
			{
				num4 = SmallSize * (float)spot.w;
				num5 = SmallSize;
				if (!flag)
				{
					num6 = GridLeft + SmallSize * ((float)spot.c + (float)spot.w / 2f);
					num7 = gSmallTop + SmallSize * ((float)spot.r + 0.5f);
				}
				else
				{
					num6 = gSmallLeft + SmallSize * ((float)spot.c + (float)spot.w / 2f);
					num7 = HHeight / 2f + SmallSize * ((float)spot.r - 1f);
				}
			}
			if ((Object)(object)((Transform)litem.rt).parent != (Object)(object)movePanel)
			{
				BackToWindow(litem.rt);
			}
			((Component)litem.rt).gameObject.SetActive(true);
			FitItem(litem, ((Transform)movePanel), num6, num7, num4, num5);
		}
		SetPanelSize(width, height);
		PlaceOrbitMenu(width, height);
		PlaceTrayItems();
		if (editMode)
		{
			DrawSlots();
		}
	}

	// Sized to the cell: a button never grows past its own design, it gets more room around its content instead.
	private static void FitItem(LItem it, Transform parent, float cx, float cy, float w, float h)
	{
		RectTransform rt = it.rt;
		float num = Mathf.Min(1f, Mathf.Min(w / it.design.x, h / it.design.y));
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(w / num, h / num);
		((Transform)rt).localScale = new Vector3(num, num, 1f);
		((Transform)rt).localRotation = Quaternion.identity;
		rt.anchoredPosition = new Vector2(cx, 0f - cy);
	}

	private static void SetMiscRect(RectTransform rt, float cx, float cy)
	{
		if (!((Object)(object)rt == (Object)null))
		{
			rt.anchorMin = new Vector2(0f, 1f);
			rt.anchorMax = new Vector2(0f, 1f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = new Vector2(cx, 0f - cy);
		}
	}

	// Back into the window, under the menus and pop-ups (they come after the buttons).
	private void BackToWindow(RectTransform rt)
	{
		if ((Object)(object)((Transform)rt).parent != (Object)(object)movePanel)
		{
			((Transform)rt).SetParent((Transform)movePanel, false);
		}
		if ((Object)(object)buttonsEnd != (Object)null)
		{
			((Transform)rt).SetSiblingIndex(((Transform)buttonsEnd).GetSiblingIndex());
		}
	}

	// The axis menu over the Orbit box, inside the window.
	private void PlaceOrbitMenu(float width, float height)
	{
		PlaceMenuAt(orbitMenu, OrbitButton, width, height);
		// 2.2-b10: the Look / Walk menu the same way
		if ((Object)(object)lookMenu != (Object)null && ((Component)lookMenu).gameObject.activeSelf)
		{
			PlaceMenuAt(lookMenu, LookButton, width, height);
		}
	}

	private void PlaceMenuAt(RectTransform orbitMenu, Button OrbitButton, float width, float height)
	{
		if ((Object)(object)orbitMenu == (Object)null || (Object)(object)OrbitButton == (Object)null)
		{
			return;
		}
		RectTransform rectTransform = (RectTransform)((Component)OrbitButton).transform;
		float num = 4f;
		float num2 = 0f - height / 2f;
		if ((Object)(object)((Transform)rectTransform).parent == (Object)(object)movePanel)
		{
			num = rectTransform.anchoredPosition.x - 25f + (horizontal ? 0f : 2f);
			num2 = rectTransform.anchoredPosition.y;
		}
		num = Mathf.Clamp(num, 4f, Mathf.Max(4f, width - orbitMenu.sizeDelta.x - 4f));
		float num3 = orbitMenu.sizeDelta.y / 2f + 2f;
		num2 = Mathf.Clamp(num2, 0f - height + num3, 0f - num3);
		orbitMenu.anchoredPosition = new Vector2(num, num2);
	}

	// ---------------------------------------------------------------- tray

	private void BuildTray()
	{
		Image component = ((Component)movePanel).GetComponent<Image>();
		tray = NewRect("HiddenTray", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component2 = ((Component)tray).GetComponent<Image>();
		if ((Object)(object)component != (Object)null)
		{
			component2.sprite = component.sprite;
			component2.type = component.type;
			((Graphic)component2).color = ((Graphic)component).color;
		}
		((Graphic)component2).raycastTarget = true;
		tray.anchorMin = new Vector2(0f, 1f);
		tray.anchorMax = new Vector2(0f, 1f);
		tray.pivot = new Vector2(0f, 1f);
		((Transform)tray).SetSiblingIndex(((Transform)buttonsEnd).GetSiblingIndex() + 1);
		Text text = NewText("TrayTitle", (Transform)tray, Translation.T("Hidden buttons"), 12, (TextAnchor)3);
		text.resizeTextForBestFit = false;
		((Graphic)text).color = TextOn;
		((Graphic)text).raycastTarget = false;
		SetRect(((Graphic)text).rectTransform, new Vector2(0f, 1f), new Vector2(8f + 50f, -12f), new Vector2(100f, 20f));
		trayContent = NewRect("TrayContent", (Transform)tray);
		trayContent.anchorMin = new Vector2(0f, 1f);
		trayContent.anchorMax = new Vector2(0f, 1f);
		trayContent.pivot = new Vector2(0f, 1f);
		trayContent.anchoredPosition = new Vector2(TrayPad, 0f - TrayHeader);
		trayHint = NewText("TrayHint", (Transform)trayContent, Translation.T("Drag buttons here to hide them"), 12, (TextAnchor)4);
		trayHint.resizeTextForBestFit = false;
		((Graphic)trayHint).color = TextOff;
		((Graphic)trayHint).raycastTarget = false;
		SetRect(((Graphic)trayHint).rectTransform, new Vector2(0f, 1f), new Vector2(100f, -25f), new Vector2(196f, 40f));
		trayDefaultButton = Clone(ResetButton, "DefaultLayout");
		// 2.2-b9: right edge 3 from the tray's (the tray is as wide as the vertical window since b8)
		PlaceButton(trayDefaultButton, (Transform)tray, VerticalWidth - 3f - 43f, 12f, 86f, 18f, Translation.T("Default layout"), ResetLayout);
		SetEnabled(trayDefaultButton, true);
		Tint(trayDefaultButton, Color.white);
		// 2.2-b9: as the tools menu's X (15, centre 14 from the right edge)
		trayCloseButton = IconButton("CloseTray", (Transform)tray, UiArt.Cross, new Vector2(0f, 1f), new Vector2(VerticalWidth - 14f, -12f), 15f);
		SmallIconColours(trayCloseButton);
		Tint(trayCloseButton, GizmoOff);
		((UnityEvent)trayCloseButton.onClick).AddListener((UnityAction)delegate
		{
			SetTrayOpen(false);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		// dragged by its empty space (and its title)
		EventTrigger trayTrigger = ((Component)tray).gameObject.AddComponent<EventTrigger>();
		trayTrigger.triggers = new List<EventTrigger.Entry>();
		trayTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 0)
			{
				trayDragging = true;
				trayDragOffset = TrayScreenTopLeft() - (Vector2)Input.mousePosition;
			}
		}));
		try
		{
			trayOpen = UiStore.Get("trayOpen") == "1";
		}
		catch (Exception)
		{
			trayOpen = false;
		}
		string text2 = "";
		try
		{
			text2 = UiStore.Get("trayPlace");
		}
		catch (Exception)
		{
		}
		ReadTrayPlace(text2);
		((Component)tray).gameObject.SetActive(false);
	}

	private bool TrayShown => editMode || trayOpen;

	private void SetTrayOpen(bool open)
	{
		trayOpen = open;
		if (open)
		{
			UiStore.Set("trayOpen", "1");
		}
		else
		{
			UiStore.Remove("trayOpen");
		}
		UpdateTrayVisible();
	}

	private void UpdateTrayVisible()
	{
		if (!((Object)(object)tray == (Object)null))
		{
			((Component)tray).gameObject.SetActive(TrayShown && IsVisible);
			((Component)trayDefaultButton).gameObject.SetActive(editMode);
			((Component)trayCloseButton).gameObject.SetActive(!editMode);
			if (TrayShown)
			{
				PlaceTray();
			}
		}
	}

	// The hidden buttons, packed into four large columns (move / rotate / scale boxes keep their size).
	private void PlaceTrayItems()
	{
		if ((Object)(object)tray == (Object)null)
		{
			return;
		}
		LModel cur = Cur;
		List<LItem> list = new List<LItem>();
		foreach (LItem litem in litems)
		{
			if (cur.spots[litem.id].area == LArea.Tray)
			{
				list.Add(litem);
			}
		}
		list.Sort((LItem a, LItem b) => cur.spots[a.id].c.CompareTo(cur.spots[b.id].c));
		List<bool[]> list2 = new List<bool[]>();
		int num = 0;
		foreach (LItem item in list)
		{
			int num2 = ((item.kind == 0 || item.kind == 2) ? item.dw : 1);
			int num3 = ((item.kind == 0) ? item.dh : 1);
			int num4 = 0;
			int num5 = 0;
			bool flag = false;
			int num6 = 0;
			while (!flag)
			{
				while (list2.Count < num6 + num3)
				{
					list2.Add(new bool[TrayColumns]);
				}
				for (int i = 0; i + num2 <= TrayColumns; i++)
				{
					bool flag2 = true;
					for (int j = 0; j < num3 && flag2; j++)
					{
						for (int k = 0; k < num2 && flag2; k++)
						{
							if (list2[num6 + j][i + k])
							{
								flag2 = false;
							}
						}
					}
					if (flag2)
					{
						num4 = i;
						num5 = num6;
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					num6++;
				}
			}
			for (int l = 0; l < num3; l++)
			{
				for (int m = 0; m < num2; m++)
				{
					list2[num5 + l][num4 + m] = true;
				}
			}
			num = Mathf.Max(num, num5 + num3);
			if ((Object)(object)((Transform)item.rt).parent != (Object)(object)trayContent)
			{
				((Transform)item.rt).SetParent((Transform)trayContent, false);
			}
			((Component)item.rt).gameObject.SetActive(true);
			if (item.kind == 2)
			{
				((Transform)item.rt).localScale = Vector3.one;
				SetMiscRect(item.rt, 50f * ((float)num4 + (float)num2 / 2f), 50f * ((float)num5 + 0.5f));
			}
			else
			{
				FitItem(item, (Transform)trayContent, 50f * ((float)num4 + (float)num2 / 2f), 50f * ((float)num5 + (float)num3 / 2f), 50f * (float)num2, 50f * (float)num3);
			}
		}
		((Component)trayHint).gameObject.SetActive(list.Count == 0);
		if ((Object)(object)trayOverlay != (Object)null)
		{
			((Transform)trayOverlay).SetAsLastSibling();
		}
		int num7 = Mathf.Max(1, num);
		trayContent.sizeDelta = new Vector2(50f * (float)TrayColumns, 50f * (float)num7);
		tray.sizeDelta = new Vector2(50f * (float)TrayColumns + 2f * TrayPad, TrayHeader + 50f * (float)num7 + TrayPad);
		if ((Object)(object)trayOverlay != (Object)null)
		{
			trayOverlay.sizeDelta = trayContent.sizeDelta;
		}
		UpdateTrayVisible();
	}

	private float CanvasScale => Mathf.Max(0.01f, ((Transform)movePanel).lossyScale.x);

	private Vector2 TrayScreenTopLeft()
	{
		Vector3[] array = new Vector3[4];
		tray.GetWorldCorners(array);
		return new Vector2(array[1].x, array[1].y);
	}

	// Kept where it was put: docked to the window or the tools menu (and moving with it), or free (screen fraction
	// of its top left corner); on screen. The first time: docked beside the window. In edit mode it moves out of
	// the way of the (larger) window.
	private void PlaceTray()
	{
		if ((Object)(object)tray == (Object)null)
		{
			return;
		}
		if (!trayHasPlace)
		{
			Vector3[] array = new Vector3[4];
			movePanel.GetWorldCorners(array);
			float num = tray.sizeDelta.x * CanvasScale;
			trayDock = 1;
			trayDockSide = ((array[0].x - num - 3f * CanvasScale >= 0f) ? 0 : 1);
			trayDockOffset = 0f;
			trayHasPlace = true;
		}
		Vector2 val = TrayTopLeft();
		Vector2 size = TraySize();
		val.x = Mathf.Clamp(val.x, 0f, Mathf.Max(0f, (float)Screen.width - size.x));
		val.y = Mathf.Clamp(val.y, size.y, (float)Screen.height);
		// 2.2-b9: also a docked tray outside edit mode (b6: only in edit mode): e.g. docked left of the window with
		// the window at the screen's left edge, it goes to the nearest free side instead of being pushed over the
		// window. A free tray stays where the user put it.
		if (editMode || trayDock != 0)
		{
			val = OutOfWindow(val, size);
			val.x = Mathf.Clamp(val.x, 0f, Mathf.Max(0f, (float)Screen.width - size.x));
			val.y = Mathf.Clamp(val.y, size.y, (float)Screen.height);
		}
		Vector3 val2 = ((Transform)movePanel).InverseTransformPoint(new Vector3(val.x, val.y, 0f));
		Rect rect = movePanel.rect;
		// 2.2 release: only a real change is written (this runs every frame while the tray is open)
		Vector2 val3 = new Vector2(val2.x - rect.xMin, val2.y - rect.yMax);
		if (Mathf.Abs(tray.anchoredPosition.x - val3.x) > 0.01f || Mathf.Abs(tray.anchoredPosition.y - val3.y) > 0.01f)
		{
			tray.anchoredPosition = val3;
		}
	}

	private Vector2 TraySize()
	{
		return new Vector2(tray.sizeDelta.x * CanvasScale, tray.sizeDelta.y * CanvasScale);
	}

	// Screen corners of a panel: x0 left, x1 right, y0 bottom, y1 top.
	private static Vector4 ScreenBox(RectTransform rt)
	{
		Vector3[] array = new Vector3[4];
		rt.GetWorldCorners(array);
		return new Vector4(array[0].x, array[2].x, array[0].y, array[2].y);
	}

	private RectTransform DockTarget(int dock)
	{
		if (dock == 1)
		{
			return movePanel;
		}
		if (dock == 2 && toolsOpen && (Object)(object)tools != (Object)null && ((Component)tools).gameObject.activeInHierarchy)
		{
			return tools;
		}
		return null;
	}

	// The tray's top left corner on screen, from its dock (or free place).
	private Vector2 TrayTopLeft()
	{
		RectTransform rectTransform = DockTarget(trayDock);
		Vector2 val = TraySize();
		if ((Object)(object)rectTransform == (Object)null)
		{
			if (trayDock != 0)
			{
				// docked to the tools menu, which is closed: stays where it last was (after a restart: on the same
				// side of the window)
				if (trayToolsLast != Vector2.zero)
				{
					return trayToolsLast;
				}
				rectTransform = movePanel;
			}
			else
			{
				return new Vector2(trayScreen.x * (float)Screen.width, trayScreen.y * (float)Screen.height);
			}
		}
		Vector4 val2 = ScreenBox(rectTransform);
		float num = DockGap * CanvasScale;
		float num2 = trayDockOffset * CanvasScale;
		switch (trayDockSide)
		{
		case 0:
			return new Vector2(val2.x - num - val.x, val2.w - num2);
		case 1:
			return new Vector2(val2.y + num, val2.w - num2);
		case 2:
			return new Vector2(val2.x + num2, val2.w + num + val.y);
		default:
			return new Vector2(val2.x + num2, val2.z - num);
		}
	}

	// A tray the window would cover (edit mode: the window grows; a docked side off the screen) moves just out of
	// the way (not saved).
	private Vector2 OutOfWindow(Vector2 tl, Vector2 size)
	{
		Vector4 val = ScreenBox(movePanel);
		float num = DockGap * CanvasScale;
		if (tl.x >= val.y || tl.x + size.x <= val.x || tl.y - size.y >= val.w || tl.y <= val.z)
		{
			return tl;
		}
		Vector2[] array = new Vector2[4]
		{
			new Vector2(val.x - num - size.x, tl.y),
			new Vector2(val.y + num, tl.y),
			new Vector2(tl.x, val.w + num + size.y),
			new Vector2(tl.x, val.z - num)
		};
		Vector2 result = tl;
		float num2 = float.MaxValue;
		foreach (Vector2 val2 in array)
		{
			bool flag = val2.x >= 0f && val2.x + size.x <= (float)Screen.width && val2.y - size.y >= 0f && val2.y <= (float)Screen.height;
			float magnitude = (val2 - tl).magnitude;
			if (flag && magnitude < num2)
			{
				num2 = magnitude;
				result = val2;
			}
		}
		return result;
	}

	// While dragged: docks to a side of the window or the tools menu when close to it, else snaps to the screen
	// edges when close to them, else free.
	private void DragTray(Vector2 tl)
	{
		Vector2 val = TraySize();
		float num = 14f;
		float num2 = DockGap * CanvasScale;
		int num3 = 0;
		int num4 = 0;
		float num5 = 0f;
		float num6 = num;
		Vector2 val2 = tl;
		for (int i = 1; i <= 2; i++)
		{
			RectTransform rectTransform = DockTarget(i);
			if ((Object)(object)rectTransform == (Object)null)
			{
				continue;
			}
			Vector4 val3 = ScreenBox(rectTransform);
			bool flag = tl.y - val.y < val3.w && tl.y > val3.z;
			bool flag2 = tl.x < val3.y && tl.x + val.x > val3.x;
			float[] array = new float[4]
			{
				flag ? Mathf.Abs(tl.x + val.x + num2 - val3.x) : float.MaxValue,
				flag ? Mathf.Abs(tl.x - val3.y - num2) : float.MaxValue,
				flag2 ? Mathf.Abs(tl.y - val.y - val3.w - num2) : float.MaxValue,
				flag2 ? Mathf.Abs(tl.y + num2 - val3.z) : float.MaxValue
			};
			for (int j = 0; j < 4; j++)
			{
				if (array[j] < num6)
				{
					num6 = array[j];
					num3 = i;
					num4 = j;
					num5 = ((j < 2) ? ((val3.w - tl.y) / CanvasScale) : ((tl.x - val3.x) / CanvasScale));
				}
			}
		}
		if (num3 != 0)
		{
			// level edges snap too (tops, bottoms / left, right ends)
			Vector4 val4 = ScreenBox(DockTarget(num3));
			float num7 = val4.w - val4.z;
			float num8 = val4.y - val4.x;
			float num9 = num / CanvasScale;
			if (num4 < 2)
			{
				if (Mathf.Abs(num5) < num9)
				{
					num5 = 0f;
				}
				else if (Mathf.Abs(num5 + val.y / CanvasScale - num7 / CanvasScale) < num9)
				{
					num5 = (num7 - val.y) / CanvasScale;
				}
			}
			else if (Mathf.Abs(num5) < num9)
			{
				num5 = 0f;
			}
			else if (Mathf.Abs(num5 + val.x / CanvasScale - num8 / CanvasScale) < num9)
			{
				num5 = (num8 - val.x) / CanvasScale;
			}
			trayDock = num3;
			trayDockSide = num4;
			trayDockOffset = num5;
			return;
		}
		if (val2.x < num)
		{
			val2.x = 0f;
		}
		else if (val2.x + val.x > (float)Screen.width - num)
		{
			val2.x = (float)Screen.width - val.x;
		}
		if (val2.y > (float)Screen.height - num)
		{
			val2.y = Screen.height;
		}
		else if (val2.y - val.y < num)
		{
			val2.y = val.y;
		}
		trayDock = 0;
		trayScreen = new Vector2(val2.x / (float)Screen.width, val2.y / (float)Screen.height);
	}

	private void SaveTrayPlace()
	{
		string text = ((trayDock == 0) ? ("free " + Inv4(trayScreen.x) + " " + Inv4(trayScreen.y)) : (((trayDock == 1) ? "window " : "tools ") + trayDockSide + " " + Inv4(trayDockOffset)));
		try
		{
			UiStore.Set("trayPlace", text);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not save the tray's place: " + ex.Message));
		}
	}

	private static string Inv4(float v)
	{
		return v.ToString("0.####", CultureInfo.InvariantCulture);
	}

	// "free x y" / "window side offset" / "tools side offset"; 2.2-b5 wrote "x y" (free).
	private void ReadTrayPlace(string text)
	{
		string[] array = (text ?? "").Split(' ');
		float result;
		float result2;
		if (array.Length == 2 && float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out result) && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result2))
		{
			trayDock = 0;
			trayScreen = new Vector2(result, result2);
			trayHasPlace = true;
		}
		else if (array.Length == 3 && float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result) && float.TryParse(array[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result2))
		{
			if (array[0] == "free")
			{
				trayDock = 0;
				trayScreen = new Vector2(result, result2);
				trayHasPlace = true;
			}
			else if (array[0] == "window" || array[0] == "tools")
			{
				trayDock = ((array[0] == "window") ? 1 : 2);
				trayDockSide = Mathf.Clamp((int)result, 0, 3);
				trayDockOffset = result2;
				trayHasPlace = true;
			}
		}
	}

	// ---------------------------------------------------------------- edit mode

	private void BuildEditOverlay()
	{
		editOverlay = NewRect("EditOverlay", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)editOverlay).GetComponent<Image>();
		((Graphic)component).color = new Color(1f, 1f, 1f, 0f);
		((Graphic)component).raycastTarget = true;
		editOverlay.anchorMin = Vector2.zero;
		editOverlay.anchorMax = Vector2.one;
		editOverlay.offsetMin = Vector2.zero;
		editOverlay.offsetMax = Vector2.zero;
		((Transform)editOverlay).SetSiblingIndex(((Transform)tray).GetSiblingIndex());
		OverlayInput(editOverlay);
		trayOverlay = NewRect("TrayOverlay", (Transform)trayContent, typeof(CanvasRenderer), typeof(Image));
		Image component2 = ((Component)trayOverlay).GetComponent<Image>();
		((Graphic)component2).color = new Color(1f, 1f, 1f, 0f);
		((Graphic)component2).raycastTarget = true;
		trayOverlay.anchorMin = new Vector2(0f, 1f);
		trayOverlay.anchorMax = new Vector2(0f, 1f);
		trayOverlay.pivot = new Vector2(0f, 1f);
		trayOverlay.anchoredPosition = Vector2.zero;
		OverlayInput(trayOverlay);
		dropMark = NewImage("DropMark", (Transform)movePanel, null, DropOk);
		((Graphic)dropMark).raycastTarget = false;
		((Component)editOverlay).gameObject.SetActive(false);
		((Component)trayOverlay).gameObject.SetActive(false);
		((Component)dropMark).gameObject.SetActive(false);
	}

	private void OverlayInput(RectTransform rt)
	{
		EventTrigger eventTrigger = ((Component)rt).gameObject.AddComponent<EventTrigger>();
		eventTrigger.triggers = new List<EventTrigger.Entry>();
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 0)
			{
				EditPress(Input.mousePosition);
			}
		}));
	}

	private void SetEditMode(bool on)
	{
		if (on == editMode)
		{
			return;
		}
		if (on)
		{
			SetFlyout(false);
			// 2.2-b8: the tools menu stays open
			if (infoOpen)
			{
				SetInfo(false);
			}
			CloseOrbitMenu(false);
		}
		else
		{
			CancelDrag();
		}
		editMode = on;
		((Component)editOverlay).gameObject.SetActive(on);
		((Component)trayOverlay).gameObject.SetActive(on);
		((Transform)trayOverlay).SetAsLastSibling();
		// 2.2-b6: over every button, wherever it came from; the tray over the overlay
		if (on)
		{
			((Transform)editOverlay).SetAsLastSibling();
			((Transform)tray).SetAsLastSibling();
		}
		else
		{
			((Transform)tray).SetSiblingIndex(((Transform)buttonsEnd).GetSiblingIndex() + 1);
		}
		PlaceAll();
		if (!on)
		{
			foreach (Image slotImage in slotImages)
			{
				((Component)slotImage).gameObject.SetActive(false);
			}
			foreach (Image dimImage in dimImages)
			{
				((Component)dimImage).gameObject.SetActive(false);
			}
			SaveModel(horizontal);
		}
		UpdateTrayVisible();
		SetPencilLook();
		if (on)
		{
			// 2.2-b8: shown as long as the i button's hint
			ShowToast(Translation.T("Drag the buttons to rearrange them. Pencil, Esc or Enter: done"), PencilButton, 3f);
		}
	}

	private void SetPencilLook()
	{
		if (!((Object)(object)PencilButton == (Object)null))
		{
			ColorBlock colors = ((Selectable)PencilButton).colors;
			colors.normalColor = (editMode ? new Color(0.45f, 0.72f, 1f, 1f) : new Color(0.82f, 0.82f, 0.82f, 1f));
			((Selectable)PencilButton).colors = colors;
		}
	}

	// Every frame: Esc ends edit mode; a drag follows the mouse; the tray follows the window and its own drag.
	private void UpdateEditLayout()
	{
		if ((Object)(object)tray == (Object)null)
		{
			return;
		}
		if (trayDragging)
		{
			if (Input.GetMouseButton(0))
			{
				DragTray((Vector2)Input.mousePosition + trayDragOffset);
			}
			else
			{
				trayDragging = false;
				SaveTrayPlace();
			}
		}
		if (((Component)tray).gameObject.activeSelf)
		{
			PlaceTray();
			if (trayDock == 2 && (Object)(object)DockTarget(2) != (Object)null)
			{
				// where it stays while the tools menu is closed
				trayToolsLast = TrayTopLeft();
			}
		}
		if (!editMode)
		{
			return;
		}
		// 2.2-b8: Enter ends edit mode too
		if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			inputGuardUntil = Time.frameCount + 10;
			if (dragItem != null || dragMisc != null)
			{
				CancelDrag();
			}
			SetEditMode(false);
			return;
		}
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			inputGuardUntil = Time.frameCount + 10;
			if (dragItem != null || dragMisc != null)
			{
				CancelDrag();
			}
			else
			{
				SetEditMode(false);
			}
			return;
		}
		if (dragItem != null || dragMisc != null)
		{
			// 2.2 release: the handle buttons turn between side by side and upright
			// (one turn per wheel flick: a quarter of a second before the wheel counts again)
			if (dragItem != null && dragItem.kind == 2 && (Input.GetMouseButtonDown(1) || (Mathf.Abs(Input.GetAxis("Mouse ScrollWheel")) > 0.01f && Time.unscaledTime >= gizmoWheelAt)))
			{
				gizmoUpright = !gizmoUpright;
				gizmoWheelAt = Time.unscaledTime + 0.25f;
			}
			if (Input.GetMouseButton(0))
			{
				DragMove(Input.mousePosition);
			}
			else
			{
				Drop();
			}
		}
	}

	private static bool Hit(RectTransform rt, Vector2 screen)
	{
		return (Object)(object)rt != (Object)null && ((Component)rt).gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, screen, (Camera)null);
	}

	// Window coordinates of a screen point: from the window's top left, y down.
	private Vector2 PanelPoint(Vector2 screen)
	{
		Vector3 val = ((Transform)movePanel).InverseTransformPoint(new Vector3(screen.x, screen.y, 0f));
		Rect rect = movePanel.rect;
		return new Vector2(val.x - rect.xMin, rect.yMax - val.y);
	}

	private void EditPress(Vector2 screen)
	{
		if (Hit((RectTransform)((Component)PencilButton).transform, screen))
		{
			SetEditMode(false);
			return;
		}
		LModel cur = Cur;
		// tray first (it lies over the window), then the window's buttons
		foreach (LItem litem in litems)
		{
			if (cur.spots[litem.id].area == LArea.Tray && Hit(litem.rt, screen))
			{
				StartDrag(litem);
				return;
			}
		}
		if (Hit(tray, screen))
		{
			trayDragging = true;
			trayDragOffset = TrayScreenTopLeft() - screen;
			return;
		}
		foreach (LItem litem2 in litems)
		{
			if (cur.spots[litem2.id].area != LArea.Tray && Hit(litem2.rt, screen))
			{
				StartDrag(litem2);
				return;
			}
		}
		// horizontal window: the title bar and the sliders can be moved up and down in the left column (2.2-b10:
		// the compact one too)
		if (horizontal)
		{
			Vector2 val = PanelPoint(screen);
			if (val.x < HGrid)
			{
				string text = MiscAt(val.y);
				if (text == "title" || text == "sliders")
				{
					dragMisc = text;
					DragMove(screen);
				}
			}
		}
	}

	private string MiscAt(float y)
	{
		float num = 1f;
		foreach (string item in Cur.misc)
		{
			float num2 = MiscHeight(item);
			if (y >= num && y < num + num2)
			{
				return item;
			}
			num += num2;
		}
		return null;
	}


	private void StartDrag(LItem it)
	{
		dragItem = it;
		if (it.kind == 2)
		{
			Spot spot = Cur.spots[it.id];
			gizmoUpright = spot.area == LArea.Small && spot.h == 3;
			ShowToast(Translation.T("Right-click or wheel: upright / side by side"), PencilButton, 3f);
		}
		// over everything while it is dragged
		Vector3 position = ((Transform)it.rt).position;
		((Transform)it.rt).SetParent((Transform)movePanel, true);
		((Transform)it.rt).SetAsLastSibling();
		((Transform)it.rt).position = position;
		DragMove(Input.mousePosition);
	}

	private void CancelDrag()
	{
		dragMisc = null;
		if ((Object)(object)dropMark != (Object)null)
		{
			((Component)dropMark).gameObject.SetActive(false);
		}
		if (dragItem != null)
		{
			LItem lItem = dragItem;
			dragItem = null;
			if (Cur.spots[lItem.id].area != LArea.Tray)
			{
				BackToWindow(lItem.rt);
			}
			PlaceAll();
		}
	}

	// Works out where the dragged button would go and shows it: the cell(s) light up (red: not allowed there), and
	// the button follows the mouse at the size it would have there.
	private void DragMove(Vector2 screen)
	{
		dragTarget = null;
		dragValid = false;
		if (dragMisc != null)
		{
			MiscTarget(screen);
			return;
		}
		LItem lItem = dragItem;
		LModel cur = Cur;
		bool flag = horizontal;
		Spot spot = null;
		if (Hit(tray, screen))
		{
			spot = new Spot
			{
				area = LArea.Tray,
				c = 999,
				r = TrayIndexAt(screen, lItem.id)
			};
		}
		else if (Hit(movePanel, screen))
		{
			Vector2 val = PanelPoint(screen);
			LArea lArea = AreaAt(val);
			if (lArea == LArea.Large)
			{
				int num = ((lItem.kind == 0) ? lItem.dw : 1);
				int num2 = ((lItem.kind == 0) ? lItem.dh : 1);
				if (!flag)
				{
					int num3 = Mathf.RoundToInt((val.x - GridLeft) / 50f - (float)num / 2f);
					int num4 = Mathf.RoundToInt((val.y - gLargeTop) / 50f - (float)num2 / 2f);
					spot = new Spot
					{
						area = LArea.Large,
						c = Mathf.Clamp(num3, 0, 4 - num),
						r = Mathf.Clamp(num4, 0, Mathf.Max(0, gLargeN - 1)),
						w = num,
						h = num2
					};
				}
				else
				{
					int num5 = Mathf.RoundToInt((val.x - HGrid) / 50f - (float)num / 2f);
					int num6 = Mathf.RoundToInt((val.y - GridLeft) / 50f - (float)num2 / 2f);
					spot = new Spot
					{
						area = LArea.Large,
						c = Mathf.Clamp(num5, 0, Mathf.Max(0, gLargeN - 1)),
						r = Mathf.Clamp(num6, 0, 2 - num2),
						w = num,
						h = num2
					};
				}
			}
			else if (lArea == LArea.Small)
			{
				float num7;
				int num8;
				int num9;
				if (!flag)
				{
					num7 = (val.x - GridLeft) / SmallSize;
					num8 = Mathf.Clamp(Mathf.FloorToInt(num7), 0, 5);
					num9 = Mathf.Clamp(Mathf.FloorToInt((val.y - gSmallTop) / SmallSize), 0, Mathf.Max(0, gSmallN - 1));
				}
				else
				{
					num7 = (val.x - gSmallLeft) / SmallSize;
					num8 = Mathf.Clamp(Mathf.FloorToInt(num7), 0, Mathf.Max(0, gSmallN - 1));
					num9 = Mathf.Clamp(Mathf.FloorToInt((val.y - (HHeight / 2f - 1.5f * SmallSize)) / SmallSize), 0, 2);
				}
				float num10 = num7 - Mathf.Floor(num7);
				int num11 = (flag ? 999 : 5);
				spot = new Spot
				{
					area = LArea.Small,
					c = num8,
					r = num9
				};
				// 2.2 release: the handle buttons take three cells, centred on the mouse
				if (lItem.kind == 2)
				{
					int num14 = (gizmoUpright ? 1 : 3);
					int num15 = (gizmoUpright ? 3 : 1);
					float num16 = (flag ? ((val.y - (HHeight / 2f - 1.5f * SmallSize)) / SmallSize) : ((val.y - gSmallTop) / SmallSize));
					spot.w = num14;
					spot.h = num15;
					spot.c = Mathf.Max(0, Mathf.RoundToInt(num7 - (float)num14 / 2f));
					spot.r = Mathf.Max(0, Mathf.RoundToInt(num16 - (float)num15 / 2f));
					if (flag)
					{
						spot.r = Mathf.Min(spot.r, 3 - num15);
					}
					else
					{
						spot.c = Mathf.Min(spot.c, 6 - num14);
						spot.r = Mathf.Min(spot.r, Mathf.Max(0, gSmallN - 1));
					}
				}
				else if (num10 > 0.75f && num8 < num11)
				{
					spot.w = 2;
				}
				else if (num10 < 0.25f && num8 > 0)
				{
					spot.c = num8 - 1;
					spot.w = 2;
				}
			}
			else if (lArea == LArea.Misc)
			{
				spot = new Spot
				{
					area = LArea.Misc,
					w = 2
				};
			}
		}
		if (spot != null)
		{
			dragTarget = spot;
			dragValid = Allowed(lItem, spot.area, flag) && CanPlace(lItem, spot);
		}
		// the button follows the mouse
		Vector2 val2 = PanelPoint(screen);
		float num12 = 50f;
		float num13 = 50f;
		if (spot != null && spot.area == LArea.Small)
		{
			num12 = SmallSize * (float)spot.w;
			num13 = SmallSize;
		}
		else if (spot != null && spot.area == LArea.Large)
		{
			num12 = 50f * (float)spot.w;
			num13 = 50f * (float)spot.h;
		}
		else if (lItem.kind == 0)
		{
			num12 = 50f * (float)lItem.dw;
			num13 = 50f * (float)lItem.dh;
		}
		if (lItem.kind == 2)
		{
			bool flag3 = spot != null && spot.area == LArea.Small;
			ArrangeGizmos(flag3 && gizmoUpright, flag3 ? SmallSize : 26f);
			SetMiscRect(lItem.rt, val2.x, val2.y);
			((Transform)lItem.rt).localScale = Vector3.one;
		}
		else
		{
			FitItem(lItem, (Transform)movePanel, val2.x, val2.y, num12, num13);
		}
		ShowDropMark(spot, dragValid);
		// 2.2-b6: the mark under the button, always in the same order (no blinking)
		((Transform)((Graphic)dropMark).rectTransform).SetAsLastSibling();
		((Transform)lItem.rt).SetAsLastSibling();
	}

	private LArea AreaAt(Vector2 p)
	{
		if (!horizontal)
		{
			if (p.y >= gLargeTop && p.y < gSmallTop)
			{
				return LArea.Large;
			}
			if (p.y >= gSmallTop && p.y < gAfterSmall)
			{
				return LArea.Small;
			}
			if (p.y >= gMiscSlotTop)
			{
				return LArea.Misc;
			}
			return LArea.None;
		}
		if (p.x < HGrid)
		{
			return LArea.Misc;
		}
		return (p.x < gSmallLeft) ? LArea.Large : LArea.Small;
	}

	// 2.2-b6: always possible in a button area: free cells, a swap with the one button there, or the buttons in
	// the way are pushed aside (horizontal window: to the right; vertical window: down).
	private bool CanPlace(LItem it, Spot target)
	{
		return target.area == LArea.Tray || target.area == LArea.Misc || InBounds(target, horizontal);
	}

	// The new places of the buttons in the dragged button's way: one swap if it fits, otherwise each button that
	// overlaps is moved just past the one that pushes it, and so on.
	private Dictionary<string, Spot> MakeRoom(LModel cur, string draggedId, Spot target)
	{
		Dictionary<string, Spot> dictionary = new Dictionary<string, Spot>();
		List<string> list = Overlaps(cur, target, draggedId);
		if (list.Count == 0)
		{
			return dictionary;
		}
		if (list.Count == 1)
		{
			Spot spot = SwapSpot(litemById[list[0]], cur.spots[draggedId], target, draggedId);
			if (spot != null)
			{
				dictionary[list[0]] = spot;
				return dictionary;
			}
		}
		bool flag = horizontal;
		Dictionary<string, Spot> dictionary2 = new Dictionary<string, Spot>();
		foreach (KeyValuePair<string, Spot> spot2 in cur.spots)
		{
			if (spot2.Key != draggedId && spot2.Value.area == target.area)
			{
				dictionary2[spot2.Key] = spot2.Value.Copy();
			}
		}
		Queue<Spot> queue = new Queue<Spot>();
		queue.Enqueue(target);
		int num = 0;
		while (queue.Count > 0 && num++ < 500)
		{
			Spot spot3 = queue.Dequeue();
			foreach (KeyValuePair<string, Spot> item in dictionary2)
			{
				Spot value = item.Value;
				if (value != spot3 && value.c < spot3.c + spot3.w && spot3.c < value.c + value.w && value.r < spot3.r + spot3.h && spot3.r < value.r + value.h)
				{
					if (flag)
					{
						value.c = spot3.c + spot3.w;
					}
					else
					{
						value.r = spot3.r + spot3.h;
					}
					dictionary[item.Key] = value;
					queue.Enqueue(value);
				}
			}
		}
		return dictionary;
	}

	// Where the other button goes when the dragged one takes its cells: the dragged one's old place.
	private Spot SwapSpot(LItem other, Spot old, Spot target, string draggedId)
	{
		if (!Allowed(other, old.area, horizontal))
		{
			return null;
		}
		// 2.2 release: the handle buttons (three cells) only swap into the tray; otherwise they are pushed aside
		if (other.kind == 2 && old.area != LArea.Tray)
		{
			return null;
		}
		Spot spot = old.Copy();
		if (old.area == LArea.Large)
		{
			spot.w = ((other.kind == 0) ? other.dw : 1);
			spot.h = ((other.kind == 0) ? other.dh : 1);
		}
		else if (old.area == LArea.Small)
		{
			spot.h = 1;
		}
		else
		{
			if (old.area != LArea.Tray)
			{
				return null;
			}
			return spot;
		}
		if (!InBounds(spot, horizontal))
		{
			return null;
		}
		// the swapped button must not land on others (the dragged one counts at its new place)
		LModel cur = Cur;
		foreach (string item in Overlaps(cur, spot, other.id))
		{
			if (item != draggedId)
			{
				return null;
			}
		}
		if (target.area == spot.area && target.c < spot.c + spot.w && spot.c < target.c + target.w && target.r < spot.r + spot.h && spot.r < target.r + target.h)
		{
			return null;
		}
		return spot;
	}

	private void Drop()
	{
		if (dragMisc != null)
		{
			string text = dragMisc;
			dragMisc = null;
			((Component)dropMark).gameObject.SetActive(false);
			if (dragTarget != null && dragValid)
			{
				LModel cur = Cur;
				cur.misc.Remove(text);
				cur.misc.Insert(Mathf.Clamp(dragTarget.r, 0, cur.misc.Count), text);
				SaveModel(horizontal);
			}
			PlaceAll();
			return;
		}
		LItem lItem = dragItem;
		Spot spot = dragTarget;
		bool flag = dragValid;
		dragItem = null;
		((Component)dropMark).gameObject.SetActive(false);
		if (spot != null && flag)
		{
			LModel cur2 = Cur;
			if (spot.area == LArea.Large || spot.area == LArea.Small)
			{
				foreach (KeyValuePair<string, Spot> item in MakeRoom(cur2, lItem.id, spot))
				{
					cur2.spots[item.Key] = item.Value;
				}
			}
			if (spot.area == LArea.Tray)
			{
				// 2.2-b6: in the tray's order where it was dropped
				List<string> list = TrayOrder(cur2, lItem.id);
				list.Insert(Mathf.Clamp(spot.r, 0, list.Count), lItem.id);
				for (int i = 0; i < list.Count; i++)
				{
					if (list[i] != lItem.id)
					{
						cur2.spots[list[i]].c = i;
					}
				}
				spot.c = list.IndexOf(lItem.id);
				spot.r = 0;
			}
			if (spot.area == LArea.Misc)
			{
				spot.c = 0;
				spot.r = 0;
				if (horizontal)
				{
					float line;
					int index = MiscDropIndex(lItem.id, PanelPoint(Input.mousePosition).y, out line, true);
					cur2.misc.Remove(lItem.id);
					cur2.misc.Remove("gap");
					cur2.misc.Insert(Mathf.Clamp(index, 0, cur2.misc.Count), lItem.id);
				}
			}
			cur2.spots[lItem.id] = spot;
			FixMiscList(cur2);
			Normalize(cur2, horizontal);
			SaveModel(horizontal);
		}
		if (Cur.spots[lItem.id].area != LArea.Tray)
		{
			BackToWindow(lItem.rt);
		}
		PlaceAll();
	}

	// The tray's buttons in their order, without skip.
	private List<string> TrayOrder(LModel m, string skip)
	{
		List<KeyValuePair<string, Spot>> list = new List<KeyValuePair<string, Spot>>();
		foreach (KeyValuePair<string, Spot> spot in m.spots)
		{
			if (spot.Value.area == LArea.Tray && spot.Key != skip)
			{
				list.Add(spot);
			}
		}
		list.Sort((KeyValuePair<string, Spot> a, KeyValuePair<string, Spot> b) => a.Value.c.CompareTo(b.Value.c));
		List<string> list2 = new List<string>();
		foreach (KeyValuePair<string, Spot> item in list)
		{
			list2.Add(item.Key);
		}
		return list2;
	}

	// Where in the tray's order a button dropped at this point goes: before or after the button under the mouse
	// (left / right half), else at the end.
	private int TrayIndexAt(Vector2 screen, string skip)
	{
		List<string> list = TrayOrder(Cur, skip);
		for (int i = 0; i < list.Count; i++)
		{
			RectTransform rt = litemById[list[i]].rt;
			if (Hit(rt, screen))
			{
				Vector3[] array = new Vector3[4];
				rt.GetWorldCorners(array);
				return (screen.x < (array[0].x + array[2].x) / 2f) ? i : (i + 1);
			}
		}
		return list.Count;
	}

	// Horizontal window: where in the left column a block dropped at y goes, measured on the column as it is now
	// (the other blocks whose middle lies above y come before it); line = where to draw the mark. noGap: the gap
	// the handle buttons left is not counted (they are coming back into it).
	private int MiscDropIndex(string id, float y, out float line, bool noGap = false)
	{
		float num = 1f;
		int num2 = 0;
		line = 1f;
		foreach (string item in Cur.misc)
		{
			float num3 = MiscHeight(item);
			if (item != id && (!noGap || item != "gap"))
			{
				if (y > num + num3 / 2f)
				{
					num2++;
					line = num + num3;
				}
				else if (num2 == 0)
				{
					line = num;
				}
			}
			num += num3;
		}
		return num2;
	}

	private void MiscTarget(Vector2 screen)
	{
		if (!Hit(movePanel, screen))
		{
			ShowDropMark(null, false);
			return;
		}
		Vector2 val = PanelPoint(screen);
		if (val.x >= HGrid)
		{
			ShowDropMark(null, false);
			return;
		}
		float num2;
		int num = MiscDropIndex(dragMisc, val.y, out num2);
		dragTarget = new Spot
		{
			area = LArea.Misc,
			r = num
		};
		dragValid = true;
		RectTransform rectTransform = ((Graphic)dropMark).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(MiscW - 8f, 3f);
		rectTransform.anchoredPosition = new Vector2(GridLeft + MiscW / 2f, 0f - num2);
		((Graphic)dropMark).color = new Color(0.45f, 0.72f, 1f, 1f);
		((Component)dropMark).gameObject.SetActive(true);
		((Transform)rectTransform).SetAsLastSibling();
	}

	private void ShowDropMark(Spot s, bool ok)
	{
		if (s == null || s.area == LArea.Tray || s.area == LArea.Misc)
		{
			((Component)dropMark).gameObject.SetActive(s != null && !ok);
			if (s == null || ok)
			{
				return;
			}
		}
		Rect rect = ((s.area == LArea.Large || s.area == LArea.Small) ? CellRect(s) : new Rect(0f, 0f, 0f, 0f));
		RectTransform rectTransform = ((Graphic)dropMark).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(rect.width - 2f, rect.height - 2f);
		rectTransform.anchoredPosition = new Vector2(rect.center.x, 0f - rect.center.y);
		((Graphic)dropMark).color = (ok ? DropOk : DropBad);
		((Component)dropMark).gameObject.SetActive(rect.width > 0f);
	}

	// A spot's rectangle in window coordinates (from the top left, y down).
	private Rect CellRect(Spot s)
	{
		if (s.area == LArea.Large)
		{
			float num = (horizontal ? (HGrid + 50f * (float)s.c) : (GridLeft + 50f * (float)s.c));
			float num2 = gLargeTop + 50f * (float)s.r;
			return new Rect(num, num2, 50f * (float)s.w, 50f * (float)s.h);
		}
		float num3 = (horizontal ? (gSmallLeft + SmallSize * (float)s.c) : (GridLeft + SmallSize * (float)s.c));
		float num4 = (horizontal ? (HHeight / 2f + SmallSize * ((float)s.r - 1.5f)) : (gSmallTop + SmallSize * (float)s.r));
		return new Rect(num3, num4, SmallSize * (float)s.w, SmallSize * (float)Mathf.Max(1, s.h));
	}

	// Dashed cells under the buttons (the empty ones show), the slot for the handle buttons, and the fixed parts
	// of the vertical window dimmed.
	private void DrawSlots()
	{
		int num = 0;
		bool flag = horizontal;
		int num2 = (flag ? 2 : gLargeN);
		int num3 = (flag ? gLargeN : 4);
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				EditSlot(num++, CellRect(new Spot
				{
					area = LArea.Large,
					c = j,
					r = i
				}));
			}
		}
		int num4 = (flag ? 3 : gSmallN);
		int num5 = (flag ? gSmallN : 6);
		for (int k = 0; k < num4; k++)
		{
			for (int l = 0; l < num5; l++)
			{
				EditSlot(num++, CellRect(new Spot
				{
					area = LArea.Small,
					c = l,
					r = k
				}));
			}
		}
		if (!flag)
		{
			EditSlot(num++, new Rect(VerticalWidth / 2f - 42f, gMiscSlotTop + 1f, 84f, 23f));
		}
		else
		{
			float num6 = 1f;
			foreach (string item in Cur.misc)
			{
				float num7 = MiscHeight(item);
				EditSlot(num++, new Rect(GridLeft + 2f, num6, MiscW - 4f, num7));
				num6 += num7;
			}
		}
		for (int m = num; m < slotImages.Count; m++)
		{
			((Component)slotImages[m]).gameObject.SetActive(false);
		}
		// vertical window: the title bar and the sliders stay where they are
		int num8 = 0;
		if (!flag)
		{
			Dim(num8++, new Rect(0f, 0f, VerticalWidth, 22f));
			Dim(num8++, new Rect(0f, gAfterSmall + 1f, VerticalWidth, Compact ? 27f : 48f));
		}
		for (int n = num8; n < dimImages.Count; n++)
		{
			((Component)dimImages[n]).gameObject.SetActive(false);
		}
	}

	private void EditSlot(int index, Rect r)
	{
		while (slotImages.Count <= index)
		{
			Image image = NewImage("Slot", (Transform)movePanel, null, SlotColor);
			((Graphic)image).raycastTarget = false;
			slotImages.Add(image);
		}
		Image image2 = slotImages[index];
		image2.sprite = DashSprite(r.width - 3f, r.height - 3f);
		image2.type = (Image.Type)0;
		RectTransform rectTransform = ((Graphic)image2).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(r.width - 3f, r.height - 3f);
		rectTransform.anchoredPosition = new Vector2(r.center.x, 0f - r.center.y);
		((Component)image2).gameObject.SetActive(true);
		// behind the buttons
		((Transform)rectTransform).SetSiblingIndex(1);
	}

	private void Dim(int index, Rect r)
	{
		while (dimImages.Count <= index)
		{
			Image image = NewImage("Locked", (Transform)movePanel, null, new Color(0.1f, 0.1f, 0.12f, 0.4f));
			((Graphic)image).raycastTarget = false;
			Image image2 = NewImage("Lock", ((Component)image).transform, UiArt.Lock, new Color(0.9f, 0.9f, 0.9f, 0.9f));
			((Graphic)image2).raycastTarget = false;
			SetRect(((Graphic)image2).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-46f, 0f), new Vector2(13f, 13f));
			dimImages.Add(image);
		}
		Image image3 = dimImages[index];
		RectTransform rectTransform = ((Graphic)image3).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = r.size;
		rectTransform.anchoredPosition = new Vector2(r.center.x, 0f - r.center.y);
		((Component)image3).gameObject.SetActive(true);
		((Transform)rectTransform).SetSiblingIndex(((Transform)editOverlay).GetSiblingIndex());
	}

	// A dashed rounded outline at twice the size it is shown, one texture per size.
	private Sprite DashSprite(float w, float h)
	{
		int num = Mathf.Max(8, Mathf.RoundToInt(w * 2f));
		int num2 = Mathf.Max(8, Mathf.RoundToInt(h * 2f));
		string key = num + "x" + num2;
		if (dashSprites.TryGetValue(key, out var value))
		{
			return value;
		}
		Color32[] array = new Color32[num * num2];
		float num3 = 2.2f;
		float num4 = 8f;
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num5 = (float)j + 0.5f;
				float num6 = (float)i + 0.5f;
				float num7 = Mathf.Min(num5, (float)num - num5);
				float num8 = Mathf.Min(num6, (float)num2 - num6);
				bool flag = false;
				if (num7 < num4 && num8 < num4)
				{
					float num9 = num4 - num7;
					float num10 = num4 - num8;
					float num11 = Mathf.Sqrt(num9 * num9 + num10 * num10);
					flag = num11 <= num4 && num11 >= num4 - num3;
				}
				else if (num8 < num3)
				{
					flag = Mathf.Repeat(num5 - num4, 12f) < 7f;
				}
				else if (num7 < num3)
				{
					flag = Mathf.Repeat(num6 - num4, 12f) < 7f;
				}
				array[i * num + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(flag ? 255u : 0u));
			}
		}
		Texture2D val = new Texture2D(num, num2, TextureFormat.ARGB32, false);
		val.SetPixels32(array);
		val.Apply(false, false);
		((Texture)val).wrapMode = TextureWrapMode.Clamp;
		Sprite val2 = Sprite.Create(val, new Rect(0f, 0f, (float)num, (float)num2), new Vector2(0.5f, 0.5f), 100f);
		dashSprites[key] = val2;
		return val2;
	}

	// ---------------------------------------------------------------- settings window

	// 2.2-b6: the settings are dragged by their empty space; they open in their usual place again.
	private bool flyoutMoved;

	private Vector2 flyoutScreen;

	private void InitFlyoutDrag()
	{
		if ((Object)(object)flyout == (Object)null)
		{
			return;
		}
		Image component = ((Component)flyout).GetComponent<Image>();
		if ((Object)(object)component != (Object)null)
		{
			((Graphic)component).raycastTarget = true;
		}
		UILib.MovableWindow movableWindow = ((Component)flyout).gameObject.AddComponent<UILib.MovableWindow>();
		movableWindow.toDrag = flyout;
		movableWindow.onDrag += delegate
		{
			Vector3[] array = new Vector3[4];
			flyout.GetWorldCorners(array);
			flyoutScreen = new Vector2(array[1].x, array[1].y);
			flyoutMoved = true;
		};
	}

	// From PlaceFlyout: true when the user has moved the settings (they stay there while open).
	private bool PlaceMovedFlyout()
	{
		if (!flyoutMoved)
		{
			return false;
		}
		Vector3 val = ((Transform)movePanel).InverseTransformPoint(new Vector3(flyoutScreen.x, flyoutScreen.y, 0f));
		Rect rect = movePanel.rect;
		PutBeside(flyout, val.x - rect.xMin, val.y - rect.yMax, VerticalWidth, flyoutHeight);
		return true;
	}

	// ---------------------------------------------------------------- defaults

	private void ResetLayout()
	{
		if (horizontal)
		{
			// 2.2-b8: the compact form stays (only the buttons go back)
			hModel = DefaultModel(true);
		}
		else
		{
			vModel = DefaultModel(false);
		}
		SaveModel(horizontal);
		PlaceAll();
		ShowToast(Translation.T("Default layout restored"), trayDefaultButton);
	}
}
