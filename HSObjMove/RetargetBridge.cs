using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Studio;
using UnityEngine;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// 2.0-b29: Tanko's Animation Male/Female Retargeter (TankoHS1AnimationRetarget.dll), when it is installed. None of
// its code is copied: its own objects are made and called by reflection, the way its window does.
//  - Paste Pose onto a character of the other sex: a retarget group is started (source = the copied character,
//    target = the pasted one), so the target follows the source's animation. It shows in the Retargeter's window
//    and can be stopped there. A later Pose paste (or Undo) onto that character stops the group Move Controller
//    started for it.
//  - Animation Ref. on a character that follows another one through the Retargeter copies the pose it shows.
internal static class RetargetBridge
{
	private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static bool looked;

	private static Type windowType;

	private static Type groupType;

	private static Type characterType;

	// the groups Move Controller started, by target
	private static readonly Dictionary<OCIChar, object> ourGroups = new Dictionary<OCIChar, object>();

	private static void Look()
	{
		if (looked)
		{
			return;
		}
		looked = true;
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				Type type = assembly.GetType("Tanko.HS1AnimationRetarget.RetargetWindow", false);
				if (type != null)
				{
					windowType = type;
					groupType = assembly.GetType("Tanko.HS1AnimationRetarget.RetargetGroup", false);
					characterType = assembly.GetType("Tanko.HS1AnimationRetarget.StudioCharacter", false);
					Debug.Log((object)"[MoveController] Animation Retargeter found");
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Animation Retargeter lookup: " + ex.Message));
		}
	}

	internal static bool Available
	{
		get
		{
			Look();
			return windowType != null && groupType != null && characterType != null;
		}
	}

	private static object Field(object instance, string name)
	{
		if (instance == null)
		{
			return null;
		}
		for (Type type = instance.GetType(); type != null; type = type.BaseType)
		{
			FieldInfo field = type.GetField(name, Any | BindingFlags.DeclaredOnly);
			if (field != null)
			{
				return field.GetValue(instance);
			}
			PropertyInfo property = type.GetProperty(name, Any | BindingFlags.DeclaredOnly);
			if (property != null)
			{
				return property.GetValue(instance, null);
			}
		}
		return null;
	}

	private static void SetField(object instance, string name, object value)
	{
		FieldInfo field = instance.GetType().GetField(name, Any);
		if (field != null)
		{
			field.SetValue(instance, value);
		}
	}

	private static object Call(object instance, string name)
	{
		MethodInfo method = instance.GetType().GetMethod(name, Any, null, Type.EmptyTypes, null);
		return (method != null) ? method.Invoke(instance, null) : null;
	}

	private static Component Window()
	{
		return (windowType == null) ? null : (Object.FindObjectOfType(windowType) as Component);
	}

	private static IList Groups()
	{
		return Field(Window(), "groups") as IList;
	}

	// The Retargeter's view of a character (its StudioCharacter), or null.
	private static object Character(OCIChar c, bool female)
	{
		if (c == null || (Object)(object)c.treeNodeObject == (Object)null || !Singleton<global::Studio.Studio>.IsInstance())
		{
			return null;
		}
		MethodInfo method = characterType.GetMethod("ReadCharacter", Any);
		if (method == null)
		{
			return null;
		}
		return method.Invoke(null, new object[3]
		{
			Singleton<global::Studio.Studio>.Instance.dicInfo,
			c.treeNodeObject,
			female
		});
	}

	// Starts one group: the targets follow source (characters of the other sex). 2.0-b30: all targets of a paste go
	// into the same group. Returns an empty string when it runs, else why not.
	internal static string Start(OCIChar source, List<OCIChar> targets)
	{
		if (!Available || source == null || targets == null || targets.Count == 0)
		{
			return "Animation Retargeter not installed";
		}
		foreach (OCIChar target in targets)
		{
			Stop(target);
		}
		try
		{
			IList list = Groups();
			if (list == null)
			{
				return "Animation Retargeter window not found";
			}
			bool flag = source.oiCharInfo.sex == 1;
			object obj = Character(source, flag);
			if (obj == null)
			{
				return "Animation Retargeter could not read the copied character";
			}
			object obj2 = Activator.CreateInstance(groupType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[1] { list }, null);
			// female to male unless maleToFemale; Sources = femaleCharacters / maleCharacters by that
			SetField(obj2, "maleToFemale", !flag);
			IList list2 = Field(obj2, flag ? "femaleCharacters" : "maleCharacters") as IList;
			IList list3 = Field(obj2, flag ? "maleCharacters" : "femaleCharacters") as IList;
			if (list2 == null || list3 == null)
			{
				return "Animation Retargeter version not supported";
			}
			list2.Add(obj);
			List<OCIChar> list4 = new List<OCIChar>();
			foreach (OCIChar target2 in targets)
			{
				object obj3 = Character(target2, !flag);
				if (obj3 != null)
				{
					list3.Add(obj3);
					list4.Add(target2);
				}
			}
			if (list4.Count == 0)
			{
				return "Animation Retargeter could not read the characters";
			}
			list.Add(obj2);
			Call(obj2, "StartLinks");
			if (!(Field(obj2, "IsRunning") is bool) || !(bool)Field(obj2, "IsRunning"))
			{
				string result = (Field(obj2, "status") as string) ?? "Animation Retargeter did not start";
				Remove(list, obj2);
				return result;
			}
			foreach (OCIChar item in list4)
			{
				ourGroups[item] = obj2;
			}
			Debug.Log((object)("[MoveController] Animation Retargeter: " + list4.Count + " character(s) follow " + NameOf(source)));
			return "";
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Animation Retargeter start: " + ex));
			return "Animation Retargeter error (see the log)";
		}
	}

