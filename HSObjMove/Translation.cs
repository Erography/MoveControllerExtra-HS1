using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using IllusionPlugin;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Debug = UnityEngine.Debug;

// Translation of the window labels (same convention as ABMtoHSPE). 2.0: the labels are grouped by where they
// are shown; unused ones were taken out.
// Files: Plugins\PluginTranslation\MoveController\<code>.txt (ja.txt, ko.txt, zh-CN.txt, zh-TW.txt, ...),
// one "English = translation" per line, \n for a line break, # for notes, UTF-8. The plugin writes the
// English template en.txt there at every start (only when its text changed). The language follows Windows,
// unless modprefs.ini [MoveController] language names one (auto = Windows language, en = English).
internal static class Translation
{
	internal static readonly string[] LabelKeys = new string[]
	{
		"# Main window", "Move", "Move to\nCamera", "Anim", "Reset\nXYZ", "Rotate", "Free\nRotate", "FK", "IK", "Move\nXZ", "Scale\nXYZ", "Orbit", "Tilt", "FOV", "Look\nWalk", "Copy\nCam", "Paste\nCam", "Counter", "Select\nOpp.", "Add\nOpp.",
		"# Orbit menu", "Local", "Global", "Crosshair",
		"# Pop-up messages", "Camera copied", "Counterrotate/Countermove ON", "Counterrotate/Countermove OFF", "Orbit pivot released", "Orbit pivot:", "Opposite side selected", "Opposite side added", "Opposite side removed", "Pose mirrored", "Mirroring the pose needs HSPE", "Select a character to mirror its pose", "Opposite limb mirrored", "Select an FK bone of a hand, arm or leg",
		"# Settings", "Legacy controls style", "Joint hinge", "Joint rotation limits", "Closes the options (the gear opens them again).", "Horizontal window", "Single-click to type", "Options", "Size", "Speed",
		"# Tools menu (wrench)", "Copy/Paste", "FK & IK", "Kinematics",
		"# Copy/Paste tab", "Clipboard Slots", "Slot {0}", "empty", "Bones", "Copy Selection", "Paste Selection", "Character", "Pose", "State", "Position", "Dynamics", "Breasts", "Blendshapes", "Object", "Rotation", "Scale", "Copy", "Paste", "All", "Global Alignment", "Copy Global", "Paste Global", "Reset Transform", "Copied to slot {0}", "Pasted from slot {0}", "Slot {0} emptied", "Nothing selected to paste on", "Nothing is checked", "Transform reset", "Pasted to the other sex: FK by bone name", "animation not copied (other sex)", "animation not copied (the copied character is gone)", "animation followed through Animation Retarget",
		"# FK & IK tab", "Animation Ref.", "IK Mirror", "FK Mirror", "on", "nodes", "enable:", "Hair", "Neck", "Chest", "Body", "Right hand", "Left hand", "Skirt", "Collective", "Right foot", "Left foot", "DragDoll", "IK handles moved to the pose", "Pose copied to FK", "Animation pose copied to FK", "IK handles moved to the animation pose", "Hand pattern copied to FK", "Transform copied", "Transform pasted", "Copy a transform first (left-click)", "Hidden buttons", "Drag buttons here to hide them", "Default layout", "Default layout restored", "Copy\nxform", "Paste\nxform", "Reset\nxform", "Add to\nT/L",  "Drag the buttons to rearrange them. Pencil, Esc or Enter: done", "Right-click or wheel: upright / side by side", "Add to Timeline", "Needs Timeline 2.1.0 or newer", "Select bones, IK nodes, characters or items first", "Already in Timeline (or Timeline isn't ready)", "Added to Timeline: {0} of {1}",
		"# Info window: mouse buttons and names", "Drag", "Left drag", "Right drag", "Click", "Right-click", "Double-click", "Middle-click", "Scroll", "Wrench", "Clipboard slots", "Finger spread", "Look / Walk",
		"# Info window: texts", "reduces speed (x{0})", "increases speed (x{0})", "Move XZ: move along the screen plane", "Free Rotate: roll in the screen plane", "FK boxes and Free Rotate: roll", "turns Counter opposite on/off for that drag", "released inside a box: resets that axis (Free Rotate and Reset XYZ: all axes)", "Rotate X / Y / Z (gray boxes): all selected turn around the first one", "Move Y: turns the selected characters / items around the Y axis; Move XZ: around the world X axis (Alt+right-drag: Z axis)", "Move XZ: along the X axis only (right-drag: the Z axis only)", "Rotate X / Y / Z (gray boxes): all selected turn around the crosshair", "Rotate X / Y / Z (gray boxes): Orbit around the first one (or the pinned pivot) on that axis", "on Add Opposite: takes the opposite side out of the selection", "on Reset XYZ: Reset Transform (position 0, rotation 0 and scale 1 for everything selected)", "on Counter: mirrors the pose of the selected characters (left and right swapped, like HSPE's Swap Pose; needs HSPE)", "on the pencil: edit mode. Drag the buttons to rearrange them; a button takes the size of the area it is dropped in (small buttons: between two cells = double width); into the tray hides it. Pencil, Esc or Enter: done. Right-click: the hidden buttons tray", "on C R P: left-click copies the transform of the driving bone or node (or the first object), right-click pastes it onto everything selected, middle-click resets the transform", "on Select Opposite or Add Opposite: mirror opposite limb. The driving bone's limb is copied, mirrored, onto the other side: a hand or finger bone = the hand with its fingers (and its hand pattern); a shoulder or arm bone = shoulder, arm, elbow and wrist; a leg bone = leg, knee, ankle, foot and toes", "Scale boxes: the objects parented to the selected ones scale along (right-drag: only the selected)", "Scale boxes: resets only the selected objects, not the ones parented to them", "left-drag: the selected objects travel around the pivot and turn along; right-drag: they keep facing the same way", "on Orbit: pins the selected bone, node or object as the pivot (again: releases it); without a pin the first selected object is the pivot", "on Orbit (left or right): menu: Local = the pivot's axes, Global = the world's, Crosshair = around the camera's focus point (X and Z follow the camera, level with the ground); X / Y / Z", "on a box with a value: type a value for all selected (Enter or a click outside: apply, Esc: cancel, Tab: next line)", "Gaze point selected: the coloured Move row moves it on the world's axes", "left-click: the tools menu on the left of the window, right-click: on the right (horizontal window: above / below); the same click again closes it. Drag it by its empty space; close to the window it docks. Each click remembers its own place; middle-click: back to the default places", "left-click, then click a button: explains that button (Esc, Enter or a click elsewhere: cancel); right-click: this window (drag it anywhere; it opens in its usual place again)", "on i: explains one button after another until Esc, Enter or a click elsewhere", "on the gear: opens the settings under the window (again: closes them)", "left box: part on / off; right box: its nodes shown / hidden. Hands: < > or a click on the number (type it) pick a hand pattern; with the FK hand off it shows at once, with the FK hand on the arrow puts it into the FK hand. Animation Ref.: the animation's pose into FK (IK part: the IK handles onto it). IK Mirror / FK Mirror: the pose on screen into the IK handles / into FK. FK & IK: both on at once. Works on all selected characters.", "click: picks the slot that the copy and paste buttons use (yellow frame); right-click: picks a filled slot and pastes it at once; middle-click: empties it. B = bones / IK nodes, C = character, O = object, G = global. Copy takes everything; paste sets only the checked parts, on everything selected, as one undo step.", "Pose = animation, FK / IK, DragDoll on / off, hands, expression, look; State = the outfit worn, clothes, accessories, eyes, mouth, tears, blush, fluids; Position = position and rotation; Dynamics = HSPE's dynamic bones (hair, clothes); Breasts = HSPE's breast dynamics; Blendshapes = HSPE's blend shapes (face, body, clothes). Pose onto the other sex: IK as is, FK matched by bone name, the animation through Animation Retarget when it is installed (else not copied).", "Copy Global takes the world position and rotation of the driving bone, the first IK node, the gaze point or the first object; Paste Global puts the selected ones there (FK bones: rotation only).", "like HSUS: everything selected (objects, bones, IK nodes) goes back to position 0, rotation 0 and scale 1, where it has them", "Counter opposite on, two or more fingers of a hand selected: FK X / Y / Z spread them (thumb and little finger turn opposite ways, the fingers between them less; selected fingers of the other hand do the same)", "left-drag: play the animation back and forth; right-drag: animation speed (all selected characters, 0 to 3); middle-click: restart the animation; double-click: type a speed", "drag: rolls the camera / widens (right) or narrows (left) the view; middle-click: level again / the game's default view angle", "left-drag: look around from where the camera stands; right-drag: walk (up / down = forward / back, left / right = sideways); Alt+right-drag: fly where the camera looks. The focus point stays where it is (F still centres the selected object), or comes along with \"Move crosshair\" in the box's menu (double-click).", "on Look / Walk: turns the camera, where it stands, to face its focus point again", "near another selected node: makes it the driving node (yellow ring)", "on a node: adds it to the selection or takes it out", "over the window: moves the selected bones along their chains", "over the window: grows or shrinks each chain", "opens and closes this window",
		"# Explanations (left-click on i, then on a button)", "Click a button to see what it does (Esc: cancel)", "Click one button after another to see what they do (Esc: done)", "Right-click i: the full information window", "Close", "Closes the window. The toolbar button or the shortcut key opens it again.", "Tools menu", "Copy/Paste and Kinematics.", "Left-click / right-click: opens it left / right of the window (horizontal window: above / below). Again: closes it.", "Drag it by its empty space; close to the window it docks. Each click remembers its own place.", "Middle-click: back to the default places.", "Edit layout", "Left-click: edit mode. Drag the buttons in or out of the hidden tray to hide or show them. Esc or Enter: done.", "Right-click: opens or closes the hidden buttons tray; the buttons in it work as usual.", "Handle buttons: also into the small buttons area (three cells). While dragging them, right-click or the wheel turns them upright or side by side.", "Click: puts every button of this window layout back in its first place.", "Closes the hidden buttons tray (right-click on the pencil opens it again).", "Settings", "Left-click: opens the settings above the window. Right-click: below it. Again: closes them.", "Copy / Reset / Paste Transform", "Left-click: Copy Transform (position, rotation, scale) of the driving bone or first selected object.", "Middle-click: Reset Transform (position 0, rotation 0, scale 1) for everything selected.", "Right-click: Paste Transform onto everything selected.", "Move to Camera", "Click: moves the selected characters / items to the camera's focus point (the crosshair).", "Right-click: the same, but they keep their distances to each other.", "Reset XYZ", "Click: sets the rotation of what is selected (bones, IK nodes, characters or items) to 0.", "Shift+click: the child bones keep their direction.", "Ctrl+click: Reset Transform (position 0, rotation 0 and scale 1 for everything selected).", "Move XZ (world)", "Left-drag: moves the selected characters / items along the ground.", "Middle-click: X and Z to 0.", "Double-click: type a value.", "Click: type a value.", "Move Y (world)", "Left-drag: moves the selected characters / items up and down.", "Middle-click: Y to 0 (the floor).", "Middle-click: pins the selected bone, node or object as the pivot, or releases it.", "Double-click: opens the menu.", "Rotate {0} (world)", "Left-drag: turns the selected characters / items around the world's {0} axis.", "Right-drag: all selected turn around the first one.", "Middle-click: this angle to 0.", "Move {0} (own axes)", "Drag: moves the selected IK nodes, item parts, characters or items along their own {0} axis.", "Middle-click: resets it (not on IK nodes).", "Scale {0}", "Left-drag: scales the selected characters / items, and all parented objects, along their own {0} axis.", "Right-drag: scales only the selected ones.", "Middle-click: back to 1 (Alt: only the selected ones).", "Rotate {0} (own axes)", "Left-drag: turns the selected bones, IK nodes, characters or items around their own {0} axis.", "Right-drag: the same, but the child bones keep their direction.", "Right-drag: free turn, the child bones keep their direction (Shift: roll).", "Move XZ (own axes)", "Drag: moves the selected IK nodes, item parts, characters or items along the ground.", "IK nodes and item parts: right-drag moves them along the screen.", "Free Rotate", "Left-drag: turns what is selected freely, as seen from the camera.", "Alt+drag: rolls it around the view direction.", "Middle-click: all angles to 0.", "Shift+drag: rolls it around the view direction.", "Scale XYZ", "Left-drag: scales the selected characters / items, and all parented objects.", "Middle-click: back to 1 (Alt+middle-click: only the selected ones).", "Animation", "Left-drag: moves the animation back and forth.", "Right-drag: adjusts animation speed.", "Middle-click: restarts the animation.", "Camera tilt", "Drag: rolls the camera.", "Middle-click: level again.", "Field of view", "Drag right: wider view. Drag left: narrower.", "Middle-click: the game's default.", "Left-drag: looks around from where the camera stands.", "Right-drag: walks. Alt+right-drag: flies where the camera looks.", "Middle-click: turns the camera to its focus point again.", "Copy Camera", "Click: remembers the camera view.", "Paste Camera", "Click: goes back to the remembered camera view.", "Counterrotate / Countermove", "Click: on / off. With both sides of a left / right pair selected, the second one moves the opposite way.", "{0}+drag: switches it for that drag only.", "With several fingers of a hand selected, they spread.", "Ctrl+click: mirrors the pose of the selected characters, left and right swapped (HSPE's Swap Pose; needs HSPE).", "Select Opposite", "Click: selects the same bones or IK nodes on the other side instead.", "Ctrl+click: mirror opposite limb (the driving bone's hand with its fingers, arm or leg).", "Right-click: takes them out again.", "Add Opposite", "Click: adds the same bones or IK nodes on the other side.", "How fast all boxes react to dragging.", "Ctrl+drag on a box: slower. Shift+drag: faster.", "Middle-click: back to the default.", "Closes the tools menu.", "Node size", "Size of the FK nodes of all characters and items.", "Reset slider", "Click: back to the default.", "Click: the game's movement handles.", "Click: the game's rotation handles.", "Click: the game's scale handles.", "Mouse and key combinations as in the original Move Controller and ExtraMoveAxis.", "Knees, elbows and finger joints turn on one axis only.", "Those joints also stay in their natural range. Needs Joint hinge.", "Shows the main window in two rows.", "One click (instead of a double-click) on a box with a value opens the input box.", "Copies selections, characters, objects and world positions through six slots.", "FK, IK and DragDoll switches, node visibility, hand patterns.", "Click: picks the slot that Copy and Paste use.", "Right-click: picks it and pastes it at once.", "Middle-click: empties it.", "B = bones, C = character, O = object, G = global.", "Click: remembers which bones or IK nodes are selected.", "Click: selects the same ones on the selected character or item.", "Click: checks or unchecks the whole group.", "Pastes the animation, FK / IK, DragDoll, hands, expression and look. Works with Animation Retargeter if installed.", "Pastes the outfit, clothes, accessories, eyes, mouth, tears, blush and fluids.", "Pastes where the character stands and faces.", "Pastes HSPE's dynamic bones (hair, clothes).", "Pastes HSPE's breast dynamics.", "Pastes HSPE's blend shapes (face, body, clothes).", "Click: copies everything about the selected character into the slot.", "Click: sets the checked parts on all selected characters.", "The object's position in its group.", "The object's rotation in its group.", "The object's scale.", "The coordinates from the scene's origin.", "The rotation from the scene's XYZ axes.", "Click: copies position, rotation and scale of the first selected object into the slot.", "Click: sets the checked parts on all selected objects.", "Click: copies where the selected bone, node or object is in the world.", "Click: puts everything selected there (FK bones: only the rotation).", "Click: position 0, rotation 0 and scale 1 for everything selected.", "Click: FK on / off for the selected characters.", "Click: IK on / off for the selected characters.", "Click: FK and IK on at the same time.", "Click: DragDoll on / off for the selected characters. Requires the DragDoll plugin.", "Click: copies the animation's pose into FK.", "Click: moves the IK handles onto the pose on screen.", "Click: moves the IK handles onto the animation's pose.", "Click: copies the pose on screen into FK.", "FK of this part on / off.", "Shows or hides this part's nodes.", "All IK parts on / off.", "IK of this part on / off.", "Hand pattern", "Click: puts the picked pattern into the FK hand.", "Click: picks the previous pattern.", "Click: picks the next pattern.", "Click: type the pattern's number.", "Click: adds Timeline tracks for everything selected: rotation for FK bones, position (and rotation for hands and feet) for IK nodes, position and rotation for characters and items.", "Shift+click: scale tracks too (characters and items).", "All of it is one undo step in Timeline. Needs Timeline 2.1.0 or newer.", "Click: resets all transforms (position 0, rotation 0, scale 1) for everything selected.", "Space+drag: along the X axis only.", "Space+right-drag: along the Z axis only.", "Alt+drag: moves them along the screen.", "Right-drag: rotates around the world X axis.", "Alt+right-drag: rotates around the world Z axis.", "Right-drag: rotates them around the Y axis.", "Left-drag: the selected objects circle the pivot and turn along.", "Right-drag: they keep facing the same way.", "Ctrl+drag: all selected turn around the crosshair.", "Alt+drag: Orbit around the first one.", "Double-click: opens the menu (Move crosshair).", "Move crosshair", "Click: the camera's focus point (the crosshair) comes along with Look / Walk, or stays.", "Driving node circle", "A circle around the driving node: the bone, node or object the boxes act on first.", "Compact window", "Copy Transform", "Paste Transform", "Click: copies the transform (position, rotation, scale) of the first selected object (the same clipboard as C R P).", "Click: pastes the transform onto everything selected.", "A smaller main window, horizontal or vertical: short sliders with their icon on the knob (middle-click resets them)."
	};

