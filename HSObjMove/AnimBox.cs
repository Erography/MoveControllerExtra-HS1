using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// 2.0-b18: the Anim box.
//  left-drag    scrub the selected characters' animation (as before)
//  right-drag   animation speed (all selected characters get the same speed, like the game's speed slider;
//               0 to 3, or up to a higher speed that was already set, e.g. typed with HSUS)
//  middle-click restart the selected characters' animations (the game's Restart)
//  double-click type a speed
// The value line shows the first selected character's speed. Speed changes are one undo step each, with the
// game's own speed undo (AnimeCommand.SpeedCommand).
internal partial class MoveCtrlWindow
{
	private const float AnimSpeedMax = 3f;

	// a right-drag in progress: the characters, their speeds before it, and the speed now
	private readonly List<OCIChar> animSpeedChars = new List<OCIChar>();

	private readonly List<float> animSpeedOld = new List<float>();

	private float animSpeedNow;

	private float animSpeedTop;

	private bool animSpeedDragging;

	private List<OCIChar> SelectedChars()
	{
		List<OCIChar> list = new List<OCIChar>();
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			OCIChar oCIChar = item as OCIChar;
			if (oCIChar != null && !list.Contains(oCIChar))
			{
				list.Add(oCIChar);
			}
		}
		return list;
	}

	private bool BeginAnimSpeed()
	{
		animSpeedChars.Clear();
		animSpeedOld.Clear();
		foreach (OCIChar item in SelectedChars())
		{
			animSpeedChars.Add(item);
			animSpeedOld.Add(item.animeSpeed);
		}
		if (animSpeedChars.Count == 0)
		{
			return false;
		}
		animSpeedNow = animSpeedOld[0];
		animSpeedTop = Mathf.Max(AnimSpeedMax, animSpeedNow);
		animSpeedDragging = true;
		return true;
	}

	private void DragAnimSpeed(Vector2 delta)
	{
		if (!animSpeedDragging || delta.x == 0f)
		{
			return;
		}
		animSpeedNow = Mathf.Clamp(animSpeedNow + delta.x * moveObjectService.AnimationSpeedFactor, 0f, animSpeedTop);
		foreach (OCIChar animSpeedChar in animSpeedChars)
		{
			try
			{
				animSpeedChar.animeSpeed = animSpeedNow;
			}
			catch (Exception)
			{
			}
		}
	}

	private void EndAnimSpeed()
	{
		if (!animSpeedDragging)
		{
			return;
		}
		animSpeedDragging = false;
		bool changed = false;
		for (int i = 0; i < animSpeedChars.Count; i++)
		{
			if (Mathf.Abs(animSpeedOld[i] - animSpeedNow) > 1E-05f)
			{
				changed = true;
			}
		}
		if (changed)
		{
			PushAnimSpeed(animSpeedChars, animSpeedNow, animSpeedOld);
		}
		animSpeedChars.Clear();
		animSpeedOld.Clear();
	}

	// Typed value (input box): the same speed for every selected character; from 0 up (no upper limit, as with
	// HSUS's speed field).
	internal void SetAnimSpeed(float speed)
	{
		speed = Mathf.Clamp(speed, 0f, 100f);
		List<OCIChar> list = SelectedChars();
		if (list.Count == 0)
		{
			return;
		}
		List<float> list2 = new List<float>();
		foreach (OCIChar item in list)
		{
			list2.Add(item.animeSpeed);
			item.animeSpeed = speed;
		}
		PushAnimSpeed(list, speed, list2);
	}

	private static void PushAnimSpeed(List<OCIChar> chars, float speed, List<float> old)
	{
		try
		{
			int[] array = new int[chars.Count];
			for (int i = 0; i < chars.Count; i++)
			{
				array[i] = ((ObjectCtrlInfo)chars[i]).objectInfo.dicKey;
			}
			Singleton<UndoRedoManager>.Instance.Push((ICommand)(object)new AnimeCommand.SpeedCommand(array, speed, old.ToArray()));
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] animation speed undo: " + ex.Message));
		}
		RefreshAnimePanel();
	}

	// Middle-click: the game's Restart for every selected character.
	private void RestartAnims()
	{
		foreach (OCIChar item in SelectedChars())
		{
			try
			{
				item.RestartAnime();
			}
			catch (Exception ex)
			{
				Debug.LogWarning((object)("[MoveController] restart animation: " + ex.Message));
			}
		}
	}

	// The game's Anim panel shows the speed; refresh it when it is open.
	private static void RefreshAnimePanel()
	{
		try
		{
			AnimeControl animeControl = Object.FindObjectOfType<AnimeControl>();
			if ((Object)(object)animeControl != (Object)null && ((Behaviour)animeControl).isActiveAndEnabled && animeControl.objectCtrlInfo != null)
			{
				animeControl.UpdateInfo();
			}
		}
		catch (Exception)
		{
		}
	}

	internal static bool ReadAnimSpeed(List<ObjectCtrlInfo> selected, out Vector3 v)
	{
		v = Vector3.zero;
		foreach (ObjectCtrlInfo item in selected)
		{
			OCIChar oCIChar = item as OCIChar;
			if (oCIChar != null)
			{
				v = new Vector3(oCIChar.animeSpeed, 0f, 0f);
				return true;
			}
		}
		return false;
	}

	// "0.9", "0.95", "0.125", "1.0": up to three decimals, shown only when needed (2.0-b19: three, was two)
	internal static string FormatAnimSpeed(float speed)
	{
		return TrimZeros(speed.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
	}
}
