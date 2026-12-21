using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using Harmony;
using IllusionPlugin;
using Studio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using InputButton = UnityEngine.EventSystems.PointerEventData.InputButton;

// HS1 fix build: settings stored in UserData\modprefs.ini, section [MoveController] (created on first start).
// The three checkboxes of the settings flyout are written back there when the user changes them.
internal static class Hs1Settings
{
	internal const string Section = "MoveController";

	// How far the fingers turn back when a hand is turned with its children keeping their direction (right-drag):
	// 0 = fingers turn with the hand, 0.5 = half way back, 1 = fingers keep their direction. Thumbs always turn along.
	internal static string HandFingers = "0.5";

	// Pixels the mouse may move between press and release for a Shift+click on an FK node to count as a click.
	internal static float ClickSlop = 6f;

	// Joint hinge: knees, elbows, thumb tips and finger middle/tip joints turn on one axis only.
	internal static bool HingeLock = true;

	// Joint rotation limits: those joints also stay inside their natural range (only while Joint hinge is on).
	internal static bool JointLimits = true;

	// Legacy controls style: the original MoveController / ExtraMoveAxis key and mouse combinations.
	internal static bool LegacyControls = false;

	// 2.0-b17: Look / Walk carry the crosshair (focus point) along with the camera (off = it stays where it is).
	internal static bool MoveCrosshair = false;

	// 2.1: the main window in two rows
	internal static bool Horizontal = false;

	// 2.2: a single click (instead of a double-click) on a box with a value opens the input box
	internal static bool SingleClickType = false;

	// 2.2-b7
	internal static bool Compact = false;

	// 2.2-b10: the ring around the driving node
	internal static bool DriverCircle = true;

	// Speed while Ctrl / Shift is held during a drag (new controls style only).
	internal static float SlowSpeed = 0.5f;

	internal static float FastSpeed = 1.5f;

	// Key that opens and closes the window, for example M, Ctrl+M, Alt+F8.
	internal static string WindowShortcut = "M";

	internal static KeyCode ShortcutKey = KeyCode.M;

	internal static bool ShortcutCtrl;

	internal static bool ShortcutShift;

	internal static bool ShortcutAlt;

	// hs1.3: IK sphere move speed. The base speed is half the speed used before; this multiplies it further.
	internal static float IkMoveSpeed = 1f;

	// Counter opposite (hs1.6 name; was Mirror symmetrical / Mirror opposite): the checkbox at the bottom of the window. Holding counterToggleKey while a
	// drag starts uses the opposite for that drag.
	internal static bool Mirror = false;

	// hs1.4: the key that turns mirror round for one drag ("Space", "LeftAlt", "Alt", "Tab", ... or "None").
	internal static string MirrorKeyName = "Space";

	private static KeyCode mirrorKey = KeyCode.Space;

	private static KeyCode mirrorKey2 = KeyCode.None;

	// hs1.4: the axes (character's X = left/right, Y = up/down, Z = front/back) on which a mirrored IK node
	// moves the opposite way to the first one. "X" = a true mirror image; "XYZ" = fully opposite.
	internal static string MirrorIkAxes = "XYZ";

	internal static Vector3 MirrorIkFlip = new Vector3(-1f, -1f, -1f);

	// hs1.5: FK bones whose drag direction is turned round in MoveController, per axis (the game's rings are
	// not changed; Legacy controls style ignores this). Entries "bone:axes", e.g. "cf_J_Hand_R:YZ". * = any text.
	// A bone takes the first entry that matches it. Taken from the user's bone sheet (female and male differ).
	// hs1.7: right breast XYZ and right mouth corner Z added from the sheet. hs1.8: male testicles YZ.
	// In modprefs.ini the word "default"
	// stands for this whole list, so "cf_J_Foo_R:X, default" = an own entry first, then the built-in ones.
	// 2.0-b20: thumbs' Y turned round on both hands (user): female right thumb Z -> YZ, left XY -> X; male right
	// thumb (none) -> Y, left XY -> X.
	// 2.0 (user's sheet, 2026-12-04): every right-side bone that is turned round is turned round on Y and Z only:
	// legs, ankles and toes (new), shoulder, arm, hand, all fingers (were XYZ), buttock and buttock (open) (new),
	// mouth corner (was Z), breast (was XYZ); left thumbs no longer turned round on X. Male bones follow the
	// female ones (shoulder was XYZ and left shoulder X, right thumb Y, left thumb X); testicles keep YZ.
	internal const string DefaultReverse = "cf_J_LegUp00_R:YZ, cf_J_LegLow01_R:YZ, cf_J_Foot0*_R:YZ, cf_J_Toes01_R:YZ, cf_J_Shoulder_R:YZ, cf_J_ArmUp00_R:YZ, cf_J_ArmLow01_R:YZ, cf_J_Hand_R:YZ, cf_J_Hand_Thumb0*_R:YZ, cf_J_Hand_Index*_R:YZ, cf_J_Hand_Middle*_R:YZ, cf_J_Hand_Ring*_R:YZ, cf_J_Hand_Little*_R:YZ, cf_J_Siri_s_R:YZ, cf_J_Siriopen_s_R:YZ, cf_J_Mouth_R:YZ, cf_J_Mune*_R:YZ, cm_J_LegUp00_R:YZ, cm_J_LegLow01_R:YZ, cm_J_Foot0*_R:YZ, cm_J_Toes01_R:YZ, cm_J_Shoulder_R:YZ, cm_J_ArmUp00_R:YZ, cm_J_ArmLow01_R:YZ, cm_J_Hand_R:YZ, cm_J_Hand_Thumb0*_R:YZ, cm_J_Hand_Index*_R:YZ, cm_J_Hand_Middle*_R:YZ, cm_J_Hand_Ring*_R:YZ, cm_J_Hand_Little*_R:YZ, cm_J_dan_f_*:YZ";

