using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using MoveEqualsCommand = Studio.GuideCommand.MoveEqualsCommand;
using ScaleEqualsCommand = Studio.GuideCommand.ScaleEqualsCommand;

// 2.0-b2: moving and scaling whole characters / items along their own (local) axes, for the coloured Move
// and Scale rows when only characters or items are selected (no node). Every value is worked out from the
// start of the drag, so nothing drifts; the whole drag (or reset) is one undo step.
internal sealed class ObjGesture
{
	private sealed class Entry
	{
		public ObjectCtrlInfo obj;

		public ChangeAmount amount;

		public Transform t;

		public Vector3 startWorld;

		public Vector3 startPos;

		public Vector3 startScale;

		public Quaternion rot;

		// the axis this entry scales on (2.0-b3: a child may use another of its own axes, the one closest to the
		// parent's axis); -1 = all three
		public int axis;

		// 2.0-b6: the selected object this one is parented to (null for the selected ones)
		public Entry top;
	}

	private readonly List<Entry> entries = new List<Entry>();

	private bool scale;

	private int axis;

	private Vector2 sum;

	private Vector3 camRight;

	private Vector3 camForward;

	private Vector3 camUp;

	internal bool Active { get; private set; }

	// isScale: false = move, true = scale. axisIndex: 0/1/2 = that local axis; -1 = Move: the local XZ plane
	// (mouse right/up = camera right/forward laid onto that plane), Scale: all three axes together.
	// withChildren (scale only, 2.0-b3): the objects parented to them in the workspace (items on a character's
	// bones, ...) grow and shrink with them. The game keeps every object's own size whatever its parent's
	// scale, so without this they keep their size.
	internal bool Begin(List<ObjectCtrlInfo> objs, bool isScale, int axisIndex, bool withChildren = false)
	{
		Cancel();
		scale = isScale;
		axis = axisIndex;
		sum = Vector2.zero;
		Camera main = Camera.main;
		Transform val = (((Object)(object)main != (Object)null) ? ((Component)main).transform : null);
		camRight = (((Object)(object)val != (Object)null) ? val.right : Vector3.right);
		camForward = (((Object)(object)val != (Object)null) ? val.forward : Vector3.forward);
		camUp = (((Object)(object)val != (Object)null) ? val.up : Vector3.up);
		foreach (ObjectCtrlInfo obj in objs)
		{
			if (obj == null || (Object)(object)obj.guideObject == (Object)null || (Object)(object)obj.guideObject.transformTarget == (Object)null)
			{
				continue;
			}
			GuideObject guideObject = obj.guideObject;
			if (isScale ? (!guideObject.enableScale) : (!guideObject.enablePos))
			{
				continue;
			}
			Add(obj, axisIndex);
		}
		if (isScale && withChildren)
		{
			int count = entries.Count;
			for (int i = 0; i < count; i++)
			{
				AddChildren(entries[i], entries[i].obj.treeNodeObject);
				AddHierarchyChildren(entries[i]);
			}
			// 2.0-b4: a line in the log, to see what was found
			List<string> list = new List<string>();
			for (int j = count; j < entries.Count; j++)
			{
				list.Add(((Object)entries[j].t).name);
			}
			int num = 0;
			for (int k = 0; k < count; k++)
			{
				TreeNodeObject treeNodeObject = entries[k].obj.treeNodeObject;
				num += (((Object)(object)treeNodeObject != (Object)null) ? treeNodeObject.childCount : 0);
			}
			Debug.Log((object)("[MoveController] scale with parented objects: " + count + " selected (workspace children: " + num + "), " + (entries.Count - count) + " parented found" + ((list.Count > 0) ? (" (" + string.Join(", ", list.ToArray()) + ")") : "")));
		}
		Active = entries.Count > 0;
		return Active;
	}

	private Entry Add(ObjectCtrlInfo obj, int entryAxis)
	{
		ChangeAmount changeAmount = obj.guideObject.changeAmount;
		if (changeAmount == null)
		{
			return null;
		}
		Entry entry = new Entry();
		entry.obj = obj;
		entry.amount = changeAmount;
		entry.t = obj.guideObject.transformTarget;
		entry.startWorld = entry.t.position;
		entry.startPos = changeAmount.pos;
		entry.startScale = changeAmount.scale;
		entry.rot = entry.t.rotation;
		entry.axis = entryAxis;
		entries.Add(entry);
		return entry;
	}

	private bool Has(ObjectCtrlInfo obj)
	{
		foreach (Entry entry in entries)
		{
			if (entry.obj == obj)
			{
				return true;
			}
		}
		return false;
	}

