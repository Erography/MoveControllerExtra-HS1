using System;
using System.Collections.Generic;
using IllusionPlugin;
using Studio;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;
using InputButton = UnityEngine.EventSystems.PointerEventData.InputButton;

// 2.0-b23: the Copy/Paste tab of the tools menu.
//  Six clipboard slots (session only). Click a slot to pick it (yellow frame); the copy buttons write into the
//  picked slot, the paste buttons read from it. The letter says what a slot holds:
//    B  bones / IK nodes selected (Copy / Paste Selection)
//    C  character: pose, state, position / rotation
//    O  object: position, rotation, scale
//    G  global: world position and rotation of the selected bone, node or object
//  Middle-click on a slot empties it. Copy always takes everything; paste applies only the checked parts.
//  Every paste is one undo step.
internal partial class MoveCtrlWindow
{
	internal sealed class ClipSlot
	{
		public char kind;

		public string source = "";

		// B
		public readonly List<string> names = new List<string>();

		public bool ik;

		// C
		public CharClip chara;

		// O
		public Vector3 pos;

		public Vector3 rot;

		public Vector3 scale = Vector3.one;

		// G
		public Vector3 worldPos;

		public Quaternion worldRot = Quaternion.identity;

		public void Clear()
		{
			kind = '\0';
			source = "";
			names.Clear();
			ik = false;
			chara = null;
		}
	}

	private const int SlotCount = 6;

	// kept while the game runs (also when the window is rebuilt), gone on exit
	private static readonly ClipSlot[] slots = NewSlots();

	private static int slotIndex;

	private readonly Button[] slotButtons = new Button[SlotCount];

	private Image slotFrame;

	private Button CopyCharButton;

	private Button PasteCharButton;

	private Button CopyObjButton;

	private Button PasteObjButton;

	private Button CopyGlobalButton;

	private Button PasteGlobalButton;

	private Button ResetTransformButton;

	private CheckRow charPoseRow;

	private CheckRow charStateRow;

	private CheckRow charPlaceRow;

	// 2.0-b27: HSPE's dynamic bones and breast dynamics ("Dynamics")
	private CheckRow charHspeRow;

	// 2.0-b28: HSPE's blend shapes (face, body, clothes)
	private CheckRow charBlendRow;

	// 2.1: HSPE's breast dynamics, apart from Dynamics
	private CheckRow charBreastRow;

	private CheckRow objPosRow;

	private CheckRow objRotRow;

	private CheckRow objScaleRow;

	private CheckRow globalPosRow;

	private CheckRow globalRotRow;

	private static readonly Color SlotFrameColor = new Color(1f, 0.82f, 0.1f, 1f);

	private static readonly Color GroupColor = new Color(1f, 1f, 1f, 0.16f);

	private static ClipSlot[] NewSlots()
	{
		ClipSlot[] array = new ClipSlot[SlotCount];
		for (int i = 0; i < SlotCount; i++)
		{
			array[i] = new ClipSlot();
		}
		return array;
	}

	private static ClipSlot Slot => slots[Mathf.Clamp(slotIndex, 0, SlotCount - 1)];

	// ---- layout ----