	// hs1.8: from the user's bone sheet: legs, shoulders, arms, hands and all fingers on all axes (female and male),
	// female breasts and right mouth corner XYZ, buttocks (open) YZ, eyes XYZ (hs1.9); male testicles and eyes XYZ.
	// 2.0: female buttocks YZ (user's sheet).
	// hs1.5: Counter opposite, per axis: with Counter opposite on, the second bone of a left/right pair turns the OTHER way
	// (in drag direction, after the reverse table) on these axes, and the same way on the rest. Either bone of
	// a pair may be listed.
	internal const string DefaultMirrorOpposite = "cf_J_LegUp00_*:XYZ, cf_J_LegLow01_*:XYZ, cf_J_Foot0*:XYZ, cf_J_Toes01_*:XYZ, cf_J_Shoulder_*:XYZ, cf_J_ArmUp00_*:XYZ, cf_J_ArmLow01_*:XYZ, cf_J_Hand_*:XYZ, cf_J_Siri_s_R:YZ, cf_J_Siriopen_s_*:YZ, cf_J_Mouth_R:XYZ, cf_J_eye_rs_*:XYZ, cf_J_Mune*:XYZ, cm_J_LegUp00_*:XYZ, cm_J_LegLow01_*:XYZ, cm_J_Foot0*:XYZ, cm_J_Toes01_*:XYZ, cm_J_Shoulder_*:XYZ, cm_J_ArmUp00_*:XYZ, cm_J_ArmLow01_*:XYZ, cm_J_Hand_*:XYZ, cm_J_dan_f_*:XYZ, cm_J_eye_rs_*:XYZ";

	// hs1.7: the tables as hs1.5 / hs1.6 wrote them into modprefs.ini. A line that still holds one of these was never
	// changed by hand, so it is replaced by "default" (the built-in table, which then follows later updates).
	private static readonly string[] OldDefaults = new string[2]
	{
		"cf_J_Shoulder_R:YZ, cf_J_ArmUp00_R:YZ, cf_J_ArmLow01_R:YZ, cf_J_Hand_R:YZ, cf_J_Hand_Thumb0*_R:Z, cf_J_Hand_Index*_R:XYZ, cf_J_Hand_Middle*_R:XYZ, cf_J_Hand_Ring*_R:XYZ, cf_J_Hand_Little*_R:XYZ, cf_J_Hand_Thumb0*_L:XY, cm_J_Shoulder_R:XYZ, cm_J_Shoulder_L:X, cm_J_ArmUp00_R:YZ, cm_J_ArmLow01_R:YZ, cm_J_Hand_R:YZ, cm_J_Hand_Index*_R:YZ, cm_J_Hand_Middle*_R:YZ, cm_J_Hand_Ring*_R:YZ, cm_J_Hand_Little*_R:YZ, cm_J_Hand_Thumb0*_L:XY",
		"cf_J_LegUp00_*:X, cf_J_LegLow01_*:X, cf_J_Foot01_*:X, cf_J_Foot02_*:X, cf_J_Toes01_*:X, cf_J_ArmUp00_*:Y, cf_J_ArmLow01_*:Y, cf_J_Siriopen_s_*:YZ, cf_J_eye_rs_*:X, cm_J_LegUp00_*:X, cm_J_LegLow01_*:X, cm_J_Foot01_*:X, cm_J_Foot02_*:X, cm_J_Toes01_*:X, cm_J_ArmUp00_*:Y, cm_J_ArmLow01_*:Y, cm_J_Hand_L:Y, cm_J_Hand_R:Y, cm_J_eye_rs_*:X"
	};

	internal static string ReverseText = DefaultReverse;

	internal static string MirrorOppositeText = DefaultMirrorOpposite;

	private sealed class AxisTable
	{
		private readonly List<KeyValuePair<string, int>> entries = new List<KeyValuePair<string, int>>();

		private readonly Dictionary<string, int> cache = new Dictionary<string, int>();

		internal AxisTable(string text)
		{
			string[] array = (text ?? "").Split(new char[2] { ',', ';' });
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				int num = text3.LastIndexOf(':');
				if (num <= 0)
				{
					continue;
				}
				string key = text3.Substring(0, num).Trim().ToLowerInvariant();
				string text4 = text3.Substring(num + 1).ToUpperInvariant();
				int num2 = (text4.Contains("X") ? 1 : 0) | (text4.Contains("Y") ? 2 : 0) | (text4.Contains("Z") ? 4 : 0);
				entries.Add(new KeyValuePair<string, int>(key, num2));
			}
		}

