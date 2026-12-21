using System;
using System.Collections.Generic;
using System.Globalization;
using Studio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;
using Entry = UnityEngine.EventSystems.EventTrigger.Entry;

// 2.0-b10: what a box's value line shows, and what a typed value sets.
internal enum ValueKind
{
	WorldPos,
	WorldRot,
	LocalRot,
	LocalPos,
	Scale,
	// 2.0-b14: the camera's tilt (roll, degrees) and field of view
	CameraTilt,
	CameraFov,
	// 2.0-b18: the selected characters' animation speed
	AnimSpeed
}

// 2.0-b10: value readouts under the boxes (Arial Narrow), a double-click opens an input box over them, and the
// gaze point moves with the coloured Move row (on the world's axes).
internal partial class MoveCtrlWindow
{
	private sealed class ValueBox
	{
		public Button button;

		public ValueKind kind;

		// one axis; X and Z (Move XZ); or -1 = all three (Scale XYZ)
		public int[] axes;

		public Text[] texts;

		public string[] shown;

		// the full-precision text last worked out, so the fitting is only redone when the value changes
		public string[] raw;

		// where the input box goes (centre in the box) and its size
		public Vector2 editPos;

		public Vector2 editSize;

		// 2.0-b26: an input box for something else (the hand pattern number): read gives the value, apply takes the
		// typed one; whole numbers only when integer
		public Func<float> read;

		public Action<float> apply;

		public bool integer;
	}

	private readonly List<ValueBox> valueBoxes = new List<ValueBox>();

	private Font narrowFont;

	private bool narrowSqueeze;

	private Font inputFont;

	private ValueBox pressBox;

	private float pressMoved;

	private ValueBox lastClickBox;

	private float lastClickTime;

	private ValueBox editBox;

	private RectTransform editRoot;

	private readonly List<InputField> editFields = new List<InputField>();

	private int editOpenFrame;

	private bool inputNowSet;

	private bool inputNowWas;

	private int inputNowReleaseFrame = -1;

	// 2.0-b12: until this frame the game's exit dialog stays shut (Esc that closed an input box)
	private int inputGuardUntil = -1;

	internal static bool InputGuard
	{
		get
		{
			MoveCtrlWindow moveCtrlWindow = self;
			return (Object)(object)moveCtrlWindow != (Object)null && (moveCtrlWindow.editBox != null || moveCtrlWindow.HelpOpen || moveCtrlWindow.editMode || Time.frameCount <= moveCtrlWindow.inputGuardUntil);
		}
	}

	// the selected gaze point (eye target) of a character, if that is what is selected
	private GuideObject gazeGuide;

	private readonly GazeGesture gazeGesture = new GazeGesture();

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private const float DoubleClickTime = 0.4f;

	// ---- set up (end of SpawnGUI) ----

	private void SetupValueBoxes()
	{
		try
		{
			string[] array = Font.GetOSInstalledFontNames();
			if (array != null && Array.IndexOf(array, "Arial Narrow") >= 0)
			{
				narrowFont = Font.CreateDynamicFontFromOSFont("Arial Narrow", 12);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Arial Narrow: " + ex.Message));
		}
		if ((Object)(object)narrowFont == (Object)null)
		{
			// no Arial Narrow on this PC: the window's own font, squeezed a little
			narrowFont = font;
			narrowSqueeze = true;
		}
		try
		{
			inputFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
		}
		catch (Exception)
		{
		}
		if ((Object)(object)inputFont == (Object)null)
		{
			inputFont = font;
		}
		// Move XZ: X under the left arrow, Z under the right one
		Text text = NewValueText(XZMoveButton, new Vector2(-27f, -40f), 44f);
		Text text2 = NewValueText(XZMoveButton, new Vector2(27f, -40f), 44f);
		AddValueBox(XZMoveButton, ValueKind.WorldPos, new int[2] { 0, 2 }, new Text[2] { text, text2 }, new Vector2(0f, -16f), new Vector2(90f, 48f));
		// Move Y (2.0-b11): the value on the same line as Move XZ's, the arrow moves up a line
		SetLabel(YMoveButton, "↑\n" + Translation.T("Move") + "\nY\n↓\n ");
		Text text3 = NewValueText(YMoveButton, new Vector2(0f, -40f), 46f);
		AddValueBox(YMoveButton, ValueKind.WorldPos, new int[1] { 1 }, new Text[1] { text3 }, new Vector2(0f, -40f), SingleEdit);
		AddValueBox(XRotButton, ValueKind.WorldRot, 0);
		AddValueBox(YRotButton, ValueKind.WorldRot, 1);
		AddValueBox(ZRotButton, ValueKind.WorldRot, 2);
		AddValueBox(FkXButton, ValueKind.LocalRot, 0);
		AddValueBox(FkYButton, ValueKind.LocalRot, 1);
		AddValueBox(FkZButton, ValueKind.LocalRot, 2);
		AddValueBox(IkXButton, ValueKind.LocalPos, 0);
		AddValueBox(IkYButton, ValueKind.LocalPos, 1);
		AddValueBox(IkZButton, ValueKind.LocalPos, 2);
		AddValueBox(ScaleXButton, ValueKind.Scale, 0);
		AddValueBox(ScaleYButton, ValueKind.Scale, 1);
		AddValueBox(ScaleZButton, ValueKind.Scale, 2);
		// Scale XYZ: the label moves up to make room for the value
		Text text4 = MainText(ScaleAllButton);
		if ((Object)(object)text4 != (Object)null)
		{
			SetRect(((Graphic)text4).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 7f), new Vector2(46f, 26f));
		}
		Text text5 = NewValueText(ScaleAllButton, new Vector2(0f, -12f), 46f);
		AddValueBox(ScaleAllButton, ValueKind.Scale, new int[1] { -1 }, new Text[1] { text5 }, new Vector2(0f, -12f), SingleEdit);
		// 2.0-b14: camera tilt and field of view (one decimal, as in the sketch)
		AddValueBox(TiltButton, ValueKind.CameraTilt, 0);
		AddValueBox(FovButton, ValueKind.CameraFov, 1);
		// 2.0-b18: animation speed
		AddValueBox(AnimControlButton, ValueKind.AnimSpeed, 0);
		// the other value lines (Orbit's pivot name, camera boxes) use the narrow font too
		foreach (KeyValuePair<Button, Text> valueText in valueTexts)
		{
			UseNarrow(valueText.Value);
		}
	}

