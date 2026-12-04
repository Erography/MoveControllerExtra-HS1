using System;
using System.Collections.Generic;
using System.Linq;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using CameraControl = Studio.CameraControl;

internal class MoveObjectService
{
	private float BaseMoveSpeedFactor = 0.1f;

	private float BaseRotationSpeedFactor = 2f;

	private float BaseAnimationSpeedFactor = 0.05f;

	private float moveSpeedFactor = 1f;

	private float rotationSpeedFactor = 1f;

	private float animationSpeedFactor = 1f;

	private CameraControl cameraControl;

	private UndoRedoService undoRedoService;

	public MoveObjectService(CameraControl cameraControl, UndoRedoService undoRedoService)
	{
		this.cameraControl = cameraControl;
		this.undoRedoService = undoRedoService;
		moveSpeedFactor = BaseMoveSpeedFactor;
		rotationSpeedFactor = BaseRotationSpeedFactor;
		animationSpeedFactor = BaseAnimationSpeedFactor;
	}

	// HS1 fix build: degrees per unit of mouse movement for the FK boxes (follows the speed slider).
	public float RotationSpeed => rotationSpeedFactor;

	// HS1 fix build: world units per unit of mouse movement for moving IK nodes and item parts.
	public float MoveSpeed => moveSpeedFactor;

	// 2.0-b18: animation scrub / speed rate (follows the speed slider)
	public float AnimationSpeedFactor => animationSpeedFactor;

	public void updateSpeedFactors(float val)
	{
		moveSpeedFactor = BaseMoveSpeedFactor * (val / 5f);
		rotationSpeedFactor = BaseRotationSpeedFactor * (val / 5f);
		animationSpeedFactor = BaseAnimationSpeedFactor * (val / 5f);
	}