		// bit 1 = X, 2 = Y, 4 = Z
		internal int Mask(string name)
		{
			if (string.IsNullOrEmpty(name) || entries.Count == 0)
			{
				return 0;
			}
			int value;
			if (cache.TryGetValue(name, out value))
			{
				return value;
			}
			string text = name.ToLowerInvariant();
			value = 0;
			foreach (KeyValuePair<string, int> entry in entries)
			{
				if (Wildcard(text, entry.Key))
				{
					value = entry.Value;
					break;
				}
			}
			cache[name] = value;
			return value;
		}
	}

	private static AxisTable reverseTable = new AxisTable(DefaultReverse);

	private static AxisTable mirrorTable = new AxisTable(DefaultMirrorOpposite);

	// Does this FK bone drag the other way on this axis (0 = X, 1 = Y, 2 = Z)? Never in Legacy controls style.
	internal static bool Reversed(string boneName, int axisIndex)
	{
		if (LegacyControls || axisIndex < 0 || axisIndex > 2)
		{
			return false;
		}
		return (reverseTable.Mask(boneName) & (1 << axisIndex)) != 0;
	}

	// With mirror on: does the pair (either name listed) go the opposite way on this axis?
	internal static bool MirrorOpposite(string a, string b, int axisIndex)
	{
		if (axisIndex < 0 || axisIndex > 2)
		{
			return false;
		}
		int num = 1 << axisIndex;
		return (mirrorTable.Mask(a) & num) != 0 || (mirrorTable.Mask(b) & num) != 0;
	}

	// hs1.7: reads a bone table line. Missing = written as "default". A line that still holds an old built-in table is
	// changed to "default". The word "default" inside the line is replaced by the built-in table.
	private static string ReadTable(string key, string builtIn)
	{
		string text = ModPrefs.GetString(Section, key, "default", true) ?? "";
		string a = Squeeze(text);
		foreach (string text2 in OldDefaults)
		{
			if (a == Squeeze(text2))
			{
				try
				{
					ModPrefs.SetString(Section, key, "default");
					Debug.Log((object)("[MoveController] " + key + ": the old built-in list was changed to \"default\""));
				}
				catch (Exception)
				{
				}
				text = "default";
				break;
			}
		}
		string[] array = text.Split(new char[2] { ',', ';' });
		List<string> list = new List<string>();
		foreach (string text3 in array)
		{
			string text4 = text3.Trim();
			if (text4.Equals("default", StringComparison.OrdinalIgnoreCase))
			{
				list.Add(builtIn);
			}
			else if (text4.Length > 0)
			{
				list.Add(text4);
			}
		}
		return string.Join(", ", list.ToArray());
	}

	private static string Squeeze(string text)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (char c in text ?? "")
		{
			if (!char.IsWhiteSpace(c))
			{
				stringBuilder.Append(char.ToLowerInvariant(c));
			}
		}
		return stringBuilder.ToString();
	}

	internal static void Load()
	{
		try
		{
			IkMoveSpeed = Mathf.Clamp(ModPrefs.GetFloat(Section, "ikMoveSpeed", 1f, true), 0.01f, 100f);
			Mirror = ModPrefs.GetBool(Section, "counterOpposite", false, true);
			MirrorKeyName = ModPrefs.GetString(Section, "counterToggleKey", "Space", true);
			MirrorIkAxes = ModPrefs.GetString(Section, "counterIkMoveAxes", "XYZ", true);
			ReverseText = ReadTable("reverseDragAxes", DefaultReverse);
			MirrorOppositeText = ReadTable("counterOppositeAxes", DefaultMirrorOpposite);
			HandFingers = ModPrefs.GetString(Section, "handFingersKeepDirection", "0.5", true);
			int num = ModPrefs.GetInt(Section, "shiftClickMaxMovePixels", 6, true);
			ClickSlop = Mathf.Clamp(num, 1, 40);
			HingeLock = ModPrefs.GetBool(Section, "jointHinge", true, true);
			JointLimits = ModPrefs.GetBool(Section, "jointRotationLimits", true, true);
			LegacyControls = ModPrefs.GetBool(Section, "legacyControlsStyle", false, true);
			MoveCrosshair = ModPrefs.GetBool(Section, "moveCrosshairOnLookWalk", false, true);
			Horizontal = ModPrefs.GetBool(Section, "horizontalWindow", false, true);
			SingleClickType = ModPrefs.GetBool(Section, "singleClickToType", false, true);
			Compact = ModPrefs.GetBool(Section, "compactWindow", ModPrefs.GetBool(Section, "compactHorizontalWindow", false, false), true);
			DriverCircle = ModPrefs.GetBool(Section, "drivingNodeCircle", true, true);
			// 2.2-b10: the b7-b9 key (horizontal only) became compactWindow
			if (ModPrefs.HasKey(Section, "compactHorizontalWindow"))
			{
				UiStore.DeleteModPref("compactHorizontalWindow");
			}
			SlowSpeed = Mathf.Clamp(ModPrefs.GetFloat(Section, "ctrlSpeedMultiplier", 0.5f, true), 0.01f, 100f);
			FastSpeed = Mathf.Clamp(ModPrefs.GetFloat(Section, "shiftSpeedMultiplier", 1.5f, true), 0.01f, 100f);
			WindowShortcut = ModPrefs.GetString(Section, "windowShortcut", "M", true);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] settings could not be read, using defaults: " + ex.Message));
		}
		if (!ParseShortcut(WindowShortcut))
		{
			Debug.LogWarning((object)("[MoveController] could not read windowShortcut \"" + WindowShortcut + "\", using M"));
			ShortcutKey = KeyCode.M;
			ShortcutCtrl = (ShortcutShift = (ShortcutAlt = false));
		}
		reverseTable = new AxisTable(ReverseText);
		mirrorTable = new AxisTable(MirrorOppositeText);
		if (!ParseMirrorKey(MirrorKeyName))
		{
			Debug.LogWarning((object)("[MoveController] could not read counterToggleKey \"" + MirrorKeyName + "\", using Space"));
			MirrorKeyName = "Space";
			mirrorKey = KeyCode.Space;
			mirrorKey2 = KeyCode.None;
		}
		string text = (MirrorIkAxes ?? "").ToUpperInvariant();
		MirrorIkFlip = new Vector3(text.Contains("X") ? (-1f) : 1f, text.Contains("Y") ? (-1f) : 1f, text.Contains("Z") ? (-1f) : 1f);
	}

	// One key; Alt / Ctrl / Shift mean either side; None = off.
	private static bool ParseMirrorKey(string text)
	{
		string text2 = (text ?? "").Trim();
		mirrorKey2 = KeyCode.None;
		switch (text2.ToLowerInvariant())
		{
		case "":
		case "none":
			mirrorKey = KeyCode.None;
			return true;
		case "alt":
			mirrorKey = KeyCode.LeftAlt;
			mirrorKey2 = KeyCode.RightAlt;
			return true;
		case "ctrl":
		case "control":
			mirrorKey = KeyCode.LeftControl;
			mirrorKey2 = KeyCode.RightControl;
			return true;
		case "shift":
			mirrorKey = KeyCode.LeftShift;
			mirrorKey2 = KeyCode.RightShift;
			return true;
		}
		try
		{
			mirrorKey = (KeyCode)Enum.Parse(typeof(KeyCode), text2, true);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	// The mirror key as shown in the info window ("Space", "Alt" ...); empty when switched off.
	internal static string MirrorKeyLabel
	{
		get
		{
			if (mirrorKey == KeyCode.None)
			{
				return "";
			}
			if (mirrorKey2 != KeyCode.None)
			{
				return (mirrorKey == KeyCode.LeftAlt) ? "Alt" : ((mirrorKey == KeyCode.LeftControl) ? "Ctrl" : "Shift");
			}
			return mirrorKey.ToString();
		}
	}

	internal static bool MirrorKeyHeld()
	{
		if (mirrorKey == KeyCode.None)
		{
			return false;
		}
		return Input.GetKey(mirrorKey) || (mirrorKey2 != KeyCode.None && Input.GetKey(mirrorKey2));
	}

	// Simple wildcard test: * matches any text (also none), everything else must match exactly.
	private static bool Wildcard(string text, string pattern)
	{
		int i = 0;
		int j = 0;
		int star = -1;
		int mark = 0;
		while (i < text.Length)
		{
			if (j < pattern.Length && pattern[j] != '*' && pattern[j] == text[i])
			{
				i++;
				j++;
			}
			else if (j < pattern.Length && pattern[j] == '*')
			{
				star = j++;
				mark = i;
			}
			else if (star >= 0)
			{
				j = star + 1;
				i = ++mark;
			}
			else
			{
				return false;
			}
		}
		while (j < pattern.Length && pattern[j] == '*')
		{
			j++;
		}
		return j == pattern.Length;
	}

	// The name of the left/right partner of a bone (cf_J_Hand_L <-> cf_J_Hand_R), or null for centre bones.
	internal static string MirrorName(string name)
	{
		if (string.IsNullOrEmpty(name) || name.Length < 3)
		{
			return null;
		}
		char c = name[name.Length - 2];
		char c2 = name[name.Length - 1];
		if (c != '_' && c != '.')
		{
			return null;
		}
		switch (c2)
		{
		case 'L':
			return name.Substring(0, name.Length - 1) + "R";
		case 'R':
			return name.Substring(0, name.Length - 1) + "L";
		case 'l':
			return name.Substring(0, name.Length - 1) + "r";
		case 'r':
			return name.Substring(0, name.Length - 1) + "l";
		default:
			return null;
		}
	}

	// Mirror for this drag: the checkbox, turned round while the mirror key is held.
	internal static bool MirrorNow()
	{
		return Mirror != MirrorKeyHeld();
	}

	internal static void Save(string key, bool value)
	{
		try
		{
			ModPrefs.SetBool(Section, key, value);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not save " + key + ": " + ex.Message));
		}
	}

	// Accepts things like "M", "Ctrl+M", "Alt+F8", "Keypad3" or "6". "None" switches the shortcut off.
	private static bool ParseShortcut(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (text.Trim().Equals("none", StringComparison.OrdinalIgnoreCase))
		{
			ShortcutKey = KeyCode.None;
			return true;
		}
		bool ctrl = false;
		bool shift = false;
		bool alt = false;
		KeyCode keyCode = KeyCode.None;
		string[] array = text.Split('+');
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			string text4 = text3.ToLowerInvariant();
			if (text4 == "ctrl" || text4 == "control")
			{
				ctrl = true;
				continue;
			}
			if (text4 == "shift")
			{
				shift = true;
				continue;
			}
			if (text4 == "alt")
			{
				alt = true;
				continue;
			}
			if (keyCode != KeyCode.None || text3.Length == 0)
			{
				return false;
			}
			try
			{
				keyCode = ((text3.Length != 1 || !char.IsDigit(text3[0])) ? ((KeyCode)Enum.Parse(typeof(KeyCode), text3, true)) : ((KeyCode)(48 + (text3[0] - 48))));
			}
			catch (Exception)
			{
				return false;
			}
		}
		if (keyCode == KeyCode.None)
		{
			return false;
		}
		ShortcutKey = keyCode;
		ShortcutCtrl = ctrl;
		ShortcutShift = shift;
		ShortcutAlt = alt;
		return true;
	}

	internal static bool ShortcutPressed()
	{
		if (ShortcutKey == KeyCode.None || !Input.GetKeyDown(ShortcutKey))
		{
			return false;
		}
		bool flag = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
		bool flag2 = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		bool flag3 = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
		return flag == ShortcutCtrl && flag2 == ShortcutShift && flag3 == ShortcutAlt;
	}

	// Drag speed for the current modifier keys: Ctrl = slower, Shift = faster (new controls style only).
	internal static float SpeedMultiplier()
	{
		if (LegacyControls)
		{
			return 1f;
		}
		if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
		{
			return SlowSpeed;
		}
		if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
		{
			return FastSpeed;
		}
		return 1f;
	}

	internal static float FingerWeight()
	{
		// hs1.7: a number from 0 to 1 (0.5 = half way, 0.25 = a quarter), or the words None / Quarter / Half / Full.
		string text = (HandFingers ?? "").Trim().ToLowerInvariant();
		switch (text)
		{
		case "none":
			return 0f;
		case "quarter":
			return 0.25f;
		case "half":
			return 0.5f;
		case "full":
			return 1f;
		}
		float result;
		if (float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out result))
		{
			return Mathf.Clamp01(result);
		}
		return 0.5f;
	}
}