	// Unity's name for the Windows language, and the file name it uses.
	private static readonly string[] LanguageCodes = new string[]
	{
		"English", "en", "Japanese", "ja", "ChineseSimplified", "zh-CN", "ChineseTraditional", "zh-TW", "Chinese", "zh",
		"Korean", "ko", "German", "de", "French", "fr", "Spanish", "es", "Portuguese", "pt", "Italian", "it",
		"Russian", "ru", "Ukrainian", "uk", "Polish", "pl", "Czech", "cs", "Slovak", "sk", "Slovenian", "sl",
		"Dutch", "nl", "Swedish", "sv", "Norwegian", "no", "Danish", "da", "Finnish", "fi", "Icelandic", "is",
		"Hungarian", "hu", "Hugarian", "hu", "Greek", "el", "Turkish", "tr", "Romanian", "ro", "Bulgarian", "bg",
		"Vietnamese", "vi", "Thai", "th", "Indonesian", "id", "Arabic", "ar", "Hebrew", "he", "Catalan", "ca",
		"Estonian", "et", "Latvian", "lv", "Lithuanian", "lt", "Belarusian", "be", "SerboCroatian", "sh",
		"Basque", "eu", "Afrikaans", "af", "Faroese", "fo"
	};

	private static readonly Dictionary<string, string> lang = new Dictionary<string, string>();

