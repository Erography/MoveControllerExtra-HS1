using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;

// 2.2-b7: the compact window; 2.2-b10: Options > Compact window, for both layouts, after the user's sketches.
//  Horizontal: the left column is narrower (CMiscW): a two-row title block ("Move", then X, i, pencil, wrench,
//   gear equally spaced), the Speed / Size sliders without their icon and reset button (the icon is on the knob;
//   middle-click resets), and the handle buttons. In edit mode the three move up and down as in the full
//   horizontal window (Cur.misc). A thin dark strip at the right end is for dragging the window.
//  Vertical: the two small sliders side by side in one row at the bottom.
//  The button areas are the same as in the full windows (one layout each).
internal partial class MoveCtrlWindow
{
	private const float CMiscW = 100f;

	private const float CRightW = 7f;

	private RectTransform rightStrip;

	private readonly Image[] knobIcons = new Image[2];

	private CheckRow compactRow;

	// 2.2-b10
	private CheckRow driverCircleRow;

	// -1 not set yet, 0 full, 1 compact vertical, 2 compact horizontal
	private int compactParts = -1;

	// the vertical window's slider (anchors, pivot, x, size) as built; y comes from sliderBase
	private Vector4[] vSliderRect;

	private bool Compact => Hs1Settings.Compact;

	private bool CompactH => horizontal && Hs1Settings.Compact;

	// where the large boxes start in the horizontal window
	private float HGrid => CompactH ? (GridLeft + CMiscW + 3f) : HGridX;

	// the horizontal window's left column
	private float MiscW => CompactH ? CMiscW : HLeftWidth;

	private float MiscHeight(string id)
	{
		if (CompactH)
		{
			// 2.2-b11: the title block 3 taller, the sliders 1 closer together; the handle buttons stay put
			return (id == "title") ? 36f : ((id == "sliders") ? 41f : 26f);
		}
		return (id == "title") ? 22.5f : ((id == "sliders") ? 44f : 31f);
	}

