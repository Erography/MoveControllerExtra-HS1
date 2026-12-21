using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using IllusionPlugin;
using UnityEngine;

namespace HSObjMove;

// 2.2-b8: where the windows are and how their buttons are arranged lives in its own file,
// UserData\MoveController\window.ini, instead of modprefs.ini (which holds every plugin's settings). Only what
// differs from the default is written: a layout put back to its default disappears from the file. The first
// time (no file yet) the old entries are moved over from modprefs.ini and deleted there.
internal static class UiStore
{
	private static readonly string[] Keys = new string[12]
	{
		"windowLeft", "windowTop", "windowLeftHorizontal", "windowTopHorizontal", "toolsPlaceLeftClick", "toolsPlaceRightClick", "toolsPlaceLeftClickHorizontal", "toolsPlaceRightClickHorizontal", "trayOpen", "trayPlace",
		"layoutVertical", "layoutHorizontal"
	};

	private static Dictionary<string, string> values;

	private static bool warned;

	private static string Folder => Path.Combine(Path.Combine(Environment.CurrentDirectory, "UserData"), "MoveController");

	private static string FilePath => Path.Combine(Folder, "window.ini");

	private static void Load()
	{
		if (values != null)
		{
			return;
		}
		values = new Dictionary<string, string>();
		try
		{
			if (File.Exists(FilePath))
			{
				string[] array = File.ReadAllLines(FilePath);
				foreach (string text in array)
				{
					string text2 = text.Trim();
					if (text2.Length == 0 || text2[0] == ';' || text2[0] == '#' || text2[0] == '[')
					{
						continue;
					}
					int num = text2.IndexOf('=');
					if (num > 0)
					{
						values[text2.Substring(0, num).Trim()] = text2.Substring(num + 1).Trim();
					}
				}
			}
			else
			{
				MoveFromModPrefs();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not read " + FilePath + ": " + ex.Message));
		}
	}

	private static void MoveFromModPrefs()
	{
		foreach (string key in Keys)
		{
			try
			{
				if (ModPrefs.HasKey(Hs1Settings.Section, key))
				{
					string text = ModPrefs.GetString(Hs1Settings.Section, key, "", false);
					if (!string.IsNullOrEmpty(text))
					{
						values[key] = text;
					}
					DeleteModPref(key);
				}
			}
			catch (Exception)
			{
			}
		}
		Write();
	}

	public static string Get(string key, string defaultValue = "")
	{
		Load();
		string value;
		return values.TryGetValue(key, out value) ? value : defaultValue;
	}

	public static bool Has(string key)
	{
		Load();
		return values.ContainsKey(key);
	}

	public static void Set(string key, string value)
	{
		Load();
		string value2;
		if (!values.TryGetValue(key, out value2) || !(value2 == value))
		{
			values[key] = value;
			Write();
		}
	}

	public static void Remove(string key)
	{
		Load();
		if (values.Remove(key))
		{
			Write();
		}
	}

	private static void Write()
	{
		try
		{
			Directory.CreateDirectory(Folder);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("; Move Controller Extra: window places, tools menu places, the hidden buttons tray and edited layouts.\r\n");
			stringBuilder.Append("; Delete this file to put them all back to their defaults (with the game closed).\r\n");
			stringBuilder.Append("[MoveController]\r\n");
			List<string> list = new List<string>(Keys);
			foreach (string key in values.Keys)
			{
				if (!list.Contains(key))
				{
					list.Add(key);
				}
			}
			foreach (string item in list)
			{
				string value;
				if (values.TryGetValue(item, out value))
				{
					stringBuilder.Append(item).Append('=').Append(value)
						.Append("\r\n");
				}
			}
			File.WriteAllText(FilePath, stringBuilder.ToString());
		}
		catch (Exception ex)
		{
			if (!warned)
			{
				warned = true;
				Debug.LogWarning((object)("[MoveController] could not write " + FilePath + ": " + ex.Message));
			}
		}
	}

	// modprefs.ini is a Windows ini file (IPA reads and writes it through kernel32); a null value deletes the key.
	[DllImport("kernel32", CharSet = CharSet.Ansi)]
	private static extern bool WritePrivateProfileString(string section, string key, string value, string fileName);

	internal static void DeleteModPref(string key)
	{
		try
		{
			string text = Path.Combine(Path.Combine(Environment.CurrentDirectory, "UserData"), "modprefs.ini");
			if (File.Exists(text))
			{
				WritePrivateProfileString(Hs1Settings.Section, key, null, text);
			}
		}
		catch (Exception)
		{
		}
	}
}