	// Every workspace child (and their children) of the top entry that can be scaled, on its own axis closest
	// to the top entry's scale axis.
	private void AddChildren(Entry top, TreeNodeObject node)
	{
		if ((Object)(object)node == (Object)null || node.child == null || !Singleton<global::Studio.Studio>.IsInstance())
		{
			return;
		}
		foreach (TreeNodeObject item in node.child)
		{
			ObjectCtrlInfo value;
			if ((Object)(object)item == (Object)null || !Singleton<global::Studio.Studio>.Instance.dicInfo.TryGetValue(item, out value))
			{
				continue;
			}
			if (value != null && !Has(value) && (Object)(object)value.guideObject != (Object)null && (Object)(object)value.guideObject.transformTarget != (Object)null && value.guideObject.enableScale)
			{
				Entry entry = Add(value, ClosestAxis(top, value.guideObject.transformTarget.rotation));
				if (entry != null)
				{
					entry.top = top;
				}
			}
			AddChildren(top, item);
		}
	}

	// 2.0-b4: also every studio object whose transform sits anywhere under the top entry's transform (on a
	// bone, under another object ...), whether or not the workspace shows it as a child.
	private void AddHierarchyChildren(Entry top)
	{
		if (!Singleton<global::Studio.Studio>.IsInstance())
		{
			return;
		}
		List<Entry> list = new List<Entry>();
		foreach (ObjectCtrlInfo value in Singleton<global::Studio.Studio>.Instance.dicObjectCtrl.Values)
		{
			if (value == null || Has(value) || (Object)(object)value.guideObject == (Object)null || !value.guideObject.enableScale)
			{
				continue;
			}
			Transform transformTarget = value.guideObject.transformTarget;
			if ((Object)(object)transformTarget != (Object)null && (Object)(object)transformTarget != (Object)(object)top.t && transformTarget.IsChildOf(top.t))
			{
				Entry entry = Add(value, ClosestAxis(top, transformTarget.rotation));
				if (entry != null)
				{
					entry.top = top;
					list.Add(entry);
				}
			}
		}
	}

	private static int ClosestAxis(Entry top, Quaternion childRot)
	{
		if (top.axis < 0)
		{
			return -1;
		}
		Vector3 val = top.rot * Axis(top.axis);
		int result = 0;
		float num = -1f;
		for (int i = 0; i < 3; i++)
		{
			float num2 = Mathf.Abs(Vector3.Dot(childRot * Axis(i), val));
			if (num2 > num)
			{
				num = num2;
				result = i;
			}
		}
		return result;
	}

	private static Vector3 Axis(int i)
	{
		return (i == 0) ? Vector3.right : ((i == 1) ? Vector3.up : Vector3.forward);
	}