// HS1 fix build: optional link to DragDoll (no reference needed; works without DragDoll installed).
// DragDollApi.PrepareFkInput copies the pose shown on screen into the FK values before MoveController
// reads them, so bones no longer jump back after an IK sphere was moved.
internal static class DragDollBridge
{
	private static bool looked;

	private static MethodInfo prepare;

	private static MethodInfo isActive;

	// 2.0-b24: Paste Checked (Character) with DragDoll
	private static Type api;

	private static readonly List<KeyValuePair<OCIChar, int>> startLater = new List<KeyValuePair<OCIChar, int>>();

	private static object Call(string name, OCIChar c)
	{
		Look();
		if (api == null || c == null)
		{
			return null;
		}
		try
		{
			MethodInfo method = api.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(object) }, null);
			return (method != null) ? method.Invoke(null, new object[1] { c }) : null;
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] DragDoll " + name + " failed: " + ex.Message));
			return null;
		}
	}

	// 2.0-b25: FK & IK tab
	internal static bool Available
	{
		get
		{
			Look();
			return api != null;
		}
	}

	internal static void Toggle(OCIChar c)
	{
		CancelStart(c);
		Call("Toggle", c);
	}

	// While it is open, a DragDoll character's FK values hold the pose seen on screen.
	internal static IDisposable BeginExport(OCIChar c)
	{
		return Call("BeginExport", c) as IDisposable;
	}

	// Ends the character's DragDoll session (baked to FK); FinishPoseLoad starts it again a frame later,
	// CancelPoseResume leaves it off.
	internal static void BeginPoseLoad(OCIChar c)
	{
		Call("BeginPoseLoad", c);
	}

	internal static void FinishPoseLoad(OCIChar c)
	{
		Look();
		if (api == null || c == null)
		{
			return;
		}
		try
		{
			MethodInfo method = api.GetMethod("FinishNativePoseLoad", BindingFlags.Static | BindingFlags.Public, null, new Type[2] { typeof(object), typeof(bool) }, null);
			if (method != null)
			{
				method.Invoke(null, new object[2] { c, true });
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] DragDoll FinishNativePoseLoad failed: " + ex.Message));
		}
	}

	internal static void CancelPoseResume(OCIChar c)
	{
		Call("CancelPoseResume", c);
	}

	// DragDoll on for a character that had it off, two frames later (after the game has placed the pasted pose).
	internal static void StartLater(OCIChar c)
	{
		if (c != null)
		{
			startLater.Add(new KeyValuePair<OCIChar, int>(c, Time.frameCount + 2));
		}
	}

	internal static void CancelStart(OCIChar c)
	{
		startLater.RemoveAll((KeyValuePair<OCIChar, int> p) => p.Key == c);
	}

	internal static void Tick()
	{
		for (int num = startLater.Count - 1; num >= 0; num--)
		{
			KeyValuePair<OCIChar, int> keyValuePair = startLater[num];
			if (Time.frameCount < keyValuePair.Value)
			{
				continue;
			}
			startLater.RemoveAt(num);
			OCIChar key = keyValuePair.Key;
			if (key != null && (Object)(object)key.charInfo != (Object)null && !IsActive(key))
			{
				Call("Toggle", key);
			}
		}
	}

	// hs1.3: true while DragDoll is switched on for this character (its IK spheres can't be rotated then).
	internal static bool IsActive(ObjectCtrlInfo owner)
	{
		if (!(owner is OCIChar))
		{
			return false;
		}
		Look();
		if (isActive == null)
		{
			return false;
		}
		try
		{
			object obj = isActive.Invoke(null, new object[1] { owner });
			return obj is bool && (bool)obj;
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] DragDoll IsActive failed, check turned off: " + ex.Message));
			isActive = null;
			return false;
		}
	}

	internal static void Prepare(ObjectCtrlInfo owner)
	{
		if (!(owner is OCIChar))
		{
			return;
		}
		Look();
		if (prepare == null)
		{
			return;
		}
		try
		{
			prepare.Invoke(null, new object[1] { owner });
		}
		catch (Exception ex2)
		{
			Debug.LogWarning((object)("[MoveController] DragDoll PrepareFkInput failed, link turned off: " + ex2));
			prepare = null;
		}
	}

	private static void Look()
	{
		if (!looked)
		{
			looked = true;
			try
			{
				Type type = null;
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					type = assembly.GetType("Freelancer604.DragDoll.Standard.DragDollApi", false);
					if (type != null)
					{
						break;
					}
				}
				if (type != null)
				{
					api = type;
					prepare = type.GetMethod("PrepareFkInput", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(object) }, null);
					isActive = type.GetMethod("IsActive", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(object) }, null);
				}
				Debug.Log((object)("[MoveController] DragDoll link: " + ((prepare != null) ? "PrepareFkInput found" : ((type != null) ? "DragDoll found, but it has no PrepareFkInput (use DragDoll 1.0.11-hs1fix.5 or newer)" : "DragDoll not installed"))));
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[MoveController] DragDoll link failed: " + ex.Message));
			}
		}
	}
}