	private void AddValueBox(Button b, ValueKind kind, int axis)
	{
		if (!valueTexts.TryGetValue(b, out var value))
		{
			return;
		}
		AddValueBox(b, kind, new int[1] { axis }, new Text[1] { value }, new Vector2(0f, -14f), SingleEdit);
	}

	// one-line input box (2.0-b11: as roomy as a Move XZ line; it may stick out over the boxes beside it)
	private static readonly Vector2 SingleEdit = new Vector2(68f, 26f);

	private void AddValueBox(Button b, ValueKind kind, int[] axes, Text[] texts, Vector2 editPos, Vector2 editSize)
	{
		if ((Object)(object)b == (Object)null)
		{
			return;
		}
		ValueBox box = new ValueBox();
		box.button = b;
		box.kind = kind;
		box.axes = axes;
		box.texts = texts;
		box.shown = new string[texts.Length];
		box.raw = new string[texts.Length];
		box.editPos = editPos;
		box.editSize = editSize;
		foreach (Text text in texts)
		{
			UseNarrow(text, true);
		}
		valueBoxes.Add(box);
		EventTrigger eventTrigger = TriggerOf(b);
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			// 2.2-b9: an open input box on another box is applied now, before this press starts a drag (applying a
			// typed scale used the drag's own helper and ended the new drag, which left the cursor hidden)
			if (editBox != null && editBox != box && Time.frameCount != editOpenFrame)
			{
				CloseEditor(true);
			}
			if ((int)((PointerEventData)data).button == 0)
			{
				pressBox = box;
				pressMoved = 0f;
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 0)
			{
				OnValueBoxRelease(box);
			}
		}));
	}

	private Text NewValueText(Button b, Vector2 pos, float width)
	{
		Text text = NewText("Value", ((Component)b).transform, "", 12, (TextAnchor)4);
		SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 0.5f), pos, new Vector2(width, 14f));
		text.resizeTextMaxSize = 12;
		text.resizeTextForBestFit = false;
		if (!((Selectable)b).interactable)
		{
			((Graphic)text).color = TextOff;
		}
		return text;
	}

	// numeric: a fixed 12 px size (numbers get fewer decimals instead of smaller type when they're too wide)
	private void UseNarrow(Text t, bool numeric = false)
	{
		if ((Object)(object)t == (Object)null || (Object)(object)narrowFont == (Object)null)
		{
			return;
		}
		t.font = narrowFont;
		if (numeric)
		{
			t.resizeTextForBestFit = false;
			t.fontSize = 12;
			t.horizontalOverflow = (HorizontalWrapMode)1;
		}
		if (narrowSqueeze && ((Transform)((Graphic)t).rectTransform).localScale.x > 0.95f)
		{
			RectTransform rectTransform = ((Graphic)t).rectTransform;
			((Transform)rectTransform).localScale = new Vector3(0.85f, 1f, 1f);
			rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x / 0.85f, rectTransform.sizeDelta.y);
		}
	}

	// ---- every frame (from Update) ----

	private void UpdateValueBoxes()
	{
		if (pressBox != null)
		{
			if (Input.GetMouseButton(0))
			{
				pressMoved += Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y"));
			}
			else
			{
				pressBox = null;
			}
		}
		// 2.0-b12: the key that closed the box can reach the game's shortcuts a frame later than the box sees
		// it, so they stay blocked a few frames and until Enter / Esc are let go
		if (inputNowReleaseFrame >= 0 && Time.frameCount > inputNowReleaseFrame + 3 && !Input.GetKey(KeyCode.Escape) && !Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter))
		{
			inputNowReleaseFrame = -1;
			SetInputNow(false);
		}
		// 2.2 release: an Esc that closed something here (input box, edit mode, a menu, the explanations) keeps the
		// game's "exit?" dialog away for as long as it is held, not only for 10 frames
		if (Time.frameCount <= inputGuardUntil && Input.GetKey(KeyCode.Escape))
		{
			inputGuardUntil = Time.frameCount + 10;
		}
		UpdateEditor();
		// 2.2-b9: never a hidden cursor without a drag in progress and a mouse button held
		if (cursorLocked && !gesture.Active && !nodeGesture.Active && !objGesture.Active && !orbitGesture.Active && !gazeGesture.Active && !cameraGesture.Active && !Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
		{
			FinishGesture();
		}
		if (!IsVisible)
		{
			return;
		}
		foreach (ValueBox valueBox in valueBoxes)
		{
			Vector3 v;
			bool flag = ((Selectable)valueBox.button).interactable && ReadValue(valueBox.kind, out v) && SetShown(valueBox, v);
			if (!flag)
			{
				for (int i = 0; i < valueBox.texts.Length; i++)
				{
					Show(valueBox, i, "");
				}
			}
		}
	}

	private bool SetShown(ValueBox b, Vector3 v)
	{
		for (int i = 0; i < b.texts.Length; i++)
		{
			// 2.0-b14: the camera boxes show one decimal, the tilt with a degree sign
			bool camera = b.kind == ValueKind.CameraTilt || b.kind == ValueKind.CameraFov;
			// 2.0-b19: move / rotate / scale show the second and third decimal only when needed ("1.5", "1.25")
			string text = ((b.kind == ValueKind.AnimSpeed) ? FormatAnimSpeed(v.x) : (camera ? (Format(b.kind, v, b.axes[i], 1) + ((b.kind == ValueKind.CameraTilt) ? "°" : "")) : TrimZeros(Format(b.kind, v, b.axes[i]))));
			camera = camera || b.kind == ValueKind.AnimSpeed;
			if (text == b.raw[i] && b.shown[i] != "")
			{
				continue;
			}
			b.raw[i] = text;
			// 2.0-b11: three decimals; two or one when the number is too wide for the box (the value itself
			// keeps every digit, and the input box shows three)
			Text t = b.texts[i];
			string s = text;
			for (int num = 2; num >= 1 && !camera; num--)
			{
				if ((Object)(object)t == (Object)null || Fits(t, s))
				{
					break;
				}
				s = TrimZeros(Format(b.kind, v, b.axes[i], num));
			}
			// 2.2-b10: angles with a degree sign, when it still fits
			if ((b.kind == ValueKind.WorldRot || b.kind == ValueKind.LocalRot) && s != "" && ((Object)(object)t == (Object)null || Fits(t, s + "°")))
			{
				s += "°";
			}
			Show(b, i, s);
		}
		return true;
	}

	// 2.0-b19: "1.500" -> "1.5", "0.000" -> "0.0", "12.345" stays (at least one decimal is kept)
	internal static string TrimZeros(string s)
	{
		if (s == null || s.IndexOf('.') < 0)
		{
			return s;
		}
		int num = s.Length;
		while (num > 0 && s[num - 1] == '0' && s[num - 2] != '.')
		{
			num--;
		}
		return s.Substring(0, num);
	}

	private static bool Fits(Text t, string s)
	{
		try
		{
			TextGenerationSettings generationSettings = t.GetGenerationSettings(Vector2.zero);
			float num = t.cachedTextGeneratorForLayout.GetPreferredWidth(s, generationSettings) / Mathf.Max(0.01f, t.pixelsPerUnit);
			return num <= ((Graphic)t).rectTransform.rect.width - 2f;
		}
		catch (Exception)
		{
			return true;
		}
	}

	private static void Show(ValueBox b, int i, string s)
	{
		if (b.shown[i] != s && (Object)(object)b.texts[i] != (Object)null)
		{
			b.shown[i] = s;
			b.texts[i].text = s;
		}
	}

	private static string Format(ValueKind kind, Vector3 v, int axis, int decimals = 3)
	{
		string format = ((decimals >= 3) ? "0.000" : ((decimals == 2) ? "0.00" : "0.0"));
		if (axis < 0)
		{
			// Scale XYZ: the value when all three are the same, otherwise ~ their average
			bool flag = Mathf.Abs(v.x - v.y) < 0.0005f && Mathf.Abs(v.x - v.z) < 0.0005f;
			float f = (v.x + v.y + v.z) / 3f;
			return (flag ? "" : "~") + f.ToString(format, Inv);
		}
		float num = v[axis];
		switch (kind)
		{
		case ValueKind.WorldRot:
		case ValueKind.LocalRot:
		case ValueKind.CameraTilt:
			num = Mathf.DeltaAngle(0f, num);
			if (Mathf.Abs(num) < 0.0005f)
			{
				num = 0f;
			}
			// 180 and -180 are the same angle; show 180
			if (num <= -179.9995f)
			{
				num = 180f;
			}
			return num.ToString(format, Inv);
		default:
			if (Mathf.Abs(num) < 0.0005f)
			{
				num = 0f;
			}
			return num.ToString(format, Inv);
		}
	}

	// The value the box shows: the first selected object / the driving bone / the first selected node.
	private bool ReadValue(ValueKind kind, out Vector3 v)
	{
		v = Vector3.zero;
		switch (kind)
		{
		case ValueKind.WorldPos:
		case ValueKind.WorldRot:
		{
			ObjectCtrlInfo objectCtrlInfo = FirstObject();
			if (objectCtrlInfo == null)
			{
				return false;
			}
			Transform transformTarget = objectCtrlInfo.guideObject.transformTarget;
			v = ((kind == ValueKind.WorldPos) ? transformTarget.position : transformTarget.rotation.eulerAngles);
			return true;
		}
		case ValueKind.LocalRot:
		{
			List<ChangeAmount> list = RotAmounts(true);
			if (list.Count == 0)
			{
				return false;
			}
			v = list[0].rot;
			return true;
		}
		case ValueKind.LocalPos:
		{
			if ((Object)(object)gazeGuide != (Object)null)
			{
				if ((Object)(object)gazeGuide.transformTarget == (Object)null)
				{
					return false;
				}
				v = gazeGuide.transformTarget.position;
				return true;
			}
			List<ChangeAmount> list2 = PosAmounts(true);
			if (list2.Count == 0)
			{
				return false;
			}
			v = list2[0].pos;
			return true;
		}
		case ValueKind.Scale:
		{
			if (!objectsOnly)
			{
				return false;
			}
			ObjectCtrlInfo objectCtrlInfo2 = FirstObject();
			if (objectCtrlInfo2 == null)
			{
				return false;
			}
			v = objectCtrlInfo2.guideObject.changeAmount.scale;
			return true;
		}
		case ValueKind.CameraTilt:
		case ValueKind.CameraFov:
			return CameraGesture.Read(out v);
		case ValueKind.AnimSpeed:
			return ReadAnimSpeed(AllSelected, out v);
		default:
			return false;
		}
	}

	private ObjectCtrlInfo FirstObject()
	{
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			if (item != null && (Object)(object)item.guideObject != (Object)null && (Object)(object)item.guideObject.transformTarget != (Object)null)
			{
				return item;
			}
		}
		return null;
	}

	// The rotate row's values: the selected FK bones (the driving one first), rotatable IK nodes, or objects.
	private List<ChangeAmount> RotAmounts(bool firstOnly)
	{
		List<ChangeAmount> list = new List<ChangeAmount>();
		if (fkSelected)
		{
			BoneInfo activeBone = fkManagerService.ActiveBone;
			if (activeBone != null && activeBone.boneInfo != null)
			{
				list.Add(((ObjectInfo)activeBone.boneInfo).changeAmount);
			}
			if (firstOnly && list.Count > 0)
			{
				return list;
			}
			foreach (BoneInfo activeBoneInfo in fkManagerService.getActiveBoneInfos())
			{
				ChangeAmount changeAmount = ((ObjectInfo)activeBoneInfo.boneInfo).changeAmount;
				if (changeAmount != null && !list.Contains(changeAmount))
				{
					list.Add(changeAmount);
				}
			}
		}
		else if (rotIk)
		{
			foreach (GuideObject item in ikRot)
			{
				if ((Object)(object)item != (Object)null && item.changeAmount != null)
				{
					list.Add(item.changeAmount);
				}
			}
			// 2.0-b15: the FK bones behind DragDoll's wrist / ankle spheres
			foreach (BoneInfo ikFkBone in ikFkBones)
			{
				ChangeAmount changeAmount2 = ((ObjectInfo)ikFkBone.boneInfo).changeAmount;
				if (changeAmount2 != null && !list.Contains(changeAmount2))
				{
					list.Add(changeAmount2);
				}
			}
		}
		else if (objectsOnly)
		{
			AddObjectAmounts(list);
		}
		return list;
	}

	// The move row's values: IK nodes (char space) or whole objects (parent space). Item parts have none.
	private List<ChangeAmount> PosAmounts(bool firstOnly)
	{
		List<ChangeAmount> list = new List<ChangeAmount>();
		if (!fkSelected && ikSelected.Count > 0)
		{
			foreach (GuideObject item in ikSelected)
			{
				if ((Object)(object)item != (Object)null && item.changeAmount != null)
				{
					list.Add(item.changeAmount);
				}
			}
		}
		else if (objectsOnly)
		{
			AddObjectAmounts(list);
		}
		return list;
	}

	private void AddObjectAmounts(List<ChangeAmount> list)
	{
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			if (item != null && (Object)(object)item.guideObject != (Object)null && item.guideObject.changeAmount != null)
			{
				list.Add(item.guideObject.changeAmount);
			}
		}
	}

	// ---- double-click (2.2: or a single click, see the settings): input box ----

	private void OnValueBoxRelease(ValueBox box)
	{
		if (pressBox != box)
		{
			return;
		}
		pressBox = null;
		if (pressMoved > 0.3f)
		{
			lastClickBox = null;
			return;
		}
		// 2.2: "Single-click to type a number" in the settings
		if (Hs1Settings.SingleClickType || (lastClickBox == box && Time.unscaledTime - lastClickTime < DoubleClickTime))
		{
			lastClickBox = null;
			OpenEditor(box);
		}
		else
		{
			lastClickBox = box;
			lastClickTime = Time.unscaledTime;
		}
	}

	private void OpenEditor(ValueBox box)
	{
		CloseEditor(false);
		Vector3 v = Vector3.zero;
		if (Busy || !((Selectable)box.button).interactable || (box.read == null && !ReadValue(box.kind, out v)))
		{
			return;
		}
		if (box.read != null)
		{
			v.x = box.read();
		}
		editBox = box;
		editOpenFrame = Time.frameCount;
		// (the EventTrigger keeps clicks on the box's edge from reaching the box under it)
		editRoot = NewRect("ValueInput", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image), typeof(EventTrigger));
		Image component = ((Component)editRoot).GetComponent<Image>();
		component.sprite = UiArt.RoundBox;
		component.type = (Image.Type)1;
		((Graphic)component).color = new Color(0.22f, 0.22f, 0.24f, 0.97f);
		((Graphic)component).raycastTarget = true;
		// on the window itself (not inside the box), so it is drawn over the boxes beside it
		RectTransform rectTransform = (RectTransform)((Component)box.button).transform;
		Vector2 pos0 = rectTransform.anchoredPosition + box.editPos;
		if ((Object)(object)((Transform)rectTransform).parent != (Object)(object)movePanel)
		{
			// 2.0-b26: a box in the tools menu: its centre in the window's top-left-corner units
			Vector3[] array = new Vector3[4];
			rectTransform.GetWorldCorners(array);
			Vector3 val = ((Transform)movePanel).InverseTransformPoint((array[0] + array[2]) / 2f);
			Rect rect = movePanel.rect;
			pos0 = new Vector2(val.x - rect.xMin, val.y - rect.yMax) + box.editPos;
		}
		float width = movePanel.rect.width;
		if (width > box.editSize.x + 4f && (Object)(object)((Transform)rectTransform).parent == (Object)(object)movePanel)
		{
			pos0.x = Mathf.Clamp(pos0.x, box.editSize.x / 2f + 2f, width - box.editSize.x / 2f - 2f);
		}
		SetRect(editRoot, new Vector2(0f, 1f), pos0, box.editSize);
		((Transform)editRoot).SetAsLastSibling();
		editFields.Clear();
		bool flag = box.axes.Length > 1;
		for (int i = 0; i < box.axes.Length; i++)
		{
			// Move XZ: two lines, "X" and "Z" in front
			Vector2 pos = (flag ? new Vector2(7f, 11f - 22f * (float)i) : Vector2.zero);
			Vector2 size = (flag ? new Vector2(box.editSize.x - 22f, 20f) : (box.editSize - new Vector2(6f, 6f)));
			if (flag)
			{
				Text text = NewText("Axis", (Transform)editRoot, (box.axes[i] == 0) ? "X" : "Z", 13, (TextAnchor)4);
				text.font = inputFont;
				text.resizeTextForBestFit = false;
				((Graphic)text).color = new Color(0.92f, 0.92f, 0.92f, 1f);
				SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f - box.editSize.x / 2f + 9f, pos.y), new Vector2(14f, 18f));
			}
			string value = ((box.read == null) ? Format(box.kind, v, box.axes[i]).TrimStart('~') : (box.integer ? Mathf.RoundToInt(v.x).ToString(Inv) : v.x.ToString("0.###", Inv)));
			editFields.Add(NewInputField((Transform)editRoot, pos, size, value));
		}
		SetInputNow(true);
		inputNowReleaseFrame = -1;
		Focus(0);
	}

	private InputField NewInputField(Transform parent, Vector2 pos, Vector2 size, string value)
	{
		RectTransform rectTransform = NewRect("Field", parent, typeof(CanvasRenderer), typeof(Image), typeof(ValueInputField));
		SetRect(rectTransform, new Vector2(0.5f, 0.5f), pos, size);
		Image component = ((Component)rectTransform).GetComponent<Image>();
		((Graphic)component).color = new Color(0.33f, 0.33f, 0.36f, 1f);
		Text text = NewText("Text", (Transform)rectTransform, "", 13, (TextAnchor)4);
		text.font = inputFont;
		text.resizeTextForBestFit = false;
		text.supportRichText = false;
		((Graphic)text).color = Color.white;
		RectTransform rectTransform2 = ((Graphic)text).rectTransform;
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = new Vector2(2f, 0f);
		rectTransform2.offsetMax = new Vector2(-2f, 0f);
		ValueInputField component2 = ((Component)rectTransform).GetComponent<ValueInputField>();
		component2.onKey = OnEditorKey;
		component2.textComponent = text;
		((Selectable)component2).targetGraphic = (Graphic)(object)component;
		((Selectable)component2).transition = (Selectable.Transition)0;
		component2.contentType = (InputField.ContentType)3;
		component2.lineType = (InputField.LineType)0;
		component2.customCaretColor = true;
		component2.caretColor = Color.white;
		component2.selectionColor = new Color(0.35f, 0.55f, 0.95f, 0.75f);
		component2.characterLimit = 12;
		component2.text = value;
		return component2;
	}

	private void Focus(int index)
	{
		if (index < 0 || index >= editFields.Count || (Object)(object)EventSystem.current == (Object)null)
		{
			return;
		}
		InputField inputField = editFields[index];
		EventSystem.current.SetSelectedGameObject(((Component)inputField).gameObject);
		inputField.ActivateInputField();
	}

	// From the input field itself (2.0-b11): 0 = Enter, 1 = Esc, 2 = Tab.
	private void OnEditorKey(int key)
	{
		if (editBox == null)
		{
			return;
		}
		switch (key)
		{
		case 0:
			CloseEditor(true);
			break;
		case 1:
			CloseEditor(false);
			break;
		default:
		{
			if (editFields.Count < 2)
			{
				break;
			}
			int num = 0;
			for (int i = 0; i < editFields.Count; i++)
			{
				if (editFields[i].isFocused)
				{
					num = i;
				}
			}
			Focus((num + 1) % editFields.Count);
			break;
		}
		}
	}

	// Enter or a click outside: apply; Esc: cancel; Tab: the other line (Move XZ).
	private void UpdateEditor()
	{
		if (editBox == null)
		{
			return;
		}
		if (!IsVisible || (Object)(object)editRoot == (Object)null || !((Selectable)editBox.button).interactable)
		{
			CloseEditor(false);
		}
		else
		{
			if (Time.frameCount == editOpenFrame)
			{
				return;
			}
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				CloseEditor(false);
			}
			else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
			{
				CloseEditor(true);
			}
			else if ((Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) && !Contains(editRoot, (Vector2)Input.mousePosition))
			{
				CloseEditor(true);
			}
		}
	}

	private void CloseEditor(bool apply)
	{
		if (editBox == null)
		{
			return;
		}
		ValueBox valueBox = editBox;
		editBox = null;
		float[] array = new float[editFields.Count];
		bool[] array2 = new bool[editFields.Count];
		for (int i = 0; i < editFields.Count; i++)
		{
			array2[i] = (Object)(object)editFields[i] != (Object)null && TryParse(editFields[i].text, out array[i]);
		}
		editFields.Clear();
		if ((Object)(object)editRoot != (Object)null)
		{
			Object.Destroy((Object)(object)((Component)editRoot).gameObject);
			editRoot = null;
		}
		if ((Object)(object)EventSystem.current != (Object)null)
		{
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		}
		// the game's shortcuts stay blocked one more frame, so the Enter / Esc that closed the box does nothing else
		inputNowReleaseFrame = Time.frameCount;
		inputGuardUntil = Time.frameCount + 10;
		if (!apply)
		{
			return;
		}
		try
		{
			if (valueBox.apply != null)
			{
				if (array2.Length > 0 && array2[0])
				{
					valueBox.apply(valueBox.integer ? Mathf.Round(array[0]) : array[0]);
				}
				return;
			}
			ApplyValues(valueBox, array, array2);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not set the value: " + ex.Message));
		}
	}

	private static bool TryParse(string s, out float f)
	{
		f = 0f;
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		s = s.Trim().Replace(',', '.');
		return float.TryParse(s, NumberStyles.Float, Inv, out f) && !float.IsNaN(f) && !float.IsInfinity(f);
	}

	private void SetInputNow(bool on)
	{
		try
		{
			if (!Singleton<global::Studio.Studio>.IsInstance())
			{
				return;
			}
			global::Studio.Studio instance = Singleton<global::Studio.Studio>.Instance;
			if (on)
			{
				if (!inputNowSet)
				{
					inputNowWas = instance.isInputNow;
					inputNowSet = true;
				}
				instance.isInputNow = true;
			}
			else if (inputNowSet)
			{
				inputNowSet = false;
				instance.isInputNow = inputNowWas;
			}
		}
		catch (Exception)
		{
		}
	}

	// A typed value goes to every selected bone / node / object (one undo step).
	private void ApplyValues(ValueBox box, float[] values, bool[] given)
	{
		bool flag = false;
		for (int i = 0; i < given.Length; i++)
		{
			flag = flag || given[i];
		}
		if (!flag)
		{
			return;
		}
		// 2.0-b14: the camera (no undo, as in the game)
		if (box.kind == ValueKind.CameraTilt)
		{
			CameraGesture.SetTilt(values[0]);
			return;
		}
		if (box.kind == ValueKind.CameraFov)
		{
			CameraGesture.SetFov(values[0]);
			return;
		}
		// 2.0-b18: animation speed (the game's speed undo)
		if (box.kind == ValueKind.AnimSpeed)
		{
			SetAnimSpeed(values[0]);
			return;
		}
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		switch (box.kind)
		{
		case ValueKind.WorldPos:
			foreach (ObjectCtrlInfo item in AllSelected)
			{
				if (item != null && (Object)(object)item.guideObject != (Object)null && (Object)(object)item.guideObject.transformTarget != (Object)null)
				{
					Transform transformTarget = item.guideObject.transformTarget;
					Vector3 position = transformTarget.position;
					SetAxes(ref position, box.axes, values, given);
					SetWorldPos(list, item.guideObject.changeAmount, transformTarget, position);
				}
			}
			break;
		case ValueKind.WorldRot:
			foreach (ObjectCtrlInfo item2 in AllSelected)
			{
				if (item2 != null && (Object)(object)item2.guideObject != (Object)null && (Object)(object)item2.guideObject.transformTarget != (Object)null)
				{
					Transform transformTarget2 = item2.guideObject.transformTarget;
					Vector3 eulerAngles = transformTarget2.rotation.eulerAngles;
					SetAxes(ref eulerAngles, box.axes, values, given);
					Quaternion val = Quaternion.Euler(eulerAngles);
					Transform parent = transformTarget2.parent;
					Quaternion val2 = (((Object)(object)parent != (Object)null) ? (Quaternion.Inverse(parent.rotation) * val) : val);
					ChangeAmount changeAmount = item2.guideObject.changeAmount;
					Vector3 rot = changeAmount.rot;
					changeAmount.rot = val2.eulerAngles;
					list.Add(new AmountCommand.Item(changeAmount, 1, rot, changeAmount.rot));
				}
			}
			break;
		case ValueKind.LocalRot:
			foreach (ChangeAmount item3 in RotAmounts(false))
			{
				Vector3 rot2 = item3.rot;
				Vector3 v = rot2;
				SetAxes(ref v, box.axes, values, given);
				item3.rot = v;
				list.Add(new AmountCommand.Item(item3, 1, rot2, v));
			}
			break;
		case ValueKind.LocalPos:
			if ((Object)(object)gazeGuide != (Object)null)
			{
				if ((Object)(object)gazeGuide.transformTarget != (Object)null)
				{
					Vector3 position2 = gazeGuide.transformTarget.position;
					SetAxes(ref position2, box.axes, values, given);
					SetWorldPos(list, gazeGuide.changeAmount, gazeGuide.transformTarget, position2);
				}
				break;
			}
			foreach (ChangeAmount item4 in PosAmounts(false))
			{
				Vector3 pos = item4.pos;
				Vector3 v2 = pos;
				SetAxes(ref v2, box.axes, values, given);
				item4.pos = v2;
				list.Add(new AmountCommand.Item(item4, 0, pos, v2));
			}
			break;
		case ValueKind.Scale:
		{
			// like the scale reset: objects parented to the selected ones change by the same ratio
			float target = Mathf.Max(0.01f, values[0]);
			if (given[0] && objectsOnly && objGesture.Begin(AllSelected, true, box.axes[0], true))
			{
				objGesture.Reset(target);
				NodeGesture.Push(objGesture.Finish());
			}
			return;
		}
		}
		NodeGesture.Push(AmountCommand.Of(list));
	}

	private static void SetAxes(ref Vector3 v, int[] axes, float[] values, bool[] given)
	{
		for (int i = 0; i < axes.Length && i < values.Length; i++)
		{
			if (given[i] && axes[i] >= 0)
			{
				v[axes[i]] = values[i];
			}
		}
	}

	private static void SetWorldPos(List<AmountCommand.Item> list, ChangeAmount amount, Transform t, Vector3 world)
	{
		if (amount == null)
		{
			return;
		}
		Transform parent = t.parent;
		Vector3 pos = amount.pos;
		Vector3 val = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(world) : world);
		amount.pos = val;
		list.Add(new AmountCommand.Item(amount, 0, pos, val));
	}

	// ---- gaze point ----

	// Is a character's gaze point (eye target) the selected node?
	private void DetectGaze()
	{
		gazeGuide = null;
		if (fkSelected || ikSelected.Count > 0 || !Singleton<GuideObjectManager>.IsInstance() || !Singleton<global::Studio.Studio>.IsInstance())
		{
			return;
		}
		GuideObject[] selectObjects = Singleton<GuideObjectManager>.Instance.selectObjects;
		if (selectObjects == null || selectObjects.Length == 0)
		{
			return;
		}
		foreach (ObjectCtrlInfo value in Singleton<global::Studio.Studio>.Instance.dicObjectCtrl.Values)
		{
			OCIChar val = value as OCIChar;
			if (val != null && val.lookAtInfo != null)
			{
				GuideObject guideObject = val.lookAtInfo.guideObject;
				if ((Object)(object)guideObject != (Object)null && Array.IndexOf(selectObjects, guideObject) >= 0)
				{
					gazeGuide = guideObject;
					break;
				}
			}
		}
	}
}

