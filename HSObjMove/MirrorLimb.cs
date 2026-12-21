using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using RotationEqualsCommand = Studio.GuideCommand.RotationEqualsCommand;

// 2.2: Ctrl+click on Select Opposite = mirror opposite limb. The limb of the driving FK bone is copied, mirrored, onto
// the other side of the character:
//  hand or finger bone      -> the hand with all its fingers (and the game's hand pattern of that side)
//  shoulder or arm bone     -> shoulder, upper arm, elbow (lower arm) and wrist (hand)
//  leg bone                 -> upper leg, knee (lower leg), ankle / foot and toes
// Each bone's own bend (its FK rotation, relative to its parent) is mirrored across the character's centre plane,
// so the copy looks the same whatever the parents do (a hand keeps its bend on a differently posed arm). FK
// rotation 0 on every bone is taken as the symmetric rest pose; whatever the left and right bones' own axes are,
// the copy comes out mirrored. The centre plane is measured on the nearest centre bone above both limbs.
// One undo step (the game's own).
internal partial class MoveCtrlWindow
{
	private enum LimbKind
	{
		None,
		Hand,
		Arm,
		Leg
	}

	private static LimbKind LimbOf(string name)
	{
		if (name == null || Hs1Settings.MirrorName(name) == null)
		{
			return LimbKind.None;
		}
		string text = name.ToLowerInvariant();
		if (text.Contains("_j_hand_"))
		{
			return LimbKind.Hand;
		}
		if (text.Contains("_j_shoulder_") || text.Contains("_j_armup") || text.Contains("_j_armlow"))
		{
			return LimbKind.Arm;
		}
		if (text.Contains("_j_legup") || text.Contains("_j_leglow") || text.Contains("_j_foot") || text.Contains("_j_toes"))
		{
			return LimbKind.Leg;
		}
		return LimbKind.None;
	}

	// Is this FK bone part of the limb (same side as sideName's last letter)?
	private static bool InLimb(string name, LimbKind kind, char side)
	{
		if (name == null || Hs1Settings.MirrorName(name) == null || char.ToUpperInvariant(name[name.Length - 1]) != side)
		{
			return false;
		}
		string text = name.ToLowerInvariant();
		switch (kind)
		{
		case LimbKind.Hand:
			return text.Contains("_j_hand_");
		case LimbKind.Arm:
			// the wrist is the hand bone itself (cf_J_Hand_L), not its fingers
			return text.Contains("_j_shoulder_") || text.Contains("_j_armup") || text.Contains("_j_armlow") || (text.Contains("_j_hand_") && text.Length == text.IndexOf("_j_hand_", StringComparison.Ordinal) + 9);
		case LimbKind.Leg:
			return text.Contains("_j_legup") || text.Contains("_j_leglow") || text.Contains("_j_foot") || text.Contains("_j_toes");
		default:
			return false;
		}
	}

	private void MirrorOppositeLimb(UnityEngine.UI.Button near)
	{
		try
		{
			if (MirrorLimbNow())
			{
				ShowToast(Translation.T("Opposite limb mirrored"), near);
			}
			else
			{
				ShowToast(Translation.T("Select an FK bone of a hand, arm or leg"), near);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] mirror opposite limb: " + ex));
		}
	}