// HS1 fix build: hinge joints (ExtraMoveAxis rules). Joint hinge: knee X only, elbow Y only, thumb tip Y only,
// finger middle/tip segments Z only. Joint rotation limits add the ranges: knee 0..155, elbow one way,
// finger segments 0..90 in the curl direction.
internal static class Hinge
{
	internal enum Kind
	{
		None,
		Knee,
		Elbow,
		ThumbTip,
		FingerMid
	}

	internal static Kind Of(Transform t)
	{
		if ((Object)(object)t == (Object)null)
		{
			return Kind.None;
		}
		string text = ((Object)t).name.ToLowerInvariant();
		if (!text.StartsWith("cf_j_") && !text.StartsWith("cm_j_"))
		{
			return Kind.None;
		}
		if (text.Contains("leglow01_") || text.Contains("_leg01_"))
		{
			return Kind.Knee;
		}
		if (text.Contains("armlow01_") || text.Contains("forearm01_"))
		{
			return Kind.Elbow;
		}
		if (text.Contains("thumb03_"))
		{
			return Kind.ThumbTip;
		}
		if (text.Contains("index02") || text.Contains("index03") || text.Contains("middle02") || text.Contains("middle03") || text.Contains("ring02") || text.Contains("ring03") || text.Contains("little02") || text.Contains("little03"))
		{
			return Kind.FingerMid;
		}
		return Kind.None;
	}