	private static bool loaded;

	internal static string T(string english)
	{
		string value;
		return lang.TryGetValue(english, out value) ? value : english;
	}

	// hs1.6: next to the plugin's own DLL first (Plugins\PluginTranslation\MoveController). Under Unity 6
	// (StudioNEOModern) the game's data folder can be somewhere else, so the old way found no files there.
	private static string Folder()
	{
		List<string> list = new List<string>();
		try
		{
			string location = typeof(Translation).Assembly.Location;
			if (!string.IsNullOrEmpty(location))
			{
				list.Add(Path.GetDirectoryName(location));
			}
		}
		catch (Exception)
		{
		}
		try
		{
			list.Add(Path.Combine(Path.GetDirectoryName(Application.dataPath), "Plugins"));
		}
		catch (Exception)
		{
		}
		try
		{
			list.Add(Path.Combine(Directory.GetCurrentDirectory(), "Plugins"));
		}
		catch (Exception)
		{
		}
		foreach (string item in list)
		{
			string text = Path.Combine(Path.Combine(item, "PluginTranslation"), "MoveController");
			if (Directory.Exists(text))
			{
				return text;
			}
		}
		string text2 = ((list.Count > 0) ? list[0] : "Plugins");
		return Path.Combine(Path.Combine(text2, "PluginTranslation"), "MoveController");
	}