	// delta: this frame's mouse movement; speed: world units per unit of mouse movement (the speed slider).
	internal void Update(Vector2 delta, float speed)
	{
		if (!Active)
		{
			return;
		}
		sum += delta;
		foreach (Entry entry in entries)
		{
			if (scale)
			{
				// 2.0-b3: half the b2 speed
				float num = Mathf.Exp(sum.x * speed * 0.25f);
				Vector3 startScale = entry.startScale;
				if (entry.axis < 0)
				{
					startScale *= num;
				}
				else
				{
					startScale[entry.axis] = startScale[entry.axis] * num;
				}
				entry.amount.scale = Floor(startScale);
				ApplyScale(entry);
				continue;
			}
			Vector3 val;
			if (axis >= 0)
			{
				Vector3 val2 = ((axis == 0) ? Vector3.right : ((axis == 1) ? Vector3.up : Vector3.forward));
				val = entry.rot * val2 * (sum.x * speed * 0.5f);
			}
			else
			{
				Vector3 val3 = entry.rot * Vector3.up;
				Vector3 val4 = Vector3.ProjectOnPlane(camRight, val3);
				Vector3 val5 = Vector3.ProjectOnPlane(camForward, val3);
				if (val5.sqrMagnitude < 0.0001f)
				{
					val5 = Vector3.ProjectOnPlane(camUp, val3);
				}
				// 2.0-b3: the local moves run at half the b2 speed
				val = (val4.normalized * sum.x + val5.normalized * sum.y) * (speed * 0.5f);
			}
			Vector3 val6 = entry.startWorld + val;
			Transform parent = entry.t.parent;
			entry.amount.pos = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(val6) : val6);
		}
	}

	// Middle-click: Move = that local position value (-1: X and Z) back to 0; Scale = that axis (-1: all) to 1,
	// objects parented to them (when Begin was called withChildren) by the same ratio.
	// target (2.0-b10): the scale the selected objects get (1 = reset; a typed value)
	internal void Reset(float target = 1f)
	{
		if (!Active)
		{
			return;
		}
		foreach (Entry entry in entries)
		{
			if (scale)
			{
				Vector3 startScale = entry.startScale;
				if (entry.top != null)
				{
					// 2.0-b6: a parented object changes by the same ratio as its selected parent, along its own
					// axis closest to each of the parent's axes (so its own size relative to the parent is kept)
					Vector3 val = Ratio(entry.top);
					for (int i = 0; i < 3; i++)
					{
						Vector3 val2 = entry.rot * Axis(i);
						int num = 0;
						float num2 = -1f;
						for (int j = 0; j < 3; j++)
						{
							float num3 = Mathf.Abs(Vector3.Dot(val2, entry.top.rot * Axis(j)));
							if (num3 > num2)
							{
								num2 = num3;
								num = j;
							}
						}
						startScale[i] = startScale[i] * val[num];
					}
					entry.amount.scale = Floor(startScale);
				}
				else
				{
					if (axis < 0)
					{
						startScale = Vector3.one * target;
					}
					else
					{
						startScale[axis] = target;
					}
					entry.amount.scale = startScale;
				}
				ApplyScale(entry);
			}
			else
			{
				Vector3 startPos = entry.startPos;
				if (axis < 0)
				{
					startPos.x = 0f;
					startPos.z = 0f;
				}
				else
				{
					startPos[axis] = 0f;
				}
				entry.amount.pos = startPos;
			}
		}
	}

	// 2.0-b4: puts the scale on the transform right away, the way the game does every frame (the object's
	// own size in the world = its scale value, whatever its parents' scale), parents before children.
	private static void ApplyScale(Entry e)
	{
		ApplyScaleTo(e.obj);
	}

	internal static void ApplyScaleTo(ObjectCtrlInfo obj)
	{
		if (obj == null || (Object)(object)obj.guideObject == (Object)null || !obj.guideObject.calcScale)
		{
			return;
		}
		Transform transformTarget = obj.guideObject.transformTarget;
		if ((Object)(object)transformTarget == (Object)null)
		{
			return;
		}
		Vector3 localScale = transformTarget.localScale;
		Vector3 lossyScale = transformTarget.lossyScale;
		Vector3 scale = (obj.guideObject.enableScale ? obj.guideObject.changeAmount.scale : Vector3.one);
		if (Mathf.Abs(lossyScale.x) < 1E-06f || Mathf.Abs(lossyScale.y) < 1E-06f || Mathf.Abs(lossyScale.z) < 1E-06f)
		{
			return;
		}
		transformTarget.localScale = new Vector3(localScale.x / lossyScale.x * scale.x, localScale.y / lossyScale.y * scale.y, localScale.z / lossyScale.z * scale.z);
	}

	// New scale / old scale of a selected object being reset, per axis.
	private Vector3 Ratio(Entry top)
	{
		Vector3 result = Vector3.one;
		for (int i = 0; i < 3; i++)
		{
			if ((axis < 0 || axis == i) && Mathf.Abs(top.startScale[i]) > 1E-06f)
			{
				result[i] = 1f / top.startScale[i];
			}
		}
		return result;
	}

	private static Vector3 Floor(Vector3 v)
	{
		return new Vector3(Mathf.Max(v.x, 0.001f), Mathf.Max(v.y, 0.001f), Mathf.Max(v.z, 0.001f));
	}

	// Ends the action and returns its undo step (null when nothing changed).
	internal ICommand Finish()
	{
		if (!Active)
		{
			return null;
		}
		Active = false;
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (Entry entry in entries)
		{
			Vector3 val = (scale ? entry.startScale : entry.startPos);
			Vector3 val2 = (scale ? entry.amount.scale : entry.amount.pos);
			if (val != val2)
			{
				EqualsInfo equalsInfo = new EqualsInfo();
				equalsInfo.dicKey = entry.obj.objectInfo.dicKey;
				equalsInfo.oldValue = val;
				equalsInfo.newValue = val2;
				list.Add(equalsInfo);
			}
		}
		entries.Clear();
		if (list.Count == 0)
		{
			return null;
		}
		if (scale)
		{
			// 2.0-b5: not the game's ScaleEqualsCommand: that only sets the values, and objects that are not
			// selected kept their old size on screen until clicked
			return (ICommand)(object)new ScaleSetCommand(list);
		}
		return (ICommand)(object)new MoveEqualsCommand(list.ToArray());
	}

	internal void Cancel()
	{
		Active = false;
		entries.Clear();
	}
}

// 2.0-b5: undo step for a scale drag or reset: sets the scale values back (or again) and puts them on the objects
// on screen right away, parents before children, also for objects that are not selected.
internal sealed class ScaleSetCommand : ICommand
{
	private readonly List<EqualsInfo> items;

	internal ScaleSetCommand(List<EqualsInfo> items)
	{
		this.items = items;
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
		if (!Singleton<global::Studio.Studio>.IsInstance())
		{
			return;
		}
		Dictionary<int, ObjectCtrlInfo> dicObjectCtrl = Singleton<global::Studio.Studio>.Instance.dicObjectCtrl;
		List<ObjectCtrlInfo> list = new List<ObjectCtrlInfo>();
		foreach (EqualsInfo item in items)
		{
			ObjectCtrlInfo value;
			if (dicObjectCtrl.TryGetValue(item.dicKey, out value) && value != null && (Object)(object)value.guideObject != (Object)null)
			{
				value.guideObject.changeAmount.scale = (newValues ? item.newValue : item.oldValue);
				list.Add(value);
			}
		}
		foreach (ObjectCtrlInfo item2 in list)
		{
			ObjGesture.ApplyScaleTo(item2);
		}
	}
}