// 2.0-b10: dragging a character's gaze point with the coloured Move row: X / Y / Z = the world's axes, Move XZ =
// the ground plane as seen from the camera (left-right, nearer-further). One undo step per drag.
internal sealed class GazeGesture
{
	private GuideObject guide;

	private Vector3 startPos;

	private Vector3 startWorld;

	private int axis;

	private Vector2 sum;

	private Vector3 camRight;

	private Vector3 camForward;

	internal bool Active { get; private set; }

	internal bool Begin(GuideObject g, int axisIndex)
	{
		Active = false;
		if ((Object)(object)g == (Object)null || (Object)(object)g.transformTarget == (Object)null || g.changeAmount == null)
		{
			return false;
		}
		guide = g;
		startPos = g.changeAmount.pos;
		startWorld = g.transformTarget.position;
		axis = axisIndex;
		sum = Vector2.zero;
		camRight = Vector3.right;
		camForward = Vector3.forward;
		Camera main = Camera.main;
		if ((Object)(object)main != (Object)null)
		{
			Vector3 right = ((Component)main).transform.right;
			right.y = 0f;
			if (right.sqrMagnitude > 1E-06f)
			{
				camRight = right.normalized;
				camForward = Vector3.Cross(camRight, Vector3.up).normalized;
			}
		}
		Active = true;
		return true;
	}

