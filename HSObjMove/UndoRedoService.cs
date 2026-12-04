using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Debug = UnityEngine.Debug;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using RotationEqualsCommand = Studio.GuideCommand.RotationEqualsCommand;
using MoveEqualsCommand = Studio.GuideCommand.MoveEqualsCommand;

internal class UndoRedoService
{
	public Vector3 MoveDelta = Vector3.zero;

	public Vector3 RotationDelta = Vector3.zero;

	public Dictionary<int, Vector3> OldRotations = new Dictionary<int, Vector3>();

	public readonly Dictionary<int, Vector3> OldPositions = new Dictionary<int, Vector3>();

	private MoveObjectService moveObjectService;

	public EqualsInfo[] CreateUndoRotateForAllSelected(List<ObjectCtrlInfo> selectedObjs)
	{
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			int dicKey = selectedObj.objectInfo.dicKey;
			ChangeAmount changeAmount = global::Studio.Studio.GetChangeAmount(dicKey);
			if (changeAmount != null && OldRotations.TryGetValue(dicKey, out var value))
			{
				EqualsInfo val = new EqualsInfo();
				val.dicKey = dicKey;
				val.newValue = changeAmount.rot;
				val.oldValue = value;
				list.Add(val);
			}
		}
		return list.ToArray();
	}

	public void CreateUndoForMove(List<ObjectCtrlInfo> selectedObjs)
	{
		// HS1 fix build: one undo step for all moved objects (it used to push one step per object,
		// each holding a half-filled list).
		List<EqualsInfo> list = new List<EqualsInfo>();
		for (int i = 0; i < selectedObjs.Count; i++)
		{
			ObjectCtrlInfo val = selectedObjs[i];
			int dicKey = val.objectInfo.dicKey;
			if (OldPositions.TryGetValue(dicKey, out var value))
			{
				list.Add(new EqualsInfo
				{
					dicKey = dicKey,
					newValue = val.guideObject.transformTarget.localPosition,
					oldValue = value
				});
			}
		}
		if (list.Count > 0)
		{
			Singleton<UndoRedoManager>.Instance.Push((ICommand)(object)new MoveEqualsCommand(list.ToArray()));
		}
		OldPositions.Clear();
	}

	// 2.0: one undo step for a right-drag on a global Rotate box (positions and rotations of all selected).
	public void createUndoForRelativeRotation(List<ObjectCtrlInfo> selectedObjs)
	{
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			int dicKey = selectedObj.objectInfo.dicKey;
			ChangeAmount changeAmount = global::Studio.Studio.GetChangeAmount(dicKey);
			if (changeAmount != null && OldPositions.TryGetValue(dicKey, out var value))
			{
				list.Add(new EqualsInfo
				{
					dicKey = dicKey,
					newValue = changeAmount.pos,
					oldValue = value
				});
			}
		}
		List<ICommand> list2 = new List<ICommand>();
		EqualsInfo[] array = CreateUndoRotateForAllSelected(selectedObjs);
		if (array.Length != 0)
		{
			list2.Add((ICommand)(object)new RotationEqualsCommand(array));
		}
		if (list.Count > 0)
		{
			list2.Add((ICommand)(object)new MoveEqualsCommand(list.ToArray()));
		}
		if (list2.Count > 0)
		{
			Singleton<UndoRedoManager>.Instance.Push((ICommand)(object)new CombinedCommand(list2));
		}
		OldPositions.Clear();
		resetDelta();
	}

	public void createUndoForRotation(List<ObjectCtrlInfo> selectedObjs)
	{
		EqualsInfo[] array = CreateUndoRotateForAllSelected(selectedObjs);
		if (array.Length != 0)
		{
			RotationEqualsCommand val = new RotationEqualsCommand(array);
			Singleton<UndoRedoManager>.Instance.Push((ICommand)(object)val);
		}
		OldPositions.Clear();
		resetDelta();
	}

	private void resetDelta()
	{
		MoveDelta = Vector3.zero;
		RotationDelta = Vector3.zero;
	}

	internal void setMoveObjectService(MoveObjectService moveObjectService)
	{
		this.moveObjectService = moveObjectService;
	}

	public void StoreOldRotation(List<ObjectCtrlInfo> selectedObjs)
	{
		OldRotations.Clear();
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			int dicKey = selectedObj.objectInfo.dicKey;
			ChangeAmount changeAmount = global::Studio.Studio.GetChangeAmount(dicKey);
			if (changeAmount != null)
			{
				OldRotations.Add(dicKey, changeAmount.rot);
			}
		}
	}

	public void StoreOldPositions(List<ObjectCtrlInfo> selectedObjs)
	{
		OldPositions.Clear();
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			int dicKey = selectedObj.objectInfo.dicKey;
			ChangeAmount changeAmount = global::Studio.Studio.GetChangeAmount(dicKey);
			if (changeAmount != null)
			{
				OldPositions.Add(dicKey, changeAmount.pos);
			}
		}
	}

	public UndoRedoService()
	{
	}
}