	// The Retargeter's character object is this character.
	private static bool Matches(object studioCharacter, OCIChar c)
	{
		if (studioCharacter == null || c == null)
		{
			return false;
		}
		Transform val = (((Object)(object)((ObjectCtrlInfo)c).guideObject != (Object)null) ? ((ObjectCtrlInfo)c).guideObject.transformTarget : null);
		Animator val2 = (((Object)(object)c.charAnimeCtrl != (Object)null) ? c.charAnimeCtrl.animator : null);
		Transform val3 = Field(studioCharacter, "Root") as Transform;
		Animator val4 = Field(studioCharacter, "Animator") as Animator;
		return ((Object)(object)val3 != (Object)null && (Object)(object)val3 == (Object)(object)val) || ((Object)(object)val4 != (Object)null && (Object)(object)val4 == (Object)(object)val2);
	}

	// Takes this character out of the group Move Controller started for it (2.0-b30: the other characters of that
	// group keep following; an empty group is stopped). Groups made in the Retargeter's window are left.
	internal static void Stop(OCIChar target)
	{
		if (target == null || !ourGroups.TryGetValue(target, out var value))
		{
			return;
		}
		ourGroups.Remove(target);
		try
		{
			if (Field(value, "links") is IList list)
			{
				for (int num = list.Count - 1; num >= 0; num--)
				{
					if (Matches(Field(list[num], "Target"), target))
					{
						Call(list[num], "Release");
						list.RemoveAt(num);
					}
				}
			}
			if (Field(value, "Targets") is IList list2)
			{
				for (int num2 = list2.Count - 1; num2 >= 0; num2--)
				{
					if (Matches(list2[num2], target))
					{
						list2.RemoveAt(num2);
					}
				}
			}
			IList list3 = Field(value, "links") as IList;
			if (list3 == null || list3.Count == 0)
			{
				Call(value, "Stop");
				IList list4 = Groups();
				if (list4 != null)
				{
					Remove(list4, value);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Animation Retargeter stop: " + ex.Message));
		}
	}

	// Takes a group out of the window's list (keeping one group and a valid page in the window).
	private static void Remove(IList groups, object group)
	{
		int num = groups.IndexOf(group);
		if (num < 0 || groups.Count <= 1)
		{
			return;
		}
		groups.RemoveAt(num);
		Component val = Window();
		if ((Object)(object)val != (Object)null && Field(val, "selectedGroup") is int num2 && num2 >= groups.Count)
		{
			SetField(val, "selectedGroup", groups.Count - 1);
		}
	}

	// The character follows another one through the Retargeter now (any running group).
	internal static bool IsTarget(OCIChar c)
	{
		if (!Available || c == null)
		{
			return false;
		}
		try
		{
			IList list = Groups();
			if (list == null)
			{
				return false;
			}
			Transform val = (((Object)(object)((ObjectCtrlInfo)c).guideObject != (Object)null) ? ((ObjectCtrlInfo)c).guideObject.transformTarget : null);
			Animator val2 = (((Object)(object)c.charAnimeCtrl != (Object)null) ? c.charAnimeCtrl.animator : null);
			foreach (object item in list)
			{
				if (!(Field(item, "links") is IList list2))
				{
					continue;
				}
				foreach (object item2 in list2)
				{
					object instance = Field(item2, "Target");
					Transform val3 = Field(instance, "Root") as Transform;
					Animator val4 = Field(instance, "Animator") as Animator;
					if (((Object)(object)val3 != (Object)null && (Object)(object)val3 == (Object)(object)val) || ((Object)(object)val4 != (Object)null && (Object)(object)val4 == (Object)(object)val2))
					{
						return true;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private static string NameOf(OCIChar c)
	{
		try
		{
			return c.treeNodeObject.textName;
		}
		catch (Exception)
		{
			return "?";
		}
	}
}