	internal static void Load()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		lang.Clear();
		string text = Folder();
		try
		{
			Directory.CreateDirectory(text);
			WriteTemplate(Path.Combine(text, "en.txt"));
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not write the translation template: " + ex.Message));
		}
		string text2 = "auto";
		try
		{
			text2 = (ModPrefs.GetString(Hs1Settings.Section, "language", "auto", true) ?? "").Trim();
		}
		catch (Exception)
		{
		}
		List<string> list = new List<string>();
		if (text2.Length == 0 || text2.Equals("auto", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = SystemLanguageCode();
			if (text3 != null)
			{
				list.Add(text3);
				int num = text3.IndexOf('-');
				if (num > 0)
				{
					list.Add(text3.Substring(0, num));
				}
			}
		}
		else
		{
			list.Add(text2.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ? text2.Substring(0, text2.Length - 4) : text2);
		}
		foreach (string item in list)
		{
			if (item.Equals("en", StringComparison.OrdinalIgnoreCase))
			{
				break;
			}
			string text4 = Path.Combine(text, item + ".txt");
			if (!File.Exists(text4))
			{
				continue;
			}
			try
			{
				int num2 = ReadFile(text4);
				Debug.Log((object)("[MoveController] language \"" + item + "\": " + num2 + " of " + LabelCount() + " window labels translated (" + text4 + ")"));
			}
			catch (Exception ex2)
			{
				lang.Clear();
				Debug.LogWarning((object)("[MoveController] could not read the translation " + text4 + ": " + ex2.Message));
			}
			return;
		}
		// hs1.7: also says which language setting was read and from which modprefs.ini (a second game folder, such
		// as a Unity 6 port, has its own UserData\modprefs.ini).
		string text5 = "";
		try
		{
			text5 = Path.Combine(Path.Combine(Environment.CurrentDirectory, "UserData"), "modprefs.ini");
		}
		catch (Exception)
		{
		}
		Debug.Log((object)("[MoveController] language: English" + ((list.Count > 0 && !list[0].Equals("en", StringComparison.OrdinalIgnoreCase)) ? (" (no " + list[0] + ".txt in " + text + ")") : "") + " (setting language=" + text2 + ((text2.Length == 0 || text2.Equals("auto", StringComparison.OrdinalIgnoreCase)) ? (", Windows language " + Application.systemLanguage) : "") + ", read from " + text5 + ")"));
	}