	// Which rotation axes the joint allows (x, y, z).
	internal static bool[] Allowed(Kind kind)
	{
		switch (kind)
		{
		case Kind.Knee:
			return new bool[3] { true, false, false };
		case Kind.Elbow:
		case Kind.ThumbTip:
			return new bool[3] { false, true, false };
		case Kind.FingerMid:
			return new bool[3] { false, false, true };
		default:
			return new bool[3] { true, true, true };
		}
	}

	internal static Quaternion Constrain(Transform t, Quaternion q)
	{
		Kind kind = Of(t);
		if (kind == Kind.None)
		{
			return q;
		}
		string text = ((Object)t).name.ToLowerInvariant();
		bool flag = text.EndsWith("_l");
		if (q.w < 0f)
		{
			q = new Quaternion(0f - q.x, 0f - q.y, 0f - q.z, 0f - q.w);
		}
		bool jointLimits = Hs1Settings.JointLimits;
		switch (kind)
		{
		case Kind.Knee:
		{
			Quaternion val = Twist(q, 0);
			if (!jointLimits)
			{
				return val;
			}
			float num = Mathf.Atan2(val.x, val.w) * 2f * 57.29578f;
			return Quaternion.Euler(Mathf.Clamp(num, 0f, 155f), 0f, 0f);
		}
		case Kind.Elbow:
		{
			if (!jointLimits)
			{
				return Twist(q, 1);
			}
			float num2 = Twist(q, 1).eulerAngles.y;
			if (flag)
			{
				if (num2 > 165f && num2 <= 262.5f)
				{
					num2 = 165f;
				}
				else if (num2 > 262.5f)
				{
					num2 = 0f;
				}
			}
			else if (num2 > 0f && num2 < 100f)
			{
				num2 = 0f;
			}
			else if (num2 >= 100f && num2 < 200f)
			{
				num2 = 200f;
			}
			return Quaternion.Euler(0f, num2, 0f);
		}
		case Kind.ThumbTip:
			return Twist(q, 1);
		case Kind.FingerMid:
		{
			Quaternion val2 = Twist(q, 2);
			if (!jointLimits)
			{
				return val2;
			}
			float num3 = Mathf.Atan2(val2.z, val2.w) * 2f * 57.29578f;
			float num4 = (flag ? 1f : (-1f));
			float num5 = Mathf.Clamp(num3 * num4, 0f, 90f);
			return Quaternion.Euler(0f, 0f, num5 * num4);
		}
		default:
			return q;
		}
	}