	// From InitEditLayout (the tray exists then).
	private void InitCompact()
	{
		Image image = (((Object)(object)titleBar != (Object)null) ? ((Component)titleBar).GetComponent<Image>() : null);
		rightStrip = NewRect("RightStrip", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)rightStrip).GetComponent<Image>();
		if ((Object)(object)image != (Object)null)
		{
			component.sprite = image.sprite;
			component.type = image.type;
			((Graphic)component).color = ((Graphic)image).color;
		}
		else
		{
			((Graphic)component).color = new Color(0.257f, 0.257f, 0.287f, 1f);
		}
		((Graphic)component).raycastTarget = true;
		if ((Object)(object)titleBar != (Object)null)
		{
			((Transform)rightStrip).SetSiblingIndex(((Transform)titleBar).GetSiblingIndex());
		}
		((Component)rightStrip).gameObject.SetActive(false);
		// the slider's icon on its knob
		RectTransform[][] rows = new RectTransform[2][] { speedRow, sizeRow };
		vSliderRect = new Vector4[4];
		for (int i = 0; i < 2; i++)
		{
			RectTransform[] array = rows[i];
			if (array == null)
			{
				continue;
			}
			RectTransform obj = array[1];
			vSliderRect[i * 2] = new Vector4(obj.anchorMin.x, obj.anchorMax.x, obj.pivot.x, obj.pivot.y);
			vSliderRect[i * 2 + 1] = new Vector4(obj.anchoredPosition.x, obj.sizeDelta.x, obj.sizeDelta.y, 0f);
			Image image2 = ((Component)array[0]).GetComponent<Image>();
			Transform transform = ((Transform)array[1]).Find("Handle Slide Area/Handle");
			if ((Object)(object)image2 == (Object)null || (Object)(object)image2.sprite == (Object)null || (Object)(object)transform == (Object)null)
			{
				continue;
			}
			knobIcons[i] = NewImage("KnobIcon", transform, image2.sprite, TextOn);
			knobIcons[i].preserveAspect = true;
			((Graphic)knobIcons[i]).raycastTarget = false;
			SetRect(((Graphic)knobIcons[i]).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f));
			((Component)knobIcons[i]).gameObject.SetActive(false);
		}
	}

	// The settings checkbox.
	private void SetCompact(bool on)
	{
		Hs1Settings.Compact = on;
		Hs1Settings.Save("compactWindow", on);
		if (compactRow != null)
		{
			compactRow.value = on;
			((Behaviour)compactRow.tick).enabled = on;
		}
		if ((Object)(object)movePanel == (Object)null)
		{
			return;
		}
		FinishGesture();
		CloseEditor(false);
		CloseOrbitMenu(false);
		HideToast();
		ApplyLayout(horizontal);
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

	// What only the compact windows show (or show differently); from PlaceAll, every layout.
	private void SetCompactParts()
	{
		int num = ((!Compact) ? 0 : (horizontal ? 2 : 1));
		if (num == compactParts)
		{
			return;
		}
		compactParts = num;
		if ((Object)(object)rightStrip != (Object)null)
		{
			((Component)rightStrip).gameObject.SetActive(num == 2);
		}
		if ((Object)(object)titleText != (Object)null)
		{
			((Component)titleText).gameObject.SetActive(true);
		}
		RectTransform[][] rows = new RectTransform[2][] { speedRow, sizeRow };
		for (int i = 0; i < 2; i++)
		{
			RectTransform[] array = rows[i];
			if (array != null)
			{
				((Component)array[0]).gameObject.SetActive(num == 0);
				((Component)array[2]).gameObject.SetActive(num == 0);
				if ((Object)(object)knobIcons[i] != (Object)null)
				{
					((Component)knobIcons[i]).gameObject.SetActive(num != 0);
				}
			}
		}
	}

	// Compact horizontal: the title block at top (from the window's top), with the title bar's buttons in its
	// lower row (children of the title bar, measured from its centre).
	private void PlaceCompactTitle(float top)
	{
		float num = GridLeft + CMiscW / 2f;
		if ((Object)(object)titleBar != (Object)null)
		{
			SetRect(titleBar, new Vector2(0f, 1f), new Vector2(num, 0f - (top + 17.5f)), new Vector2(CMiscW, 34f));
		}
		if ((Object)(object)titleText != (Object)null)
		{
			SetRect(((Graphic)titleText).rectTransform, new Vector2(0f, 1f), new Vector2(num, 0f - (top + 18.9f)), new Vector2(CMiscW, 30f));
		}
		// 2.2 release: X, i, pencil, wrench, gear equally spaced (as the full horizontal title bar reads)
		Button[] array = new Button[5] { CloseButton, InfoButton, PencilButton, ToolsButton, GearButton };
		for (int i = 0; i < array.Length; i++)
		{
			StripButton(array[i], CMiscW / 5f * ((float)i - 2f), -8f);
		}
	}

	// Compact horizontal: the sliders without icon and reset button, centred on y.
	private void PlaceCompactSlider(RectTransform[] row, float x, float y, float w)
	{
		if (row != null)
		{
			RectTransform obj = row[1];
			obj.anchorMin = new Vector2(0f, 1f);
			obj.anchorMax = new Vector2(0f, 1f);
			obj.pivot = new Vector2(0f, 0.5f);
			obj.sizeDelta = new Vector2(w, 20f);
			obj.anchoredPosition = new Vector2(x, 0f - y);
		}
	}

	// The vertical window's slider as built (x and size; y is set from sliderBase).
	private void RestoreVSlider(RectTransform[] row, int i)
	{
		if (row != null && vSliderRect != null)
		{
			RectTransform obj = row[1];
			Vector4 val = vSliderRect[i * 2];
			Vector4 val2 = vSliderRect[i * 2 + 1];
			obj.anchorMin = new Vector2(val.x, 1f);
			obj.anchorMax = new Vector2(val.y, 1f);
			obj.pivot = new Vector2(val.z, val.w);
			obj.sizeDelta = new Vector2(val2.y, val2.z);
			obj.anchoredPosition = new Vector2(val2.x, obj.anchoredPosition.y);
		}
	}

	// Vertical window, after the slider rows were moved with the button areas: compact = both sliders in one row
	// under the line (returns the window height), full = as built.
	private float PlaceVerticalSliders(float afterSmall)
	{
		if (!Compact)
		{
			RestoreVSlider(speedRow, 0);
			RestoreVSlider(sizeRow, 1);
			return afterSmall + 49f;
		}
		float num = (VerticalWidth - 2f * GridLeft - 8f) / 2f;
		PlaceCompactSlider(speedRow, GridLeft + 2f, afterSmall + 14.5f, num);
		PlaceCompactSlider(sizeRow, VerticalWidth / 2f + 2f, afterSmall + 14.5f, num);
		return afterSmall + 28.5f;
	}

	// Compact horizontal: the strip at the right end (width = the window's).
	private void PlaceRightStrip(float width)
	{
		if ((Object)(object)rightStrip != (Object)null)
		{
			SetRect(rightStrip, new Vector2(0f, 1f), new Vector2(width - GridLeft - CRightW / 2f, 0f - HHeight / 2f), new Vector2(CRightW, HHeight - 2f * GridLeft));
		}
	}

	// 2.2 release: the handle buttons side by side or upright, step apart (26 in the left column and the tray,
	// one cell in the small buttons area)
	private bool gizmoUpright;

	private float gizmoWheelAt;

	private void ArrangeGizmos(bool column, float step)
	{
		if ((Object)(object)gizmoRow == (Object)null)
		{
			return;
		}
		gizmoRow.sizeDelta = (column ? new Vector2(22f, 3f * step) : new Vector2(3f * step, 22f));
		for (int i = 0; i < 3; i++)
		{
			if (!((Object)(object)mainGizmoButtons[i] == (Object)null))
			{
				((RectTransform)((Component)mainGizmoButtons[i]).transform).anchoredPosition = (column ? new Vector2(11f, 0f - (step / 2f + step * (float)i)) : new Vector2(step / 2f + step * (float)i, -11f));
			}
		}
	}

	private static void StripButton(Button b, float x, float y)
	{
		if (!((Object)(object)b == (Object)null))
		{
			RectTransform rectTransform = (RectTransform)((Component)b).transform;
			rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			rectTransform.anchoredPosition = new Vector2(x, y);
		}
	}

	// vertical slider: full width (x 0..1); horizontal slider: full height (y 0..1)
	private static void CrossAxis(RectTransform rt, bool vertical)
	{
		Vector2 anchorMin = rt.anchorMin;
		Vector2 anchorMax = rt.anchorMax;
		if (vertical)
		{
			anchorMin.x = 0f;
			anchorMax.x = 1f;
		}
		else
		{
			anchorMin.y = 0f;
			anchorMax.y = 1f;
		}
		rt.anchorMin = anchorMin;
		rt.anchorMax = anchorMax;
	}
}