	private bool MirrorLimbNow()
	{
		if (!fkSelected)
		{
			return false;
		}
		OCIChar chara = fkManagerService.Owner as OCIChar;
		List<BoneInfo> orderedBoneInfos = fkManagerService.getOrderedBoneInfos();
		BoneInfo boneInfo = fkManagerService.ActiveBone;
		if (BoneName(boneInfo) == null || !orderedBoneInfos.Contains(boneInfo))
		{
			boneInfo = ((orderedBoneInfos.Count > 0) ? orderedBoneInfos[0] : null);
		}
		string text = BoneName(boneInfo);
		LimbKind kind = LimbOf(text);
		if (chara == null || kind == LimbKind.None || (Object)(object)((ObjectCtrlInfo)chara).guideObject == (Object)null)
		{
			return false;
		}
		char side = char.ToUpperInvariant(text[text.Length - 1]);
		List<BoneInfo> allBones = fkManagerService.AllBones;
		HashSet<Transform> fkSet = new HashSet<Transform>();
		foreach (BoneInfo item in allBones)
		{
			if (item != null && (Object)(object)item.guideObject != (Object)null && (Object)(object)item.guideObject.transformTarget != (Object)null)
			{
				fkSet.Add(item.guideObject.transformTarget);
			}
		}
		// source bone -> partner on the other side
		List<KeyValuePair<BoneInfo, BoneInfo>> pairs = new List<KeyValuePair<BoneInfo, BoneInfo>>();
		foreach (BoneInfo item2 in allBones)
		{
			string text2 = BoneName(item2);
			if (InLimb(text2, kind, side))
			{
				BoneInfo boneInfo2 = FindBone(allBones, Hs1Settings.MirrorName(text2));
				if (boneInfo2 != null && BoneName(boneInfo2) != null && boneInfo2.boneInfo != null)
				{
					pairs.Add(new KeyValuePair<BoneInfo, BoneInfo>(item2, boneInfo2));
				}
			}
		}
		if (pairs.Count == 0)
		{
			return false;
		}
		Transform anchor = CommonAncestor(T(pairs[0].Key), T(pairs[0].Value));
		if ((Object)(object)anchor == (Object)null)
		{
			return false;
		}
		// the character's left/right axis in the anchor's frame (rest pose)
		Transform root = ((ObjectCtrlInfo)chara).guideObject.transformTarget;
		Quaternion rest;
		Vector3 normal = (RelRotation(anchor, root, fkSet, true, out rest) ? (Quaternion.Inverse(rest) * Vector3.right) : (Quaternion.Inverse(anchor.rotation) * (root.rotation * Vector3.right)));
		normal = normal.normalized;
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (KeyValuePair<BoneInfo, BoneInfo> pair in pairs)
		{
			Transform transform = T(pair.Key);
			Transform transform2 = T(pair.Value);
			Quaternion restParent;
			Quaternion restParent2;
			if (!RelRotation(transform.parent, anchor, fkSet, true, out restParent) || !RelRotation(transform2.parent, anchor, fkSet, true, out restParent2))
			{
				continue;
			}
			// the source bone's own turn (FK rotation, measured on its parent's rest axes) seen in the mirror,
			// put on the partner's parent's rest axes
			Quaternion val = MirrorRot(restParent * transform.localRotation * Quaternion.Inverse(restParent), normal);
			Quaternion val2 = Quaternion.Inverse(restParent2) * val * restParent2;
			ChangeAmount changeAmount = ((ObjectInfo)pair.Value.boneInfo).changeAmount;
			if (changeAmount == null)
			{
				continue;
			}
			Vector3 val3 = CleanEuler(val2.eulerAngles);
			Vector3 rot = changeAmount.rot;
			if (val3 != rot)
			{
				EqualsInfo equalsInfo = new EqualsInfo();
				equalsInfo.dicKey = ((ObjectInfo)pair.Value.boneInfo).dicKey;
				equalsInfo.oldValue = rot;
				equalsInfo.newValue = val3;
				list.Add(equalsInfo);
				changeAmount.rot = val3;
			}
		}
		if (list.Count > 0)
		{
			NodeGesture.Push((ICommand)(object)new RotationEqualsCommand(list.ToArray()));
		}
		// the hand pattern of the other side follows too (shows while that FK hand is off)
		if (kind == LimbKind.Hand && chara.oiCharInfo != null && chara.oiCharInfo.handPtn != null && chara.oiCharInfo.handPtn.Length >= 2)
		{
			int src = ((side != 'L') ? 1 : 0);
			int dst = 1 - src;
			int ptn = chara.oiCharInfo.handPtn[src];
			if (chara.oiCharInfo.handPtn[dst] != ptn)
			{
				Try(delegate
				{
					chara.ChangeHandAnime(dst, ptn);
				});
				RefreshCharPanels();
			}
		}
		return true;
	}

	private static Transform T(BoneInfo b)
	{
		return b.guideObject.transformTarget;
	}

	// The nearest transform above both (the centre bone the two limbs hang from).
	private static Transform CommonAncestor(Transform a, Transform b)
	{
		HashSet<Transform> hashSet = new HashSet<Transform>();
		for (Transform val = (((Object)(object)b != (Object)null) ? b.parent : null); (Object)(object)val != (Object)null; val = val.parent)
		{
			hashSet.Add(val);
		}
		for (Transform val2 = (((Object)(object)a != (Object)null) ? a.parent : null); (Object)(object)val2 != (Object)null; val2 = val2.parent)
		{
			if (hashSet.Contains(val2))
			{
				return val2;
			}
		}
		return null;
	}

	// t's rotation in anchor's frame, from the local rotations between them. rest: FK bones count as rotation 0
	// (other bones as they are).
	private static bool RelRotation(Transform t, Transform anchor, HashSet<Transform> fkSet, bool rest, out Quaternion result)
	{
		result = Quaternion.identity;
		List<Transform> list = new List<Transform>();
		Transform val = t;
		while ((Object)(object)val != (Object)(object)anchor)
		{
			if ((Object)(object)val == (Object)null)
			{
				return false;
			}
			list.Add(val);
			val = val.parent;
		}
		for (int num = list.Count - 1; num >= 0; num--)
		{
			Transform val2 = list[num];
			Quaternion val3 = ((rest && fkSet.Contains(val2)) ? Quaternion.identity : val2.localRotation);
			result *= val3;
		}
		return true;
	}

	// The same turn seen in a mirror whose plane has this normal (unit length).
	private static Quaternion MirrorRot(Quaternion q, Vector3 n)
	{
		Vector3 val = new Vector3(q.x, q.y, q.z);
		Vector3 val2 = n * (2f * Vector3.Dot(val, n)) - val;
		return new Quaternion(val2.x, val2.y, val2.z, q.w);
	}

	private static Vector3 CleanEuler(Vector3 v)
	{
		v.x = Mathf.Repeat(v.x, 360f);
		v.y = Mathf.Repeat(v.y, 360f);
		v.z = Mathf.Repeat(v.z, 360f);
		return v;
	}
}