	private void BuildClipboard(RectTransform panel)
	{
		Text text = NewText("SlotsLabel", (Transform)panel, Translation.T("Clipboard Slots"), 14, (TextAnchor)4);
		SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -39f), new Vector2(ToolsWidth - 14f, 20f));
		// 2.0-b24: a yellow rounded outline around the picked slot
		slotFrame = NewImage("SlotFrame", (Transform)panel, UiArt.RoundFrame, SlotFrameColor);
		slotFrame.type = (Image.Type)1;
		for (int i = 0; i < SlotCount; i++)
		{
			int index = i;
			Button button = Clone(ResetButton, "Slot" + (i + 1));
			PlaceButton(button, (Transform)panel, 22f + 32f * (float)i, 60f, 26f, 26f, "", delegate
			{
				PickSlot(index);
			});
			Text text2 = MainText(button);
			if ((Object)(object)text2 != (Object)null)
			{
				text2.resizeTextForBestFit = false;
				text2.fontSize = 15;
				text2.fontStyle = (FontStyle)1;
			}
			EventTrigger eventTrigger = TriggerOf(button);
			eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
			{
				if ((int)((PointerEventData)data).button == 2 && !Busy)
				{
					slots[index].Clear();
					slotIndex = index;
					RefreshSlots();
					ShowToast(string.Format(Translation.T("Slot {0} emptied"), index + 1), slotButtons[index]);
				}
				else if ((int)((PointerEventData)data).button == 1 && !Busy)
				{
					PasteFromSlot(index);
				}
			}));
			slotButtons[i] = button;
			// 2.0-b24: the clone starts greyed (Reset is greyed while nothing is selected); slots always work
			SetEnabled(button, true);
		}
		// Bones (Copy / Paste Selection)
		// 2.0-b28: everything a little closer, to fit the Blendshapes row
		Group(panel, "BonesGroup", 79f, 127f);
		GroupLetter(panel, 'B', 89f);
		Text text3 = NewText("BonesLabel", (Transform)panel, Translation.T("Bones"), 14, (TextAnchor)4);
		SetRect(((Graphic)text3).rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -89f), new Vector2(120f, 20f));
		// the number of selected bones (or IK nodes), right of "Bones"
		countText = NewText("Count", (Transform)panel, "", 14, (TextAnchor)5);
		countText.resizeTextForBestFit = false;
		RectTransform rectTransform = ((Graphic)countText).rectTransform;
		rectTransform.anchorMin = new Vector2(1f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(1f, 0.5f);
		rectTransform.anchoredPosition = new Vector2(-10f, -89f);
		rectTransform.sizeDelta = new Vector2(40f, 20f);
		PlaceHalf(CopySelButton, panel, 0, 111f, Translation.T("Copy Selection"), CopySelection);
		PlaceHalf(PasteSelButton, panel, 1, 111f, Translation.T("Paste Selection"), PasteSelection);
		// Character
		Group(panel, "CharGroup", 132f, 244f);
		GroupLetter(panel, 'C', 142f);
		Header(panel, "Character", 142f, delegate
		{
			CheckAll(charPoseRow, charStateRow, charPlaceRow, charHspeRow, charBlendRow, charBreastRow);
		});
		charPoseRow = ClipCheck(panel, "Pose", 152f, 0, "clipCharPose");
		charStateRow = ClipCheck(panel, "State", 152f, 1, "clipCharState");
		// 2.0-b27: "Position" (still position and rotation) beside "Dynamics" (HSPE); 2.0-b28: "Blendshapes" (HSPE)
		charPlaceRow = ClipCheck(panel, "Position", 173f, 0, "clipCharPlace");
		charHspeRow = ClipCheck(panel, "Dynamics", 173f, 1, "clipCharHspe");
		charBlendRow = ClipCheck(panel, "Blendshapes", 194f, 0, "clipCharBlend");
		charBreastRow = ClipCheck(panel, "Breasts", 194f, 1, "clipCharBreasts");
		if (!HspeBridge.Available)
		{
			SetRow(charBreastRow, false, false);
			SetRow(charHspeRow, false, false);
			SetRow(charBlendRow, false, false);
		}
		CopyCharButton = Clone(ResetButton, "CopyCharacter");
		PasteCharButton = Clone(ResetButton, "PasteCharacter");
		PlaceHalf(CopyCharButton, panel, 0, 228f, Translation.T("Copy"), CopyCharacter);
		PlaceHalf(PasteCharButton, panel, 1, 228f, Translation.T("Paste"), PasteCharacter);
		// Object
		Group(panel, "ObjGroup", 249f, 339f);
		GroupLetter(panel, 'O', 259f);
		Header(panel, "Object", 259f, delegate
		{
			CheckAll(objPosRow, objRotRow, objScaleRow);
		});
		objPosRow = ClipCheck(panel, "Position", 269f, 0, "clipObjPos");
		objRotRow = ClipCheck(panel, "Rotation", 269f, 1, "clipObjRot");
		objScaleRow = ClipCheck(panel, "Scale", 290f, -1, "clipObjScale");
		CopyObjButton = Clone(ResetButton, "CopyObject");
		PasteObjButton = Clone(ResetButton, "PasteObject");
		PlaceHalf(CopyObjButton, panel, 0, 323f, Translation.T("Copy"), CopyObject);
		PlaceHalf(PasteObjButton, panel, 1, 323f, Translation.T("Paste"), PasteObject);
		// Global alignment
		Group(panel, "GlobalGroup", 344f, 413f);
		GroupLetter(panel, 'G', 354f);
		Header(panel, "Global Alignment", 354f, delegate
		{
			CheckAll(globalPosRow, globalRotRow);
		});
		globalPosRow = ClipCheck(panel, "Position", 364f, 0, "clipGlobalPos");
		globalRotRow = ClipCheck(panel, "Rotation", 364f, 1, "clipGlobalRot");
		CopyGlobalButton = Clone(ResetButton, "CopyGlobal");
		PasteGlobalButton = Clone(ResetButton, "PasteGlobal");
		PlaceHalf(CopyGlobalButton, panel, 0, 397f, Translation.T("Copy Global"), CopyGlobal);
		PlaceHalf(PasteGlobalButton, panel, 1, 397f, Translation.T("Paste Global"), PasteGlobal);
		// Reset Transform (yellow)
		ResetTransformButton = Clone(ResetButton, "ResetTransform");
		PlaceButton(ResetTransformButton, (Transform)panel, ToolsWidth / 2f, 434f, 193f, 23f, Translation.T("Reset Transform"), delegate
		{
			ResetTransform(ResetTransformButton);
		});
		Tint(ResetTransformButton, new Color(1f, 0.88f, 0.42f, 1f));
		RefreshSlots();
	}

	// 2.0-b32: the group's clipboard letter at its top left, level with the title, in the slots' style (always
	// English, like the slots), so the letters can be read in any language.
	private void GroupLetter(RectTransform panel, char letter, float y)
	{
		Text text = NewText("Letter" + letter, (Transform)panel, letter.ToString(), 15, (TextAnchor)4);
		text.resizeTextForBestFit = false;
		text.fontStyle = (FontStyle)1;
		// 2.0-b34: bold makes them look darker than the titles in the same colour, so a lighter grey (the text
		// colour 35 % of the way to the group's background)
		Color textOn = TextOn;
		Color val = Color.Lerp(textOn, new Color(0.76f, 0.76f, 0.76f, textOn.a), 0.35f);
		val.a = textOn.a;
		((Graphic)text).color = val;
		((Graphic)text).raycastTarget = false;
		SetRect(((Graphic)text).rectTransform, new Vector2(0f, 1f), new Vector2(15f, 0f - y), new Vector2(20f, 20f));
	}

	// A rounded, slightly lighter area behind a group of controls.
	private void Group(RectTransform panel, string name, float top, float bottom)
	{
		Image image = NewImage(name, (Transform)panel, UiArt.RoundBox, GroupColor);
		image.type = (Image.Type)1;
		RectTransform rectTransform = ((Graphic)image).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, 0f - top);
		rectTransform.sizeDelta = new Vector2(-4f, bottom - top);
	}

	// The group title, with a small "All" button on the right that checks (or unchecks) the whole group.
	private void Header(RectTransform panel, string title, float y, UnityAction all)
	{
		Text text = NewText(title + "Label", (Transform)panel, Translation.T(title), 14, (TextAnchor)4);
		SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 1f), new Vector2(-8f, 0f - y), new Vector2(128f, 20f));
		Button button = Clone(ResetButton, title + "All");
		PlaceButton(button, (Transform)panel, ToolsWidth - 26f, y, 38f, 17f, Translation.T("All"), all);
		Text text2 = MainText(button);
		if ((Object)(object)text2 != (Object)null)
		{
			text2.resizeTextMaxSize = 12;
		}
		// 2.0-b24: always clickable
		SetEnabled(button, true);
	}

	// A check box row: col 0 = left half, 1 = right half, -1 = full width. Remembered in the modprefs.
	private CheckRow ClipCheck(RectTransform panel, string label, float top, int col, string key)
	{
		bool value = ModPrefs.GetBool(Hs1Settings.Section, key, true, true);
		CheckRow checkRow = CheckBox(panel, Translation.T(label), top, value, delegate(bool v)
		{
			Hs1Settings.Save(key, v);
		});
		RectTransform rectTransform = (RectTransform)((Component)checkRow.button).transform;
		rectTransform.anchorMin = new Vector2((col == 1) ? 0.5f : 0f, 1f);
		rectTransform.anchorMax = new Vector2((col == 0) ? 0.5f : 1f, 1f);
		rectTransform.offsetMin = new Vector2((col == 1) ? 2f : 8f, rectTransform.offsetMin.y);
		rectTransform.offsetMax = new Vector2((col == 0) ? (-2f) : (-8f), rectTransform.offsetMax.y);
		checkRow.label.resizeTextMaxSize = 13;
		checkRow.label.fontSize = 13;
		// 2.0-b26: only as wide as box + label (the rest drags the window)
		ShrinkRow(checkRow);
		rowKeys[checkRow] = key;
		return checkRow;
	}

	private readonly Dictionary<CheckRow, string> rowKeys = new Dictionary<CheckRow, string>();

	private void CheckAll(params CheckRow[] rows)
	{
		bool flag = true;
		foreach (CheckRow checkRow in rows)
		{
			flag &= checkRow != null && checkRow.value;
		}
		foreach (CheckRow checkRow2 in rows)
		{
			if (checkRow2 != null && checkRow2.value == flag)
			{
				checkRow2.value = !flag;
				((Behaviour)checkRow2.tick).enabled = !flag;
				if (rowKeys.TryGetValue(checkRow2, out var value))
				{
					Hs1Settings.Save(value, !flag);
				}
			}
		}
	}

	// Copy / Paste buttons inside a group (a little narrower than the half-width buttons of the main window).
	private void PlaceHalf(Button b, RectTransform panel, int col, float y, string label, UnityAction onClick)
	{
		PlaceButton(b, (Transform)panel, (col == 0) ? 52f : (ToolsWidth - 52f), y, 93f, 23f, label, onClick);
	}

	// ---- slots ----

	private void PickSlot(int index)
	{
		slotIndex = index;
		RefreshSlots();
		ShowToast(Describe(index), slotButtons[index]);
	}

	// 2.0: right-click on a filled slot picks it and pastes it at once, as its group's Paste button would (the
	// checked parts, on everything selected, one undo step). An empty slot is only picked; with nothing to paste
	// on, the slot is picked and a pop-up says so.
	private bool clipNodes;

	private void PasteFromSlot(int index)
	{
		slotIndex = index;
		RefreshSlots();
		bool flag;
		switch (slots[index].kind)
		{
		case 'B':
			flag = clipNodes || AllSelected.Count > 0;
			if (flag)
			{
				PasteSelection();
			}
			break;
		case 'C':
			flag = CharTargets().Count > 0;
			if (flag)
			{
				PasteCharacter();
			}
			break;
		case 'O':
			flag = AllSelected.Count > 0;
			if (flag)
			{
				PasteObject();
			}
			break;
		case 'G':
			flag = GlobalSource() != null;
			if (flag)
			{
				PasteGlobal();
			}
			break;
		default:
			ShowToast(Describe(index), slotButtons[index]);
			return;
		}
		if (!flag)
		{
			ShowToast(Translation.T("Nothing selected to paste on"), slotButtons[index]);
		}
	}

	private static string KindName(char kind)
	{
		return kind switch
		{
			'B' => Translation.T("Bones"),
			'C' => Translation.T("Character"),
			'O' => Translation.T("Object"),
			'G' => Translation.T("Global"),
			_ => "",
		};
	}

	private static string Describe(int index)
	{
		ClipSlot clipSlot = slots[index];
		string text = string.Format(Translation.T("Slot {0}"), index + 1) + ": ";
		if (clipSlot.kind == '\0')
		{
			return text + Translation.T("empty");
		}
		text += KindName(clipSlot.kind);
		if (clipSlot.kind == 'B')
		{
			text = text + " (" + clipSlot.names.Count + ")";
		}
		if (!string.IsNullOrEmpty(clipSlot.source))
		{
			text = text + ", " + clipSlot.source;
		}
		return text;
	}

	private void RefreshSlots()
	{
		for (int i = 0; i < SlotCount; i++)
		{
			Button button = slotButtons[i];
			if ((Object)(object)button == (Object)null)
			{
				continue;
			}
			Text text = MainText(button);
			if ((Object)(object)text != (Object)null)
			{
				text.text = ((slots[i].kind == '\0') ? "" : slots[i].kind.ToString());
			}
			if (i == slotIndex && (Object)(object)slotFrame != (Object)null)
			{
				RectTransform rectTransform = (RectTransform)((Component)button).transform;
				RectTransform rectTransform2 = ((Graphic)slotFrame).rectTransform;
				rectTransform2.anchorMin = rectTransform.anchorMin;
				rectTransform2.anchorMax = rectTransform.anchorMax;
				rectTransform2.pivot = rectTransform.pivot;
				rectTransform2.anchoredPosition = rectTransform.anchoredPosition;
				rectTransform2.sizeDelta = rectTransform.sizeDelta + new Vector2(6f, 6f);
				((Transform)rectTransform2).SetAsLastSibling();
			}
		}
	}

	// Called with the other enables, every frame the window is open.
	private void UpdateClipButtons(bool nodes)
	{
		char kind = Slot.kind;
		clipNodes = nodes;
		SetEnabled(CopySelButton, nodes);
		SetEnabled(PasteSelButton, kind == 'B' && (nodes || AllSelected.Count > 0));
		SetEnabled(CopyCharButton, CharSource() != null);
		SetEnabled(PasteCharButton, kind == 'C' && CharTargets().Count > 0);
		SetEnabled(CopyObjButton, AllSelected.Count > 0);
		SetEnabled(PasteObjButton, kind == 'O' && AllSelected.Count > 0);
		SetEnabled(CopyGlobalButton, GlobalSource() != null);
		SetEnabled(PasteGlobalButton, kind == 'G' && GlobalSource() != null);
		SetEnabled(ResetTransformButton, fkSelected || ikSelected.Count > 0 || (Singleton<GuideObjectManager>.IsInstance() && Singleton<GuideObjectManager>.Instance.selectObjects != null && Singleton<GuideObjectManager>.Instance.selectObjects.Length > 0));
	}

	private void Copied(Button near)
	{
		RefreshSlots();
		ShowToast(string.Format(Translation.T("Copied to slot {0}"), slotIndex + 1) + ": " + KindName(Slot.kind), near);
	}

	private void Pasted(Button near, int count)
	{
		ShowToast(string.Format(Translation.T("Pasted from slot {0}"), slotIndex + 1) + ((count > 1) ? (" (" + count + ")") : ""), near);
	}

	private static string NameOf(ObjectCtrlInfo info)
	{
		try
		{
			if (info != null && (Object)(object)info.treeNodeObject != (Object)null)
			{
				return info.treeNodeObject.textName ?? "";
			}
		}
		catch (Exception)
		{
		}
		return "";
	}

	// ---- Character ----

	// The character copied from: the first selected one, or the one whose bones / IK nodes are selected.
	private OCIChar CharSource()
	{
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			if (item is OCIChar result)
			{
				return result;
			}
		}
		if (fkSelected && fkManagerService.Owner is OCIChar result2)
		{
			return result2;
		}
		if (ikSelected.Count > 0 && ikChar.TryGetValue(ikSelected[0], out var value))
		{
			return value;
		}
		return null;
	}

	// Pasted to: every selected character (or the one being posed).
	private List<OCIChar> CharTargets()
	{
		List<OCIChar> list = SelectedChars();
		if (list.Count == 0)
		{
			OCIChar oCIChar = CharSource();
			if (oCIChar != null)
			{
				list.Add(oCIChar);
			}
		}
		return list;
	}

	private void CopyCharacter()
	{
		OCIChar oCIChar = CharSource();
		if (oCIChar == null)
		{
			return;
		}
		CharClip charClip;
		try
		{
			charClip = CharClip.Of(oCIChar);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] copy character: " + ex));
			return;
		}
		ClipSlot slot = Slot;
		slot.Clear();
		slot.kind = 'C';
		slot.chara = charClip;
		slot.source = charClip.name;
		Copied(CopyCharButton);
	}

	private void PasteCharacter()
	{
		ClipSlot slot = Slot;
		if (slot.kind != 'C' || slot.chara == null)
		{
			return;
		}
		bool value = charPoseRow.value;
		bool value2 = charStateRow.value;
		bool value3 = charPlaceRow.value;
		bool value4 = charHspeRow.value && charHspeRow.enabled;
		bool value5 = charBlendRow.value && charBlendRow.enabled;
		bool value6 = charBreastRow.value && charBreastRow.enabled;
		if (!value && !value2 && !value3 && !value4 && !value5 && !value6)
		{
			ShowToast(Translation.T("Nothing is checked"), PasteCharButton);
			return;
		}
		List<OCIChar> list = CharTargets();
		List<CharPasteCommand.Item> list2 = new List<CharPasteCommand.Item>();
		bool flag = false;
		string note = "";
		List<OCIChar> retarget = new List<OCIChar>();
		foreach (OCIChar item in list)
		{
			try
			{
				CharClip old = CharClip.Of(item);
				slot.chara.Apply(item, value, value2, value3, value4, value5, value6);
				list2.Add(new CharPasteCommand.Item(item, old, slot.chara));
				flag |= value && item.oiCharInfo.sex != slot.chara.sex;
				if (value && item.oiCharInfo.sex != slot.chara.sex)
				{
					note = CharClip.lastNote;
					if (CharClip.lastWantsRetarget)
					{
						retarget.Add(item);
					}
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[MoveController] paste character: " + ex));
			}
		}
		if (retarget.Count > 0)
		{
			// 2.0-b30: one Retarget group for all of them
			string text = RetargetBridge.Start(slot.chara.source, retarget);
			note = ((text == "") ? "animation followed through Animation Retarget" : text);
		}
		if (list2.Count > 0)
		{
			NodeGesture.Push(new CharPasteCommand(list2, value, value2, value3, value4, value5, value6));
		}
		RefreshCharPanels();
		if (flag)
		{
			// 2.0-b29: the other sex: FK by bone name; the animation through the Animation Retargeter or not at all
			ShowToast(Translation.T("Pasted to the other sex: FK by bone name") + ((note != "") ? ("; " + Translation.T(note)) : ""), PasteCharButton);
		}
		else
		{
			Pasted(PasteCharButton, list2.Count);
		}
	}

	// The game's character panels show the new values when they are open.
	internal static void RefreshCharPanels()
	{
		try
		{
			MPCharCtrl mPCharCtrl = Object.FindObjectOfType<MPCharCtrl>();
			if ((Object)(object)mPCharCtrl != (Object)null && ((Behaviour)mPCharCtrl).isActiveAndEnabled)
			{
				mPCharCtrl.UpdateInfo();
			}
		}
		catch (Exception)
		{
		}
		RefreshAnimePanel();
	}

	// ---- Object ----

	private void CopyObject()
	{
		ObjectCtrlInfo objectCtrlInfo = ((AllSelected.Count > 0) ? AllSelected[0] : null);
		if (objectCtrlInfo == null || (Object)(object)objectCtrlInfo.guideObject == (Object)null)
		{
			return;
		}
		ChangeAmount changeAmount = objectCtrlInfo.guideObject.changeAmount;
		ClipSlot slot = Slot;
		slot.Clear();
		slot.kind = 'O';
		slot.pos = changeAmount.pos;
		slot.rot = changeAmount.rot;
		slot.scale = changeAmount.scale;
		slot.source = NameOf(objectCtrlInfo);
		Copied(CopyObjButton);
	}

	private void PasteObject()
	{
		ClipSlot slot = Slot;
		if (slot.kind != 'O')
		{
			return;
		}
		bool value = objPosRow.value;
		bool value2 = objRotRow.value;
		bool value3 = objScaleRow.value;
		if (!value && !value2 && !value3)
		{
			ShowToast(Translation.T("Nothing is checked"), PasteObjButton);
			return;
		}
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		int num = 0;
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			GuideObject guideObject = item?.guideObject;
			if ((Object)(object)guideObject == (Object)null)
			{
				continue;
			}
			ChangeAmount changeAmount = guideObject.changeAmount;
			num++;
			if (value && guideObject.enablePos)
			{
				list.Add(new AmountCommand.Item(changeAmount, 0, changeAmount.pos, slot.pos));
				changeAmount.pos = slot.pos;
			}
			if (value2 && guideObject.enableRot)
			{
				list.Add(new AmountCommand.Item(changeAmount, 1, changeAmount.rot, slot.rot));
				changeAmount.rot = slot.rot;
			}
			if (value3 && guideObject.enableScale)
			{
				list.Add(new AmountCommand.Item(changeAmount, 2, changeAmount.scale, slot.scale));
				changeAmount.scale = slot.scale;
			}
		}
		NodeGesture.Push(AmountCommand.Of(list));
		Pasted(PasteObjButton, num);
	}

	// 2.0-b24: like HSUS's Reset Transform: every selected node (the game's selection: objects, FK bones, IK
	// nodes, the gaze point; plus the bones and IK nodes Move Controller selects with Shift) gets position 0,
	// rotation 0 and scale 1, where it has them (FK bones: rotation only). One undo step.
	private List<GuideObject> ResetTargets()
	{
		List<GuideObject> list = new List<GuideObject>();
		if (Singleton<GuideObjectManager>.IsInstance())
		{
			GuideObject[] selectObjects = Singleton<GuideObjectManager>.Instance.selectObjects;
			if (selectObjects != null)
			{
				foreach (GuideObject g in selectObjects)
				{
					AddOnce(list, g);
				}
			}
		}
		if (fkSelected)
		{
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				if (Usable(orderedBoneInfo))
				{
					AddOnce(list, orderedBoneInfo.guideObject);
				}
			}
		}
		foreach (GuideObject item in ikSelected)
		{
			AddOnce(list, item);
		}
		return list;
	}

	// 2.1: also Ctrl+click on Reset XYZ (near = the button the message shows over)
	private void ResetTransform(Button near)
	{
		// DragDoll: start from the pose on screen
		if (fkSelected)
		{
			DragDollBridge.Prepare(fkManagerService.Owner);
		}
		List<AmountCommand.Item> list = new List<AmountCommand.Item>();
		foreach (GuideObject guideObject in ResetTargets())
		{
			ChangeAmount changeAmount = guideObject.changeAmount;
			if (changeAmount == null)
			{
				continue;
			}
			if (guideObject.enablePos)
			{
				list.Add(new AmountCommand.Item(changeAmount, 0, changeAmount.pos, Vector3.zero));
				changeAmount.pos = Vector3.zero;
			}
			if (guideObject.enableRot)
			{
				list.Add(new AmountCommand.Item(changeAmount, 1, changeAmount.rot, Vector3.zero));
				changeAmount.rot = Vector3.zero;
			}
			if (guideObject.enableScale)
			{
				list.Add(new AmountCommand.Item(changeAmount, 2, changeAmount.scale, Vector3.one));
				changeAmount.scale = Vector3.one;
			}
		}
		NodeGesture.Push(AmountCommand.Of(list));
		ShowToast(Translation.T("Transform reset"), near);
	}

	// ---- Global alignment ----

	// The bone, node or object copied from: the driving FK bone, the first IK node, the gaze point or the first
	// selected object.
	private Transform GlobalSource()
	{
		if (fkSelected && fkManagerService.ActiveBone != null && (Object)(object)fkManagerService.ActiveBone.guideObject != (Object)null)
		{
			return fkManagerService.ActiveBone.guideObject.transformTarget;
		}
		if (ikSelected.Count > 0 && (Object)(object)ikSelected[0] != (Object)null)
		{
			return ikSelected[0].transformTarget;
		}
		if ((Object)(object)gazeGuide != (Object)null)
		{
			return gazeGuide.transformTarget;
		}
		if (AllSelected.Count > 0 && AllSelected[0] != null && (Object)(object)AllSelected[0].guideObject != (Object)null)
		{
			return AllSelected[0].guideObject.transformTarget;
		}
		return null;
	}

	private void CopyGlobal()
	{
		Transform transform = GlobalSource();
		if ((Object)(object)transform == (Object)null)
		{
			return;
		}
		ClipSlot slot = Slot;
		slot.Clear();
		slot.kind = 'G';
		slot.worldPos = transform.position;
		slot.worldRot = transform.rotation;
		slot.source = ShortName(((Object)transform).name);
		Copied(CopyGlobalButton);
	}

	// Each selected bone, node or object is placed at the copied world position and turned to the copied world
	// rotation (FK bones: rotation only). Parents go first, so a child selected with its parent still lands right.
	private void PasteGlobal()
	{
		ClipSlot slot = Slot;
		if (slot.kind != 'G')
		{
			return;
		}
		bool value = globalPosRow.value;
		bool value2 = globalRotRow.value;
		if (!value && !value2)
		{
			ShowToast(Translation.T("Nothing is checked"), PasteGlobalButton);
			return;
		}
		List<GuideObject> list = new List<GuideObject>();
		bool flag = false;
		if (fkSelected)
		{
			flag = true;
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				if (Usable(orderedBoneInfo))
				{
					AddOnce(list, orderedBoneInfo.guideObject);
				}
			}
		}
		else if (ikSelected.Count > 0)
		{
			foreach (GuideObject item in ikSelected)
			{
				AddOnce(list, item);
			}
		}
		else if ((Object)(object)gazeGuide != (Object)null)
		{
			AddOnce(list, gazeGuide);
		}
		else
		{
			foreach (ObjectCtrlInfo item2 in AllSelected)
			{
				AddOnce(list, item2?.guideObject);
			}
		}
		list.RemoveAll((GuideObject g) => (Object)(object)g == (Object)null || (Object)(object)g.transformTarget == (Object)null);
		list.Sort((GuideObject a, GuideObject b) => Depth(a.transformTarget).CompareTo(Depth(b.transformTarget)));
		List<AmountCommand.Item> list2 = new List<AmountCommand.Item>();
		foreach (GuideObject item3 in list)
		{
			Transform transformTarget = item3.transformTarget;
			Transform parent = transformTarget.parent;
			ChangeAmount changeAmount = item3.changeAmount;
			if (value && !flag && item3.enablePos)
			{
				Vector3 val = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(slot.worldPos) : slot.worldPos);
				list2.Add(new AmountCommand.Item(changeAmount, 0, changeAmount.pos, val));
				changeAmount.pos = val;
			}
			if (value2 && (flag || item3.enableRot))
			{
				Quaternion val2 = (((Object)(object)parent != (Object)null) ? (Quaternion.Inverse(parent.rotation) * slot.worldRot) : slot.worldRot);
				Vector3 eulerAngles = val2.eulerAngles;
				list2.Add(new AmountCommand.Item(changeAmount, 1, changeAmount.rot, eulerAngles));
				changeAmount.rot = eulerAngles;
			}
		}
		NodeGesture.Push(AmountCommand.Of(list2));
		Pasted(PasteGlobalButton, list.Count);
	}

	private static int Depth(Transform t)
	{
		int num = 0;
		while ((Object)(object)t != (Object)null)
		{
			num++;
			t = t.parent;
		}
		return num;
	}
}