	internal void Update(Vector2 delta, float speed)
	{
		if (!Active || (Object)(object)guide == (Object)null)
		{
			return;
		}
		sum += delta;
		Vector3 val = ((axis >= 0) ? (((axis == 0) ? Vector3.right : ((axis == 1) ? Vector3.up : Vector3.forward)) * (sum.x * speed)) : ((camRight * sum.x + camForward * sum.y) * speed));
		Vector3 val2 = startWorld + val;
		Transform parent = guide.transformTarget.parent;
		guide.changeAmount.pos = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(val2) : val2);
	}

	internal ICommand Finish()
	{
		if (!Active)
		{
			return null;
		}
		Active = false;
		if ((Object)(object)guide == (Object)null || guide.changeAmount == null || guide.changeAmount.pos == startPos)
		{
			return null;
		}
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		list.Add(new AmountCommand.Item(guide.changeAmount, 0, startPos, guide.changeAmount.pos));
		return AmountCommand.Of(list);
	}
}

// 2.0-b10: undo step that puts position / rotation values straight on the nodes or objects they belong to.
internal sealed class AmountCommand : ICommand
{
	internal sealed class Item
	{
		public ChangeAmount amount;

		// 0 = position, 1 = rotation, 2 = scale (2.0-b23)
		public int field;