	private static string SystemLanguageCode()
	{
		string text = Application.systemLanguage.ToString();
		for (int i = 0; i + 1 < LanguageCodes.Length; i += 2)
		{
			if (LanguageCodes[i] == text)
			{
				return LanguageCodes[i + 1];
			}
		}
		return null;
	}

	private static int LabelCount()
	{
		int num = 0;
		string[] labelKeys = LabelKeys;
		foreach (string text in labelKeys)
		{
			if (!text.StartsWith("#"))
			{
				num++;
			}
		}
		return num;
	}

	private static bool IsLabelKey(string key)
	{
		return key.Length > 0 && !key.StartsWith("#") && Array.IndexOf(LabelKeys, key) >= 0;
	}

	private static string Escape(string s)
	{
		return s.Replace("\n", "\\n");
	}

	private static string Unescape(string s)
	{
		return s.Replace("\\n", "\n");
	}

	private static int ReadFile(string path)
	{
		int num = 0;
		string[] array = File.ReadAllLines(path, Encoding.UTF8);
		foreach (string text in array)
		{
			string text2 = text.Trim();
			if (text2.Length == 0 || text2[0] == '#')
			{
				continue;
			}
			// 2.0: some labels contain " = " themselves (and "Pose" is a label too), so the split is at the last =
			// whose left side is a label
			int num2 = -1;
			for (int num3 = text2.IndexOf('='); num3 > 0; num3 = text2.IndexOf('=', num3 + 1))
			{
				if (IsLabelKey(Unescape(text2.Substring(0, num3).Trim())))
				{
					num2 = num3;
				}
			}
			if (num2 > 0)
			{
				string text3 = Unescape(text2.Substring(0, num2).Trim());
				string text4 = Unescape(text2.Substring(num2 + 1).Trim());
				if (text4.Length != 0 && IsLabelKey(text3))
				{
					if (!lang.ContainsKey(text3))
					{
						num++;
					}
					lang[text3] = text4;
				}
			}
		}
		return num;
	}