// 2.0-b23: everything Copy Checked (Character) takes from a character. Apply sets only the checked parts.
internal sealed class CharClip
{
	internal int sex;

	internal string name = "";

	// pose: the animation and where it was, FK / IK (on / off, groups, every bone and node), hands, expression
	// categories, animation speed / pattern / options / loop, eye and neck look, the gaze point
	internal int group;

	internal int category;

	internal int no;

	internal float time;

	internal bool enableIK;

	internal bool enableFK;

	internal bool[] activeIK;

	internal bool[] activeFK;

	internal bool[] expression;

	internal readonly Dictionary<int, ChangeAmount> ik = new Dictionary<int, ChangeAmount>();

	internal readonly Dictionary<int, ChangeAmount> fk = new Dictionary<int, ChangeAmount>();

	// 2.0-b29: the FK rotations by bone name without its cf_ / cm_ start, for a character of the other sex (as
	// VNGE does it); the copied character itself, for the Animation Retargeter
	internal readonly Dictionary<string, ChangeAmount> fkByName = new Dictionary<string, ChangeAmount>();

	internal OCIChar source;

	// what the last Apply did about the other sex (for the toast)
	internal static string lastNote = "";

	// 2.0-b30: the last Apply wants the target to follow the copied character through the Animation Retargeter
	// (the caller starts one group for all such targets)
	internal static bool lastWantsRetarget;