	public void MoveObjectsToCamera(List<ObjectCtrlInfo> selectedObjs, bool relative)
	{
		if (selectedObjs.Count < 1)
		{
			return;
		}
		undoRedoService.StoreOldPositions(selectedObjs);
		Vector3 position = selectedObjs[0].guideObject.transformTarget.position;
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			if (relative)
			{
				selectedObj.guideObject.transformTarget.position = cameraControl.targetPos + selectedObj.guideObject.transformTarget.position - position;
			}
			else
			{
				selectedObj.guideObject.transformTarget.position = cameraControl.targetPos;
			}
			selectedObj.guideObject.changeAmount.pos = selectedObj.guideObject.transformTarget.localPosition;
		}
		undoRedoService.CreateUndoForMove(selectedObjs);
	}

	public void controlAnimation(List<ObjectCtrlInfo> selectedObjs, Vector2 input)
	{
		try
		{
			foreach (ObjectCtrlInfo selectedObj in selectedObjs)
			{
				if (!(selectedObj is OCIChar))
				{
					continue;
				}
				OCIChar val = (OCIChar)(object)((selectedObj is OCIChar) ? selectedObj : null);
				Animator animator = val.charAnimeCtrl.animator;
				AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(0);
				AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(0);
				float num = input.x * animationSpeedFactor / currentAnimatorClipInfo[0].clip.length;
				float num2 = currentAnimatorStateInfo.normalizedTime + num;
				if (!currentAnimatorStateInfo.loop)
				{
					if (num2 < 0f)
					{
						num2 = 0f;
					}
					if (num2 > 1f)
					{
						num2 = 1f;
					}
				}
				animator.ForceStateNormalizedTime(num2);
			}
		}
		catch (Exception ex)
		{
			Debug.Log((object)ex.ToString());
		}
	}

	public void MoveObj(List<ObjectCtrlInfo> selectedObjs, Vector3 moveAmount)
	{
		Vector3 val = moveAmount * moveSpeedFactor;
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			selectedObj.guideObject.transformTarget.Translate(val, (Space)0);
			selectedObj.guideObject.changeAmount.pos = selectedObj.guideObject.transformTarget.localPosition;
		}
	}

	// 2.0: the global Rotate boxes turn around the world's X / Y / Z axes, also for objects parented to a
	// character's bone or another object (it used to add to the local angles, which follow the parent).
	private static Quaternion WorldTurn(Vector3 degrees)
	{
		return Quaternion.AngleAxis(degrees.x, Vector3.right) * Quaternion.AngleAxis(degrees.y, Vector3.up) * Quaternion.AngleAxis(degrees.z, Vector3.forward);
	}

	// Sets an object's world rotation through its change amount (so the game, undo and saving see it).
	private static void SetWorldRotation(ObjectCtrlInfo obj, Quaternion world)
	{
		Transform transformTarget = obj.guideObject.transformTarget;
		Transform parent = transformTarget.parent;
		Quaternion val = (((Object)(object)parent != (Object)null) ? (Quaternion.Inverse(parent.rotation) * world) : world);
		obj.guideObject.changeAmount.rot = val.eulerAngles;
	}

	private static void SetWorldPosition(ObjectCtrlInfo obj, Vector3 world)
	{
		Transform transformTarget = obj.guideObject.transformTarget;
		Transform parent = transformTarget.parent;
		obj.guideObject.changeAmount.pos = (((Object)(object)parent != (Object)null) ? parent.InverseTransformPoint(world) : world);
	}

	// 2.0: middle-click on the grey boxes. xz = true: world X and Z to 0 (Move XZ), false: world Y to 0 (Move Y).
	public void ResetWorldPosition(List<ObjectCtrlInfo> selectedObjs, bool xz)
	{
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			if (Usable(selectedObj))
			{
				Vector3 position = selectedObj.guideObject.transformTarget.position;
				if (xz)
				{
					position.x = 0f;
					position.z = 0f;
				}
				else
				{
					position.y = 0f;
				}
				SetWorldPosition(selectedObj, position);
			}
		}
	}

	// 2.0: middle-click on a grey Rotate box: that angle (0 = X, 1 = Y, 2 = Z) of the world rotation to 0.
	public void ResetWorldRotation(List<ObjectCtrlInfo> selectedObjs, int axis)
	{
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			if (Usable(selectedObj))
			{
				Vector3 eulerAngles = selectedObj.guideObject.transformTarget.rotation.eulerAngles;
				eulerAngles[axis] = 0f;
				SetWorldRotation(selectedObj, Quaternion.Euler(eulerAngles));
			}
		}
	}

	private static bool Usable(ObjectCtrlInfo obj)
	{
		return obj != null && (Object)(object)obj.guideObject != (Object)null && (Object)(object)obj.guideObject.transformTarget != (Object)null;
	}

	public void RotateObj(List<ObjectCtrlInfo> selectedObjs, Vector3 rotAmount)
	{
		Quaternion val = WorldTurn(rotAmount * rotationSpeedFactor);
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			if (Usable(selectedObj))
			{
				SetWorldRotation(selectedObj, val * selectedObj.guideObject.transformTarget.rotation);
			}
		}
	}

	// 2.0: right-drag on a global Rotate box (X, Y or Z): all selected objects turn together around the first
	// one's position, on that world axis.
	public void RotateRelative(List<ObjectCtrlInfo> selectedObjs, Vector3 rotAmount)
	{
		if (selectedObjs.Count < 1 || !Usable(selectedObjs[0]))
		{
			return;
		}
		Quaternion val = WorldTurn(rotAmount * rotationSpeedFactor);
		Vector3 position = selectedObjs[0].guideObject.transformTarget.position;
		foreach (ObjectCtrlInfo selectedObj in selectedObjs)
		{
			if (Usable(selectedObj))
			{
				Transform transformTarget = selectedObj.guideObject.transformTarget;
				Vector3 world = position + val * (transformTarget.position - position);
				Quaternion world2 = val * transformTarget.rotation;
				SetWorldPosition(selectedObj, world);
				SetWorldRotation(selectedObj, world2);
			}
		}
	}

}
