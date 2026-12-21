using System;
using System.Collections.Generic;
using System.Reflection;
using Studio;
using UnityEngine;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;

// 2.2: "Add to Timeline" (tools menu, FK & IK tab). Adds Timeline tracks for everything selected in one go, through
// mucski's HSTimeline 2.1.0 API: Timeline.Timeline.AddInterpolable(owner, modelId, oci, parameter), called by
// reflection so Move Controller Extra still loads without Timeline. All calls in one frame are one undo step in Timeline.
//  FK bones                     -> rotation (X / Y / Z tracks)
//  IK nodes, item parts         -> position, plus rotation where the node turns (hands, feet)
//  gaze point                   -> position
//  characters / items           -> position and rotation (Shift+click: scale too)
internal partial class MoveCtrlWindow
{
	private Button timelineButton;

	private static MethodInfo timelineAdd;

	private static bool timelineLooked;

	private static MethodInfo TimelineAdd()
	{
		if (timelineAdd != null || timelineLooked)
		{
			return timelineAdd;
		}
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				Type type = assembly.GetType("Timeline.Timeline", false);
				if (type != null)
				{
					timelineAdd = type.GetMethod("AddInterpolable", BindingFlags.Static | BindingFlags.Public, null, new Type[4]
					{
						typeof(string),
						typeof(string),
						typeof(ObjectCtrlInfo),
						typeof(object)
					}, null);
					// found Timeline: no need to look again, even if it is an older version without the call
					timelineLooked = true;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Timeline lookup: " + ex.Message));
		}
		return timelineAdd;
	}

	private static bool TimelineCall(string modelId, ObjectCtrlInfo oci, GuideObject g)
	{
		try
		{
			object obj = timelineAdd.Invoke(null, new object[4] { "Timeline", modelId, oci, g });
			return obj is bool && (bool)obj;
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Timeline AddInterpolable " + modelId + ": " + ((ex.InnerException != null) ? ex.InnerException.Message : ex.Message)));
			return false;
		}
	}

	private void BuildTimelineButton(RectTransform panel)
	{
		timelineButton = Clone(ResetButton, "AddToTimeline");
		// 2.2-b3: full width at the bottom of the Kinematics tab, teal
		PlaceButton(timelineButton, (Transform)panel, ToolsWidth / 2f, 424f, ToolsWidth - 12f, 21f, Translation.T("Add to Timeline"), delegate
		{
			AddSelectedToTimeline(timelineButton);
		});
		SetEnabled(timelineButton, true);
		Tint(timelineButton, new Color(0.62f, 0.86f, 0.8f, 1f));
	}

	private void AddSelectedToTimeline(Button near = null)
	{
		near = near ?? timelineButton;
		if (TimelineAdd() == null)
		{
			ShowToast(Translation.T("Needs Timeline 2.1.0 or newer"), near);
			return;
		}
		bool scale = ShiftHeld();
		int targets = 0;
		int added = 0;
		// FK bones (the driving bone first)
		if (fkSelected && fkManagerService.Owner != null)
		{
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				if (orderedBoneInfo != null && (Object)(object)orderedBoneInfo.guideObject != (Object)null)
				{
					targets++;
					if (TimelineCall("guideObjectRot", fkManagerService.Owner, orderedBoneInfo.guideObject))
					{
						added++;
					}
				}
			}
		}
		// IK nodes, item parts, gaze point
		foreach (GuideObject item in ikSelected)
		{
			if ((Object)(object)item == (Object)null)
			{
				continue;
			}
			ObjectCtrlInfo objectCtrlInfo = OwnerOfGuide(item);
			if (objectCtrlInfo == null)
			{
				continue;
			}
			targets++;
			bool flag = false;
			if (item.enablePos)
			{
				flag |= TimelineCall("guideObjectPos", objectCtrlInfo, item);
			}
			if (item.enableRot)
			{
				flag |= TimelineCall("guideObjectRot", objectCtrlInfo, item);
			}
			if (flag)
			{
				added++;
			}
		}
		// no bones or nodes: the selected characters / items themselves
		if (targets == 0)
		{
			foreach (ObjectCtrlInfo item2 in AllSelected)
			{
				if (item2 == null || (Object)(object)item2.guideObject == (Object)null)
				{
					continue;
				}
				targets++;
				bool flag2 = TimelineCall("guideObjectPos", item2, item2.guideObject);
				flag2 |= TimelineCall("guideObjectRot", item2, item2.guideObject);
				if (scale)
				{
					flag2 |= TimelineCall("guideObjectScale", item2, item2.guideObject);
				}
				if (flag2)
				{
					added++;
				}
			}
		}
		if (targets == 0)
		{
			ShowToast(Translation.T("Select bones, IK nodes, characters or items first"), near);
		}
		else if (added == 0)
		{
			ShowToast(Translation.T("Already in Timeline (or Timeline isn't ready)"), near);
		}
		else
		{
			ShowToast(string.Format(Translation.T("Added to Timeline: {0} of {1}"), added, targets), near);
		}
	}

	// The character or item a selected node belongs to (IK node, item FK part, gaze point).
	private ObjectCtrlInfo OwnerOfGuide(GuideObject g)
	{
		ObjectCtrlInfo objectCtrlInfo = OwnerIn(AllSelected, g);
		if (objectCtrlInfo != null || !Singleton<Studio.Studio>.IsInstance())
		{
			return objectCtrlInfo;
		}
		return OwnerIn(Singleton<Studio.Studio>.Instance.dicObjectCtrl.Values, g);
	}

	private static ObjectCtrlInfo OwnerIn(IEnumerable<ObjectCtrlInfo> list, GuideObject g)
	{
		foreach (ObjectCtrlInfo item in list)
		{
			if (item == null)
			{
				continue;
			}
			OCIChar val = item as OCIChar;
			if (val != null)
			{
				if (val.listIKTarget != null)
				{
					foreach (OCIChar.IKInfo item2 in val.listIKTarget)
					{
						if (item2 != null && (Object)(object)item2.guideObject == (Object)(object)g)
						{
							return item;
						}
					}
				}
				if (val.lookAtInfo != null && (Object)(object)val.lookAtInfo.guideObject == (Object)(object)g)
				{
					return item;
				}
				if (val.listBones != null)
				{
					foreach (BoneInfo listBone in val.listBones)
					{
						if (listBone != null && (Object)(object)listBone.guideObject == (Object)(object)g)
						{
							return item;
						}
					}
				}
			}
			OCIItem val2 = item as OCIItem;
			if (val2 == null || val2.listBones == null)
			{
				continue;
			}
			foreach (BoneInfo listBone2 in val2.listBones)
			{
				if (listBone2 != null && (Object)(object)listBone2.guideObject == (Object)(object)g)
				{
					return item;
				}
			}
		}
		return null;
	}
}