	// The part of q that turns around one local axis (0 = x, 1 = y, 2 = z), with w >= 0.
	private static Quaternion Twist(Quaternion q, int axis)
	{
		float num = ((axis == 0) ? q.x : 0f);
		float num2 = ((axis == 1) ? q.y : 0f);
		float num3 = ((axis == 2) ? q.z : 0f);
		float num4 = Mathf.Sqrt(num * num + num2 * num2 + num3 * num3 + q.w * q.w);
		if (num4 < 0.0001f)
		{
			return Quaternion.identity;
		}
		Quaternion result = new Quaternion(num / num4, num2 / num4, num3 / num4, q.w / num4);
		if (result.w < 0f)
		{
			result = new Quaternion(0f - result.x, 0f - result.y, 0f - result.z, 0f - result.w);
		}
		return result;
	}
}

// HS1 fix build: the game hooks MoveController needs (Harmony, installed once).
//  - Studio camera ignores the mouse (and the wheel) while the pointer is on the MoveController window or a
//    drag that started on it is still held (the ABMtoHSPE approach; nothing is left switched off afterwards).
//  - Shift+click on an FK node adds/removes that bone to the MoveController selection (window open only).
//  - Hinge lock also applies to the game's own rotation rings (window open only).
internal static class Hs1Patches
{
	private static bool installed;

	internal static void Install()
	{
		if (installed)
		{
			return;
		}
		installed = true;
		HarmonyInstance harmonyInstance;
		try
		{
			harmonyInstance = HarmonyInstance.Create("hsobjmove.movecontroller.hs1fix");
		}
		catch (Exception ex)
		{
			Debug.LogError((object)("[MoveController] Harmony not available, camera blocking and Shift+click are off: " + ex.Message));
			return;
		}
		Patch(harmonyInstance, typeof(global::Studio.CameraControl), "InputMouseProc", "CameraPrefix", null);
		Patch(harmonyInstance, typeof(global::Studio.CameraControl), "InputMouseWheelZoomProc", "CameraPrefix", null);
		Patch(harmonyInstance, typeof(GuideSelect), "OnPointerClick", "GuideClickPrefix", null);
		Patch(harmonyInstance, typeof(GuideRotation), "OnDrag", null, "RotationDragPostfix");
		// hs1.3: rings (rotate) and arrows (move) of nodes in the MoveController selection.
		Patch(harmonyInstance, typeof(GuideRotation), "OnPointerDown", "HandleDownPrefix", null);
		Patch(harmonyInstance, typeof(GuideMove), "OnPointerDown", "HandleDownPrefix", null);
		Patch(harmonyInstance, typeof(GuideRotation), "OnPointerUp", null, "HandleUpPostfix");
		Patch(harmonyInstance, typeof(GuideMove), "OnPointerUp", null, "HandleUpPostfix");
		// 2.0-b12: Esc that closes an input box must not also open the game's "exit?" dialog
		Patch(harmonyInstance, typeof(global::Manager.Scene), "GameEnd", "GameEndPrefix", null);
		// (2.0-b15 hooked ShortcutKeyCtrl.Update for the F key; HSStudioNEOAddon replaces that, so 2.0-b16 watches
		// the key itself: MoveCtrlWindow.CheckFocusKey)
	}

	private static bool GameEndPrefix()
	{
		return !MoveCtrlWindow.InputGuard;
	}

	private static GuideObject pressGuide;

	private static Vector2 pressPos;

	// Pressing a ring or arrow of a node in the MoveController selection that is not the game's selected node
	// makes it the game's selected node first (the rest of the selection stays), so the game turns or moves
	// that node and not the first one. Runs before DragDoll's hooks (priority 900).
	private static void HandleDownPrefix(GuideBase __instance, PointerEventData __0)
	{
		pressGuide = null;
		try
		{
			MoveCtrlWindow self = MoveCtrlWindow.self;
			if ((Object)(object)self == (Object)null || !self.WindowVisible || __0 == null || (int)__0.button != 0 || (Object)(object)__instance == (Object)null)
			{
				return;
			}
			if (Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305))
			{
				return;
			}
			GuideObject guideObject = __instance.guideObject;
			if (!((Object)(object)guideObject == (Object)null))
			{
				pressGuide = guideObject;
				pressPos = __0.position;
				// hs1.5: a Shift press is a Shift+click to take the node out; the selection is left as it is
				if (!Input.GetKey((KeyCode)304) && !Input.GetKey((KeyCode)303))
				{
					self.OnHandlePress(guideObject);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] node press: " + ex.Message));
		}
	}