	internal float speed;

	internal float pattern;

	internal float option1;

	internal float option2;

	internal bool forceLoop;

	internal int[] hands;

	internal int eyesLook;

	internal int neckLook;

	internal bool hasGaze;

	internal Vector3 gaze;

	// 2.0-b24: DragDoll was on (the pose was taken from the screen through DragDoll's export)
	internal bool dragDoll;

	// state: clothes, accessories, eyes / mouth, blink, lip sync, tears, blush, skin shine, nipples, fluids
	internal byte[] clothes;

	internal bool[] accessories;

	internal int eyesPtn;

	internal int mouthPtn;

	internal float eyesOpen;

	internal float mouthOpen;

	internal bool blink;

	internal bool lipSync;

	internal byte tears;

	internal float blush;

	internal float skin;

	internal float nipple;

	internal readonly byte[] siru = new byte[5];

	// position / rotation in the scene
	internal Vector3 pos;

	internal Vector3 rot;

	// 2.0-b27: HSPE's dynamic bones (HSPE's own save text), null without HSPE (2.1: breasts apart)
	internal string hspe;

	// 2.1: HSPE's breast dynamics
	internal string breasts;

	// 2.0-b28: HSPE's blend shapes (its own save text), null without HSPE
	internal string blend;

	// 2.0-b28: the outfit (coordinate) worn, for State
	internal int coordinate = -1;

