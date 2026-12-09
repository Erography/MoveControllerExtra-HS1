using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Xml;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// HS1 fix build: moves item parts through HSPE (reflection only, no reference to HSPENeo.dll).
// HSPE puts a PoseController on every item; its bones editor keeps per-bone positions, saves them with the
// scene and restores them on load. MoveController writes into it exactly like HSPE's own Bones page does,
// so a part moved here can be adjusted or reset in HSPE too.
internal static class HspeBridge
{
	private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static bool looked;

	private static bool available;

	private static bool warned;

	internal static bool Available
	{
		get
		{
			if (!looked)
			{
				looked = true;
				try
				{
					Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
					foreach (Assembly assembly in assemblies)
					{
						if (assembly.GetType("HSPE.PoseController", false) != null)
						{
							available = true;
							break;
						}
					}
				}
				catch (Exception)
				{
				}
				Debug.Log((object)("[MoveController] HSPE link: " + (available ? "found (item parts can be moved)" : "HSPE not installed (moving item parts is off)")));
			}
			return available;
		}
	}

	// HSPE's bones editor for an item (or null). Switches the item's HSPE controller on if it was off.
	internal static object Editor(ObjectCtrlInfo owner)
	{
		if (!Available || owner == null || (Object)(object)owner.guideObject == (Object)null || (Object)(object)owner.guideObject.transformTarget == (Object)null)
		{
			return null;
		}
		try
		{
			MonoBehaviour[] components = ((Component)owner.guideObject.transformTarget).GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour val in components)
			{
				if ((Object)(object)val == (Object)null)
				{
					continue;
				}
				for (Type type = ((object)val).GetType(); type != null; type = type.BaseType)
				{
					if (!(type.Name != "PoseController"))
					{
						FieldInfo field = type.GetField("_bonesEditor", Any);
						object obj = ((field == null) ? null : field.GetValue(val));
						if (obj != null && !((Behaviour)val).enabled)
						{
							((Behaviour)val).enabled = true;
						}
						return obj;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Warn("could not reach HSPE for this item: " + ex.Message);
		}
		return null;
	}

	// ---- 2.0-b27: Copy / Paste (Character) "HSPE stuff": dynamic bones and breast dynamics ----

	// HSPE's PoseController on an object (or null).
	private static MonoBehaviour Controller(ObjectCtrlInfo owner)
	{
		if (!Available || owner == null || (Object)(object)owner.guideObject == (Object)null || (Object)(object)owner.guideObject.transformTarget == (Object)null)
		{
			return null;
		}
		MonoBehaviour[] components = ((Component)owner.guideObject.transformTarget).GetComponents<MonoBehaviour>();
		foreach (MonoBehaviour val in components)
		{
			if ((Object)(object)val == (Object)null)
			{
				continue;
			}
			for (Type type = ((object)val).GetType(); type != null; type = type.BaseType)
			{
				if (type.Name == "PoseController")
				{
					return val;
				}
			}
		}
		return null;
	}

	// 2.0-b28: HSPE editors by field name (those the controller has)
	private static List<object> Editors(MonoBehaviour controller, params string[] names)
	{
		List<object> list = new List<object>();
		foreach (string name in names)
		{
			for (Type type = ((object)controller).GetType(); type != null; type = type.BaseType)
			{
				FieldInfo field = type.GetField(name, Any | BindingFlags.DeclaredOnly);
				if (field != null)
				{
					object value = field.GetValue(controller);
					if (value != null)
					{
						list.Add(value);
					}
					break;
				}
			}
		}
		return list;
	}

	// HSPE's own scene-save text for those two editors (the bones it changed, found again by their path under the
	// character, so the same hair or clothes on another character match), or null without HSPE.
	// 2.1: dynamic bones and breast dynamics apart (the Breasts checkbox)
	internal static string SaveDynamics(ObjectCtrlInfo owner)
	{
		return Save(owner, "_dynamicBonesEditor");
	}

	internal static string SaveBreasts(ObjectCtrlInfo owner)
	{
		return Save(owner, "_boobsEditor");
	}

	internal static bool LoadBreasts(ObjectCtrlInfo owner, string xml)
	{
		return Load(owner, xml, "_boobsEditor");
	}

	// 2.1: HSPE's "Swap Pose" button (mirror left / right): FK and IK of the character mirrored, with HSPE's own undo
	// step. False without HSPE (or no HSPE on that character yet).
	internal static bool SwapPose(ObjectCtrlInfo owner)
	{
		try
		{
			MonoBehaviour monoBehaviour = Controller(owner);
			MethodInfo methodInfo = (((Object)(object)monoBehaviour == (Object)null) ? null : ((object)monoBehaviour).GetType().GetMethod("SwapPose", Any, null, Type.EmptyTypes, null));
			if (methodInfo == null)
			{
				return false;
			}
			methodInfo.Invoke(monoBehaviour, null);
			return true;
		}
		catch (Exception ex)
		{
			Warn("could not mirror the pose: " + ex.Message);
			return false;
		}
	}

	// 2.0-b28: HSPE's blend shapes (face, body, clothes; found by their mesh's place under the character)
	internal static string SaveBlendShapes(ObjectCtrlInfo owner)
	{
		return Save(owner, "_blendShapesEditor");
	}

	internal static bool LoadBlendShapes(ObjectCtrlInfo owner, string xml)
	{
		return Load(owner, xml, "_blendShapesEditor");
	}

	private static string Save(ObjectCtrlInfo owner, params string[] names)
	{
		try
		{
			MonoBehaviour monoBehaviour = Controller(owner);
			if ((Object)(object)monoBehaviour == (Object)null)
			{
				return null;
			}
			StringWriter stringWriter = new StringWriter(CultureInfo.InvariantCulture);
			XmlTextWriter xmlTextWriter = new XmlTextWriter(stringWriter);
			xmlTextWriter.WriteStartElement("hspe");
			foreach (object item in Editors(monoBehaviour, names))
			{
				MethodInfo method = item.GetType().GetMethod("SaveXml", Any, null, new Type[1] { typeof(XmlTextWriter) }, null);
				if (method != null)
				{
					method.Invoke(item, new object[1] { xmlTextWriter });
				}
			}
			xmlTextWriter.WriteEndElement();
			xmlTextWriter.Flush();
			return stringWriter.ToString();
		}
		catch (Exception ex)
		{
			Warn("could not read HSPE data: " + ex.Message);
			return null;
		}
	}

	// Puts that text back through HSPE (edits the text doesn't have are reset, like loading a scene).
	internal static bool LoadDynamics(ObjectCtrlInfo owner, string xml)
	{
		return Load(owner, xml, "_dynamicBonesEditor");
	}

	private static bool Load(ObjectCtrlInfo owner, string xml, params string[] names)
	{
		if (string.IsNullOrEmpty(xml))
		{
			return false;
		}
		try
		{
			MonoBehaviour monoBehaviour = Controller(owner);
			if ((Object)(object)monoBehaviour == (Object)null)
			{
				return false;
			}
			XmlDocument xmlDocument = new XmlDocument();
			xmlDocument.LoadXml(xml);
			XmlNode documentElement = xmlDocument.DocumentElement;
			foreach (object item in Editors(monoBehaviour, names))
			{
				MethodInfo method = item.GetType().GetMethod("LoadXml", Any, null, new Type[1] { typeof(XmlNode) }, null);
				if (method != null)
				{
					method.Invoke(item, new object[1] { documentElement });
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			Warn("could not set HSPE data: " + ex.Message);
			return false;
		}
	}

	internal static void Warn(string text)
	{
		if (!warned)
		{
			warned = true;
			Debug.LogWarning((object)("[MoveController] HSPE link: " + text));
		}
	}

	private static object Data(object editor, Transform t)
	{
		FieldInfo field = editor.GetType().GetField("_dirtyBones", Any);
		IDictionary dictionary = ((field == null) ? null : (field.GetValue(editor) as IDictionary));
		if (dictionary == null || !dictionary.Contains(((Component)t).gameObject))
		{
			return null;
		}
		return dictionary[((Component)t).gameObject];
	}

	private static bool Read(object data, string field, out Vector3 value)
	{
		value = Vector3.zero;
		FieldInfo field2 = data.GetType().GetField(field, Any);
		object obj = ((field2 == null) ? null : field2.GetValue(data));
		if (obj == null)
		{
			return false;
		}
		PropertyInfo property = obj.GetType().GetProperty("hasValue", Any);
		if (property == null || !(bool)property.GetValue(obj, null))
		{
			return false;
		}
		PropertyInfo property2 = obj.GetType().GetProperty("value", Any);
		if (property2 == null)
		{
			return false;
		}
		value = (Vector3)property2.GetValue(obj, null);
		return true;
	}

	// Is the part's position currently set in HSPE, and to what?
	internal static bool HasPosition(object editor, Transform t, out Vector3 position)
	{
		position = t.localPosition;
		object obj = Data(editor, t);
		return obj != null && Read(obj, "position", out position);
	}

	// Where the part was before HSPE moved it (its own position when HSPE has not moved it).
	internal static Vector3 Original(object editor, Transform t)
	{
		object obj = Data(editor, t);
		if (obj != null && Read(obj, "position", out var _) && Read(obj, "originalPosition", out var value2))
		{
			return value2;
		}
		return t.localPosition;
	}

	internal static void SetPosition(object editor, Transform t, Vector3 position)
	{
		MethodInfo method = editor.GetType().GetMethod("SetBonePosition", Any, null, new Type[2]
		{
			typeof(Transform),
			typeof(Vector3)
		}, null);
		if (method == null)
		{
			throw new MissingMethodException("HSPE BonesEditor.SetBonePosition");
		}
		method.Invoke(editor, new object[2] { t, position });
		t.localPosition = position;
	}

	// Takes the part's position out of HSPE again (the part goes back to where it was before HSPE moved it).
	internal static void ClearPosition(object editor, Transform t)
	{
		object obj = Data(editor, t);
		if (obj == null)
		{
			return;
		}
		FieldInfo field = obj.GetType().GetField("position", Any);
		if (field != null)
		{
			object value = field.GetValue(obj);
			MethodInfo method = value.GetType().GetMethod("Reset", Any, null, Type.EmptyTypes, null);
			if (method != null)
			{
				method.Invoke(value, null);
				field.SetValue(obj, value);
			}
		}
		MethodInfo method2 = editor.GetType().GetMethod("SetBoneNotDirtyIf", Any, null, new Type[1] { typeof(GameObject) }, null);
		if (method2 != null)
		{
			method2.Invoke(editor, new object[1] { ((Component)t).gameObject });
		}
	}

	// Sets the part to a position; when it equals the original, HSPE forgets the edit instead.
	internal static void Apply(object editor, Transform t, bool set, Vector3 position)
	{
		if (set)
		{
			SetPosition(editor, t, position);
		}
		else
		{
			ClearPosition(editor, t);
		}
	}
}

// HS1 fix build: one undo step for item parts moved through HSPE.
internal sealed class HspeMoveCommand : ICommand
{
	internal sealed class Entry
	{
		public object editor;

		public Transform t;

		public bool oldSet;

		public Vector3 oldPos;

		public bool newSet;

		public Vector3 newPos;
	}

	private readonly List<Entry> entries;

	internal HspeMoveCommand(List<Entry> entries)
	{
		this.entries = entries;
	}

	public void Do()
	{
		Redo();
	}

	public void Redo()
	{
		foreach (Entry entry in entries)
		{
			if ((Object)(object)entry.t != (Object)null)
			{
				try
				{
					HspeBridge.Apply(entry.editor, entry.t, entry.newSet, entry.newPos);
				}
				catch (Exception ex)
				{
					HspeBridge.Warn("redo failed: " + ex.Message);
				}
			}
		}
	}

	public void Undo()
	{
		foreach (Entry entry in entries)
		{
			if ((Object)(object)entry.t != (Object)null)
			{
				try
				{
					HspeBridge.Apply(entry.editor, entry.t, entry.oldSet, entry.oldPos);
				}
				catch (Exception ex)
				{
					HspeBridge.Warn("undo failed: " + ex.Message);
				}
			}
		}
	}
}

// HS1 fix build: several undo steps pushed as one (e.g. Reset XYZ on an item part: rotation and position).
internal sealed class CombinedCommand : ICommand
{
	private readonly List<ICommand> parts;

	internal CombinedCommand(List<ICommand> parts)
	{
		this.parts = parts;
	}

	public void Do()
	{
		foreach (ICommand part in parts)
		{
			part.Do();
		}
	}

	public void Redo()
	{
		foreach (ICommand part in parts)
		{
			part.Redo();
		}
	}

	public void Undo()
	{
		for (int num = parts.Count - 1; num >= 0; num--)
		{
			parts[num].Undo();
		}
	}
}