	// A click (press and release without dragging) on a ring or arrow of a selected node: plain = keep only that
	// node selected, Shift = take it out of the selection.
	private static void HandleUpPostfix(GuideBase __instance, PointerEventData __0)
	{
		GuideObject guideObject = pressGuide;
		pressGuide = null;
		try
		{
			MoveCtrlWindow self = MoveCtrlWindow.self;
			if ((Object)(object)self == (Object)null || !self.WindowVisible || __0 == null || (int)__0.button != 0 || (Object)(object)__instance == (Object)null || (Object)(object)guideObject == (Object)null || (Object)(object)__instance.guideObject != (Object)(object)guideObject)
			{
				return;
			}
			// hs1.5: only the distance counts; the event system may call a 1-2 pixel wobble a drag
			if ((__0.position - pressPos).magnitude > Hs1Settings.ClickSlop)
			{
				return;
			}
			bool shift = Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303);
			self.OnHandleClick(guideObject, shift);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] node click: " + ex.Message));
		}
	}

	private static void Patch(HarmonyInstance h, Type type, string method, string prefix, string postfix)
	{
		try
		{
			MethodInfo methodInfo = null;
			for (Type type2 = type; type2 != null; type2 = type2.BaseType)
			{
				methodInfo = type2.GetMethod(method, BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (methodInfo != null)
				{
					break;
				}
			}
			if (methodInfo == null)
			{
				Debug.LogWarning((object)("[MoveController] " + type.Name + "." + method + " not found; that feature is off."));
				return;
			}
			HarmonyMethod harmonyMethod = ((prefix == null) ? null : new HarmonyMethod(typeof(Hs1Patches), prefix, null));
			if (harmonyMethod != null && prefix == "GuideClickPrefix")
			{
				// Runs before other mods that take over node clicks (HS1_SelectMultipleItems replaces the click and
				// skips every hook after it), but after DragDoll's middle-click hook (800), which passes left clicks on.
				harmonyMethod.prioritiy = 700;
			}
			if (harmonyMethod != null && prefix == "HandleDownPrefix")
			{
				// Before DragDoll's hooks (800), so the node is selected before anything starts a drag on it.
				harmonyMethod.prioritiy = 900;
			}
			HarmonyMethod harmonyMethod2 = ((postfix == null) ? null : new HarmonyMethod(typeof(Hs1Patches), postfix, null));
			h.Patch((MethodBase)methodInfo, harmonyMethod, harmonyMethod2, (HarmonyMethod)null);
		}
		catch (Exception ex)
		{
			Debug.LogError((object)("[MoveController] could not hook " + type.Name + "." + method + ": " + ex.Message));
		}
	}

	private static bool CameraPrefix(ref bool __result)
	{
		if (MoveCtrlWindow.BlockCamera)
		{
			__result = false;
			return false;
		}
		return true;
	}

	private static bool GuideClickPrefix(GuideSelect __instance, PointerEventData __0)
	{
		try
		{
			MoveCtrlWindow self = MoveCtrlWindow.self;
			if ((Object)(object)self == (Object)null || !self.WindowVisible || __0 == null || (int)__0.button != 0 || (Object)(object)__instance == (Object)null)
			{
				return true;
			}
			bool flag = Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303);
			bool flag2 = Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305) || Input.GetKey((KeyCode)308) || Input.GetKey((KeyCode)307);
			if (!flag)
			{
				if (!flag2)
				{
					// 2.0-b8: a click (not a drag) on another selected node of a multiple selection makes it the
					// driving node and keeps the selection
					Vector2 val0 = __0.pressPosition - __0.position;
					if (!__0.dragging && val0.magnitude <= Hs1Settings.ClickSlop && (Object)(object)__instance.treeNodeObject == (Object)null && self.OnSelectedNodeClick(__instance.guideObject))
					{
						return false;
					}
					self.OnPlainNodeClick();
				}
				return true;
			}
			if (flag2)
			{
				return true;
			}
			Vector2 val = __0.pressPosition - __0.position;
			if (__0.dragging || val.magnitude > Hs1Settings.ClickSlop)
			{
				return true;
			}
			if ((Object)(object)__instance.treeNodeObject != (Object)null)
			{
				return true;
			}
			return !self.OnShiftNodeClick(__instance.guideObject);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Shift+click: " + ex.Message));
			return true;
		}
	}

	private static void RotationDragPostfix()
	{
		try
		{
			MoveCtrlWindow self = MoveCtrlWindow.self;
			if (!Hs1Settings.HingeLock || (Object)(object)self == (Object)null || !self.WindowVisible || !Singleton<GuideObjectManager>.IsInstance())
			{
				return;
			}
			GuideObject[] selectObjects = Singleton<GuideObjectManager>.Instance.selectObjects;
			if (selectObjects == null)
			{
				return;
			}
			GuideObject[] array = selectObjects;
			foreach (GuideObject val in array)
			{
				if (!((Object)(object)val == (Object)null) && !((Object)(object)val.transformTarget == (Object)null) && Hinge.Of(val.transformTarget) != Hinge.Kind.None && self.IsFkGuide(val))
				{
					Vector3 rot = val.changeAmount.rot;
					Vector3 eulerAngles = Hinge.Constrain(val.transformTarget, Quaternion.Euler(rot)).eulerAngles;
					if (Quaternion.Angle(Quaternion.Euler(rot), Quaternion.Euler(eulerAngles)) > 0.001f)
					{
						val.changeAmount.rot = eulerAngles;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] hinge lock: " + ex.Message));
		}
	}
}