	// 2.0-b24: with DragDoll on, the FK values are read while DragDoll exports the pose seen on screen.
	internal static CharClip Of(OCIChar c)
	{
		bool flag = DragDollBridge.IsActive(c);
		IDisposable disposable = (flag ? DragDollBridge.BeginExport(c) : null);
		try
		{
			CharClip charClip = Capture(c);
			charClip.dragDoll = flag;
			return charClip;
		}
		finally
		{
			disposable?.Dispose();
		}
	}

	private static CharClip Capture(OCIChar c)
	{
		OICharInfo oiCharInfo = c.oiCharInfo;
		CharFileInfoStatus charFileInfoStatus = c.charFileInfoStatus;
		CharClip clip = new CharClip();
		clip.sex = oiCharInfo.sex;
		try
		{
			clip.name = ((ObjectCtrlInfo)c).treeNodeObject.textName ?? "";
		}
		catch (Exception)
		{
		}
		clip.group = oiCharInfo.animeInfo.group;
		clip.category = oiCharInfo.animeInfo.category;
		clip.no = oiCharInfo.animeInfo.no;
		clip.time = (((Object)(object)c.charAnimeCtrl != (Object)null) ? c.charAnimeCtrl.normalizedTime : 0f);
		clip.enableIK = oiCharInfo.enableIK;
		clip.enableFK = oiCharInfo.enableFK;
		clip.activeIK = (bool[])oiCharInfo.activeIK.Clone();
		clip.activeFK = (bool[])oiCharInfo.activeFK.Clone();
		clip.expression = (bool[])oiCharInfo.expression.Clone();
		foreach (KeyValuePair<int, OIIKTargetInfo> item in oiCharInfo.ikTarget)
		{
			clip.ik[item.Key] = item.Value.changeAmount.Clone();
		}
		foreach (KeyValuePair<int, OIBoneInfo> bone in oiCharInfo.bones)
		{
			clip.fk[bone.Key] = bone.Value.changeAmount.Clone();
		}
		clip.source = c;
		if (c.listBones != null)
		{
			foreach (BoneInfo listBone in c.listBones)
			{
				if (listBone != null && (Object)(object)listBone.guideObject != (Object)null && (Object)(object)listBone.guideObject.transformTarget != (Object)null && listBone.guideObject.changeAmount != null)
				{
					clip.fkByName[BoneKey(((Object)listBone.guideObject.transformTarget).name)] = listBone.guideObject.changeAmount.Clone();
				}
			}
		}
		clip.speed = c.animeSpeed;
		clip.pattern = c.animePattern;
		clip.option1 = c.animeOptionParam1;
		clip.option2 = c.animeOptionParam2;
		clip.forceLoop = oiCharInfo.isAnimeForceLoop;
		clip.hands = (int[])oiCharInfo.handPtn.Clone();
		clip.eyesLook = charFileInfoStatus.eyesLookPtn;
		clip.neckLook = charFileInfoStatus.neckLookPtn;
		if (c.lookAtInfo != null && (Object)(object)c.lookAtInfo.guideObject != (Object)null)
		{
			clip.hasGaze = true;
			clip.gaze = c.lookAtInfo.guideObject.changeAmount.pos;
		}
		clip.clothes = (byte[])charFileInfoStatus.clothesState.Clone();
		clip.accessories = (bool[])charFileInfoStatus.showAccessory.Clone();
		clip.eyesPtn = c.charInfo.GetEyesPtn();
		clip.mouthPtn = c.charInfo.GetMouthPtn();
		clip.eyesOpen = c.charInfo.GetEyesOpenMax();
		clip.mouthOpen = oiCharInfo.mouthOpen;
		clip.blink = c.charInfo.GetBlinkFlag();
		clip.lipSync = oiCharInfo.lipSync;
		Try(delegate
		{
			clip.tears = c.GetTearsLv();
		});
		Try(delegate
		{
			clip.blush = c.GetHohoAkaRate();
		});
		clip.skin = oiCharInfo.skinRate;
		clip.nipple = oiCharInfo.nipple;
		for (int i = 0; i < clip.siru.Length; i++)
		{
			int part = i;
			Try(delegate
			{
				clip.siru[part] = c.GetSiruFlags((CharDefine.SiruParts)part);
			});
		}
		clip.pos = ((ObjectCtrlInfo)c).guideObject.changeAmount.pos;
		clip.rot = ((ObjectCtrlInfo)c).guideObject.changeAmount.rot;
		clip.hspe = HspeBridge.SaveDynamics(c);
		clip.breasts = HspeBridge.SaveBreasts(c);
		clip.blend = HspeBridge.SaveBlendShapes(c);
		clip.coordinate = (int)charFileInfoStatus.coordinateType;
		return clip;
	}

