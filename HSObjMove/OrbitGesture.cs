using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

using Object = UnityEngine.Object;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using MoveEqualsCommand = Studio.GuideCommand.MoveEqualsCommand;
using RotationEqualsCommand = Studio.GuideCommand.RotationEqualsCommand;

// 2.0-b7: Orbit. The selected characters / items travel around a pivot: the pinned node (a character's bone,
// a node of an item, an IK node or an object, see MoveCtrlWindow.TogglePin) or, with nothing pinned, the first
// selected object, which then stays where it is. turn = true (left-drag): they also turn as they travel, like
// one rigid group; false (right-drag): they keep facing the same way. The axis is X / Y / Z of the world
// (Global) or of the pivot (Local). Worked out from the start of the drag; one undo step.
internal sealed class OrbitGesture
{
	private sealed class Entry
	{
		public ObjectCtrlInfo obj;

		public Transform t;

		public Vector3 startWorldPos;

		public Quaternion startWorldRot;

		public Vector3 startPos;

		public Vector3 startRot;
	}

	private readonly List<Entry> entries = new List<Entry>();

	private Vector3 pivotPos;

	private Vector3 worldAxis;

	private bool turn;

	private float sum;

	internal bool Active { get; private set; }

	// usePoint (2.0-b8, Crosshair): the pivot is that point (the camera's focus point) and every selected object
	// orbits, around pointAxis (2.0-b9: the camera's level right / forward for X / Z, the world's up for Y).
	internal bool Begin(List<ObjectCtrlInfo> objs, Transform pin, bool turnAlong, int axisIndex, bool local, bool usePoint = false, Vector3 point = default(Vector3), Vector3 pointAxis = default(Vector3))
	{
		Cancel();
		if (objs == null || objs.Count == 0)
		{
			return false;
		}
		Transform val = pin;
		ObjectCtrlInfo objectCtrlInfo = null;
		Vector3 val2 = ((axisIndex == 0) ? Vector3.right : ((axisIndex == 2) ? Vector3.forward : Vector3.up));
		if (usePoint)
		{
			val = null;
			pivotPos = point;
			worldAxis = ((pointAxis.sqrMagnitude > 1E-06f) ? pointAxis.normalized : val2);
		}
		else
		{
			if ((Object)(object)val == (Object)null)
			{
				objectCtrlInfo = objs[0];
				if (!Usable(objectCtrlInfo))
				{
					return false;
				}
				val = objectCtrlInfo.guideObject.transformTarget;
			}
			pivotPos = val.position;
			worldAxis = (local ? (val.rotation * val2) : val2);
		}
		turn = turnAlong;
		sum = 0f;
		foreach (ObjectCtrlInfo obj in objs)
		{
			// the pivot object itself stays (unpinned: the first one; pinned: an object that is the pin)
			if (obj == objectCtrlInfo || !Usable(obj) || ((Object)(object)val != (Object)null && (Object)(object)obj.guideObject.transformTarget == (Object)(object)val))
			{
				continue;
			}
			Entry entry = new Entry();
			entry.obj = obj;
			entry.t = obj.guideObject.transformTarget;
			entry.startWorldPos = entry.t.position;
			entry.startWorldRot = entry.t.rotation;
			entry.startPos = obj.guideObject.changeAmount.pos;
			entry.startRot = obj.guideObject.changeAmount.rot;
			entries.Add(entry);
		}
		// an object parented (in the scene) to another one that orbits goes along with it already
		for (int num = entries.Count - 1; num >= 0; num--)
		{
			for (int i = 0; i < entries.Count; i++)
			{
				if (i != num && entries[num].t.IsChildOf(entries[i].t))
				{
					entries.RemoveAt(num);
					break;
				}
			}
		}
		Active = entries.Count > 0;
		return Active;
	}

	private static bool Usable(ObjectCtrlInfo obj)
	{
		return obj != null && (Object)(object)obj.guideObject != (Object)null && (Object)(object)obj.guideObject.transformTarget != (Object)null && obj.guideObject.changeAmount != null;
	}

	// delta: this frame's mouse movement (right = positive); degPerUnit: Move Controller's rotation speed.
	internal void Update(Vector2 delta, float degPerUnit)
	{
		if (!Active)
		{
			return;
		}
		sum += delta.x;
		Quaternion val = Quaternion.AngleAxis(sum * degPerUnit, worldAxis);
		foreach (Entry entry in entries)
		{
			Vector3 val2 = pivotPos + val * (entry.startWorldPos - pivotPos);
			Transform parent = entry.t.parent;
			entry.obj.guideObject.changeAmount.pos = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(val2) : val2);
			if (turn)
			{
				Quaternion val3 = val * entry.startWorldRot;
				Quaternion val4 = (((Object)(object)parent != (Object)null) ? (Quaternion.Inverse(parent.rotation) * val3) : val3);
				entry.obj.guideObject.changeAmount.rot = val4.eulerAngles;
			}
		}
	}

	// Ends the drag and returns its undo step (null when nothing changed).
	internal ICommand Finish()
	{
		if (!Active)
		{
			return null;
		}
		Active = false;
		List<EqualsInfo> list = new List<EqualsInfo>();
		List<EqualsInfo> list2 = new List<EqualsInfo>();
		foreach (Entry entry in entries)
		{
			int dicKey = entry.obj.objectInfo.dicKey;
			ChangeAmount changeAmount = entry.obj.guideObject.changeAmount;
			if (changeAmount.pos != entry.startPos)
			{
				EqualsInfo equalsInfo = new EqualsInfo();
				equalsInfo.dicKey = dicKey;
				equalsInfo.oldValue = entry.startPos;
				equalsInfo.newValue = changeAmount.pos;
				list.Add(equalsInfo);
			}
			if (changeAmount.rot != entry.startRot)
			{
				EqualsInfo equalsInfo2 = new EqualsInfo();
				equalsInfo2.dicKey = dicKey;
				equalsInfo2.oldValue = entry.startRot;
				equalsInfo2.newValue = changeAmount.rot;
				list2.Add(equalsInfo2);
			}
		}
		entries.Clear();
		List<ICommand> list3 = new List<ICommand>();
		if (list.Count > 0)
		{
			list3.Add((ICommand)(object)new MoveEqualsCommand(list.ToArray()));
		}
		if (list2.Count > 0)
		{
			list3.Add((ICommand)(object)new RotationEqualsCommand(list2.ToArray()));
		}
		if (list3.Count == 0)
		{
			return null;
		}
		return (list3.Count == 1) ? list3[0] : ((ICommand)(object)new CombinedCommand(list3));
	}

	internal void Cancel()
	{
		Active = false;
		entries.Clear();
	}
}