		public Vector3 oldValue;

		public Vector3 newValue;

		internal Item(ChangeAmount amount, int field, Vector3 oldValue, Vector3 newValue)
		{
			this.amount = amount;
			this.field = field;
			this.oldValue = oldValue;
			this.newValue = newValue;
		}
	}

	private readonly List<Item> items;

	private AmountCommand(List<Item> items)
	{
		this.items = items;
	}

	internal static ICommand Of(List<Item> items)
	{
		List<Item> list = new List<Item>();
		foreach (Item item in items)
		{
			if (item.amount != null && item.oldValue != item.newValue)
			{
				list.Add(item);
			}
		}
		return (list.Count == 0) ? null : new AmountCommand(list);
	}

	public void Do()
	{
		Set(true);
	}

	public void Redo()
	{
		Set(true);
	}

	public void Undo()
	{
		Set(false);
	}

	private void Set(bool newValues)
	{
		foreach (Item item in items)
		{
			Vector3 val = (newValues ? item.newValue : item.oldValue);
			if (item.field == 0)
			{
				item.amount.pos = val;
			}
			else if (item.field == 2)
			{
				item.amount.scale = val;
			}
			else
			{
				item.amount.rot = val;
			}
		}
	}
}

// 2.0-b11: an input field that hands Enter, Esc and Tab to the window (the plain InputField ends the edit on
// Enter / Esc by itself and ignores Tab, so the window never saw those keys).
internal sealed class ValueInputField : InputField
{
	internal Action<int> onKey;

	private readonly Event keyEvent = new Event();

	public override void OnUpdateSelected(BaseEventData eventData)
	{
		if (!isFocused)
		{
			return;
		}
		bool flag = false;
		while (Event.PopEvent(keyEvent))
		{
			if (keyEvent.rawType != EventType.KeyDown)
			{
				continue;
			}
			flag = true;
			KeyCode keyCode = keyEvent.keyCode;
			int num = ((keyCode == KeyCode.Return || keyCode == KeyCode.KeypadEnter) ? 0 : ((keyCode == KeyCode.Escape) ? 1 : ((keyCode == KeyCode.Tab) ? 2 : (-1))));
			if (num >= 0)
			{
				eventData.Use();
				if (onKey != null)
				{
					onKey(num);
				}
				return;
			}
			ProcessEvent(keyEvent);
		}
		if (flag)
		{
			UpdateLabel();
		}
		eventData.Use();
	}
}