	// 2.0-b29: "cf_J_Spine01" and "cm_J_Spine01" -> "c_J_Spine01"
	private static string BoneKey(string name)
	{
		if (name != null && name.Length > 3 && name[0] == 'c' && (name[1] == 'f' || name[1] == 'm') && name[2] == '_')
		{
			return "c_" + name.Substring(3);
		}
		return name ?? "";
	}

	// Each step on its own: one that fails (a male has no tears, for instance) doesn't stop the rest.
	private static void Try(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] character paste step: " + ex.Message));
		}
	}

	internal void Apply(OCIChar c, bool pose, bool state, bool place, bool hspeStuff = false, bool blendShapes = false, bool breastStuff = false)
	{
		OICharInfo info = c.oiCharInfo;
		if (pose)
		{
			// 2.0-b24: DragDoll is switched off for the paste (its session bakes to FK), and on again afterwards
			// when the copied character had it on
			bool flag = DragDollBridge.IsActive(c);
			DragDollBridge.CancelStart(c);
			if (flag)
			{
				DragDollBridge.BeginPoseLoad(c);
			}
			// like the game's Pose save / load (PauseCtrl.FileInfo.Apply), but bones the target doesn't have are
			// left out. 2.0-b29: the other sex: no animation (the sexes have their own), FK matched by bone name, and
			// with the Animation Retargeter the target follows the copied character's animation.
			bool sameSex = info.sex == sex;
			lastNote = "";
			lastWantsRetarget = false;
			RetargetBridge.Stop(c);
			if (sameSex)
			{
				Try(delegate
				{
					c.LoadAnime(group, category, no, time);
				});
			}
			Try(delegate
			{
				for (int i = 0; i < activeIK.Length && i < info.activeIK.Length; i++)
				{
					c.ActiveIK((OIBoneInfo.BoneGroup)(1 << (i & 0x1F)), activeIK[i], false);
				}
				c.ActiveKinematicMode(OICharInfo.KinematicMode.IK, enableIK, true);
				foreach (KeyValuePair<int, ChangeAmount> item in ik)
				{
					if (info.ikTarget.TryGetValue(item.Key, out var value))
					{
						value.changeAmount.Copy(item.Value, true, true, true);
					}
				}
			});
			Try(delegate
			{
				for (int j = 0; j < activeFK.Length && j < info.activeFK.Length && j < FKCtrl.parts.Length; j++)
					{
						// 2.0-b24: activeFK[j] is the group FKCtrl.parts[j] (hair, neck, chest, body, right hand, left
						// hand, skirt), not 1 << j
					c.ActiveFK(FKCtrl.parts[j], activeFK[j], false);
				}
				c.ActiveKinematicMode(OICharInfo.KinematicMode.FK, enableFK, true);
				if (sameSex)
				{
					foreach (KeyValuePair<int, ChangeAmount> item2 in fk)
					{
						if (info.bones.TryGetValue(item2.Key, out var value2))
						{
							value2.changeAmount.Copy(item2.Value, true, true, true);
						}
					}
				}
				else if (c.listBones != null)
				{
					foreach (BoneInfo listBone in c.listBones)
					{
						if (listBone != null && (Object)(object)listBone.guideObject != (Object)null && (Object)(object)listBone.guideObject.transformTarget != (Object)null && fkByName.TryGetValue(BoneKey(((Object)listBone.guideObject.transformTarget).name), out var value3))
						{
							listBone.guideObject.changeAmount.Copy(value3, true, true, true);
						}
					}
				}
			});
			Try(delegate
			{
				for (int k = 0; k < expression.Length && k < info.expression.Length; k++)
				{
					c.EnableExpressionCategory(k, expression[k]);
				}
			});
			if (sameSex)
			{
				Try(delegate
				{
					c.animeSpeed = speed;
					c.animePattern = pattern;
					c.animeOptionParam1 = option1;
					c.animeOptionParam2 = option2;
					if ((Object)(object)c.charAnimeCtrl != (Object)null)
					{
						c.charAnimeCtrl.isForceLoop = forceLoop;
					}
				});
			}
			Try(delegate
			{
				for (int l = 0; l < hands.Length && l < 2; l++)
				{
					// 2.0-b29: only patterns the target has
					if (sameSex || (c.handAnimeCtrl != null && l < c.handAnimeCtrl.Length && (Object)(object)c.handAnimeCtrl[l] != (Object)null && hands[l] < c.handAnimeCtrl[l].max))
					{
						c.ChangeHandAnime(l, hands[l]);
					}
				}
			});
			Try(delegate
			{
				c.ChangeLookEyesPtn(eyesLook, true);
			});
			Try(delegate
			{
				c.ChangeLookNeckPtn(neckLook);
			});
			if (hasGaze)
			{
				Try(delegate
				{
					if (c.lookAtInfo != null && (Object)(object)c.lookAtInfo.guideObject != (Object)null)
					{
						c.lookAtInfo.guideObject.changeAmount.pos = gaze;
					}
				});
			}
			if (dragDoll)
			{
				if (flag)
				{
					DragDollBridge.FinishPoseLoad(c);
				}
				else
				{
					DragDollBridge.StartLater(c);
				}
			}
			else if (flag)
			{
				DragDollBridge.CancelPoseResume(c);
			}
			if (!sameSex)
			{
				if (!RetargetBridge.Available)
				{
					lastNote = "animation not copied (other sex)";
				}
				else if (dragDoll)
				{
					// DragDoll drives the pose; a Retarget group would fight it
					lastNote = "";
				}
				else if (source == null || (Object)(object)source.charInfo == (Object)null)
				{
					lastNote = "animation not copied (the copied character is gone)";
				}
				else
				{
					lastWantsRetarget = true;
				}
			}
		}
		if (state)
		{
			// 2.0-b28: the outfit first (the clothes states belong to it), then each part on its own (one that fails
			// doesn't stop the others), and a line in the log saying what was set
			string before = StateText(c);
			if (coordinate >= 0)
			{
				Try(delegate
				{
					if ((int)c.charFileInfoStatus.coordinateType != coordinate)
					{
						c.SetCoordinateInfo((CharDefine.CoordinateType)coordinate, false);
					}
				});
			}
			int length = Mathf.Min(clothes.Length, c.charFileInfoStatus.clothesState.Length);
			for (int m = 0; m < length; m++)
			{
				int part = m;
				Try(delegate
				{
					c.SetClothesState(part, clothes[part]);
				});
			}
			int length2 = Mathf.Min(accessories.Length, c.charFileInfoStatus.showAccessory.Length);
			for (int n = 0; n < length2; n++)
			{
				int part2 = n;
				Try(delegate
				{
					c.ShowAccessory(part2, accessories[part2]);
				});
			}
			Try(delegate
			{
				c.charInfo.ChangeEyesPtn(eyesPtn, false);
			});
			Try(delegate
			{
				c.charInfo.ChangeMouthPtn(mouthPtn, false);
			});
			Try(delegate
			{
				c.ChangeBlink(blink);
			});
			Try(delegate
			{
				c.ChangeEyesOpen(eyesOpen);
			});
			Try(delegate
			{
				c.ChangeLipSync(lipSync);
			});
			Try(delegate
			{
				c.ChangeMouthOpen(mouthOpen);
			});
			Try(delegate
			{
				c.SetTearsLv(tears);
			});
			Try(delegate
			{
				c.SetHohoAkaRate(blush);
			});
			Try(delegate
			{
				c.SetTuyaRate(skin);
			});
			Try(delegate
			{
				c.SetNipStand(nipple);
			});
			for (int num = 0; num < siru.Length; num++)
			{
				int part = num;
				Try(delegate
				{
					c.SetSiruFlags((CharDefine.SiruParts)part, siru[part]);
				});
			}
			Debug.Log((object)("[MoveController] State pasted: " + before + "  ->  " + StateText(c)));
		}
		if (place)
		{
			ChangeAmount changeAmount = ((ObjectCtrlInfo)c).guideObject.changeAmount;
			changeAmount.pos = pos;
			changeAmount.rot = rot;
		}
		if (hspeStuff && hspe != null)
		{
			HspeBridge.LoadDynamics(c, hspe);
		}
		if (blendShapes && blend != null)
		{
			HspeBridge.LoadBlendShapes(c, blend);
		}
		if (breastStuff && breasts != null)
		{
			HspeBridge.LoadBreasts(c, breasts);
		}
	}

	// 2.0-b28: for the log
	private static string StateText(OCIChar c)
	{
		try
		{
			CharFileInfoStatus charFileInfoStatus = c.charFileInfoStatus;
			string text = "";
			for (int i = 0; i < charFileInfoStatus.clothesState.Length; i++)
			{
				text += charFileInfoStatus.clothesState[i];
			}
			return "outfit " + (int)charFileInfoStatus.coordinateType + ", clothes " + text + ", eyes " + charFileInfoStatus.eyesPtn + ", mouth " + charFileInfoStatus.mouthPtn;
		}
		catch (Exception ex)
		{
			return "(" + ex.Message + ")";
		}
	}
}