	private static void WriteTemplate(string path)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("# Move Controller Extra - translation of the window labels (plugin version " + MoveCtrlPlugin.PLUGIN_VERSION + ")");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# This English file is rewritten by the plugin, so do not edit it. To translate:");
		stringBuilder.AppendLine("#  1. Copy it into this folder and name the copy after your language code:");
		stringBuilder.AppendLine("#     de.txt, fr.txt, es.txt, ru.txt, ja.txt, ko.txt, zh-CN.txt, zh-TW.txt, ...");
		stringBuilder.AppendLine("#  2. Change only the text after each = sign. Leave the text before it as it is.");
		stringBuilder.AppendLine("#  3. Keep \\n where a label is split over two lines.");
		stringBuilder.AppendLine("#  4. Keep labels short: the boxes are small, and text that is too long is shown smaller.");
		stringBuilder.AppendLine("#  5. Save the file as UTF-8 text.");
		stringBuilder.AppendLine("# Lines starting with # are notes. A label you leave out stays in English.");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# The plugin uses the Windows language. To choose another one, set language in modprefs.ini,");
		stringBuilder.AppendLine("# section [MoveController], for example: language = de   (auto = Windows language, en = English).");
		stringBuilder.AppendLine("# To share a translation, give other players your file: they put it in this same folder");
		stringBuilder.AppendLine("# (Plugins\\PluginTranslation\\MoveController) and restart the game.");
		stringBuilder.AppendLine("#");
		stringBuilder.AppendLine("# Translated by: ");
		string[] labelKeys = LabelKeys;
		foreach (string text in labelKeys)
		{
			if (text.StartsWith("#"))
			{
				stringBuilder.AppendLine();
				stringBuilder.AppendLine(text);
			}
			else
			{
				string text2 = Escape(text);
				stringBuilder.Append(text2).Append(" = ").AppendLine(text2);
			}
		}
		string text3 = stringBuilder.ToString();
		if (!File.Exists(path) || !(File.ReadAllText(path, Encoding.UTF8) == text3))
		{
			File.WriteAllText(path, text3, new UTF8Encoding(true));
		}
	}
}