// 2.0-b23: undo / redo for Paste Checked (Character): the characters' earlier state comes back (the checked parts).
internal sealed class CharPasteCommand : ICommand
{
	internal sealed class Item
	{
		public OCIChar chara;

		public CharClip oldClip;

		public CharClip newClip;

		internal Item(OCIChar chara, CharClip oldClip, CharClip newClip)
		{
			this.chara = chara;
			this.oldClip = oldClip;
			this.newClip = newClip;
		}
	}

	private readonly List<Item> items;

	private readonly bool pose;

	private readonly bool state;

	private readonly bool place;

	private readonly bool hspe;

	private readonly bool blend;

	private readonly bool breasts;

	internal CharPasteCommand(List<Item> items, bool pose, bool state, bool place, bool hspe, bool blend, bool breasts)
	{
		this.breasts = breasts;
		this.items = items;
		this.pose = pose;
		this.state = state;
		this.place = place;
		this.hspe = hspe;
		this.blend = blend;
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
		// 2.0-b30: redo puts the other-sex targets back into one Retarget group
		List<OCIChar> list = new List<OCIChar>();
		OCIChar source = null;
		foreach (Item item in items)
		{
			try
			{
				if (item.chara != null && (Object)(object)item.chara.charInfo != (Object)null)
				{
					CharClip charClip = (newValues ? item.newClip : item.oldClip);
					charClip.Apply(item.chara, pose, state, place, hspe, blend, breasts);
					if (pose && CharClip.lastWantsRetarget)
					{
						list.Add(item.chara);
						source = charClip.source;
					}
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[MoveController] character paste undo: " + ex.Message));
			}
		}
		if (list.Count > 0 && source != null)
		{
			RetargetBridge.Start(source, list);
		}
		MoveCtrlWindow.RefreshCharPanels();
	}
}
