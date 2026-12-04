using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using BoneInfo = Studio.OCIChar.BoneInfo;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using RotationEqualsCommand = Studio.GuideCommand.RotationEqualsCommand;

// HS1 fix build: how an FK drag turns the selected bones.
internal enum FkDragMode
{
	// around the box's own axis of each bone (the original MoveController drag)
	Local,
	// around the camera's left/right and up/down axes (ExtraMoveAxis right-drag)
	Free,
	// around the camera's view direction (ExtraMoveAxis Shift+right-drag)
	Roll
}

// hs1.3: something the rotate boxes can turn: an FK bone, or a node (a rotatable IK sphere, a whole character or
// item). name is used to find left/right partners for mirror rotate (null = no partner).
internal sealed class RotItem
{
	public BoneInfo bone;

	public GuideObject guide;

	public string name;

	internal static RotItem Of(BoneInfo bone)
	{
		RotItem rotItem = new RotItem();
		rotItem.bone = bone;
		Transform val = (((Object)(object)bone.guideObject != (Object)null) ? bone.guideObject.transformTarget : null);
		rotItem.name = (((Object)(object)val != (Object)null) ? ((Object)val).name : null);
		return rotItem;
	}

	internal static RotItem Of(GuideObject guide, string name)
	{
		RotItem rotItem = new RotItem();
		rotItem.guide = guide;
		rotItem.name = name;
		return rotItem;
	}
}

// HS1 fix build: one FK action (a drag, or a reset) on the selected bones. Every value is worked out from
// the pose at the start of the action, so nothing drifts, and the whole action, counter-rotated child bones
// included, becomes ONE undo step when it ends.
// hs1.3: also turns rotatable IK spheres and whole characters/items; mirror rotate (left/right partners turn
// the mirrored way across the character's centre); hs1.5: per-axis reverseDragAxes and mirrorOppositeAxes tables (Hs1Settings).
internal sealed class FkGesture
{
	private sealed class Child
	{
		public BoneInfo bone;

		public Transform t;

		public Quaternion start;

		// rotation from the rotated bone to this bone's parent (bones in between that are not FK-driven)
		public Quaternion m;

		public Quaternion mInv;

		public float weight;
	}

	private sealed class Entry
	{
		public BoneInfo bone;

		public ChangeAmount amount;

		public int key;

		public string name;

		public Transform t;

		public Quaternion start;

		public Quaternion parentWorld;

		// -1 when this bone turns the other way on the box's axis (reverseDragAxes)
		public float flip = 1f;

		// mirror rotate: this entry follows lead, mirrored
		public Entry lead;

		// axis boxes: -1 when the pair goes the opposite way on this axis (mirrorOppositeAxes)
		public float mirrorSign = 1f;

		// 2.0-b19: finger spread weight (-1 thumb side .. +1 little finger side; 1 = no spread)
		public float spread = 1f;

		// 2.0-b20: this lead's hand is spreading (its followers then turn the same way as their leads)
		public bool spreading;

		public readonly List<Child> children = new List<Child>();
	}

	private readonly List<Entry> entries = new List<Entry>();

	private readonly Dictionary<int, Vector3> oldValues = new Dictionary<int, Vector3>();

	private readonly Dictionary<int, ChangeAmount> touched = new Dictionary<int, ChangeAmount>();

	private ObjectCtrlInfo owner;

	private FkDragMode mode;

	private Vector3 axis;

	private float axisSign;

	private bool counter;

	private Vector2 sum;

	private Vector2 rollDir;

	private bool rollDirSet;

	private Vector3 camRight;

	private Vector3 camUp;

	private Vector3 camForward;

	private Transform mirrorRoot;

	private int axisIdx;

	// 2.0-b21: Counter opposite is on for this action
	private bool mirrorOn;

	internal bool Active { get; private set; }

	// True when this action mirrors at least one left/right pair.
	internal bool Mirrored { get; private set; }

	// axisIndex: 0 = X, 1 = Y, 2 = Z (only used by Local mode); sign is the box's direction.
	internal bool Begin(List<BoneInfo> bones, List<BoneInfo> allBones, ObjectCtrlInfo owner, FkDragMode mode, int axisIndex, float sign, bool counterRotate)
	{
		List<RotItem> list = new List<RotItem>();
		if (bones != null)
		{
			foreach (BoneInfo bone in bones)
			{
				if (bone != null)
				{
					list.Add(RotItem.Of(bone));
				}
			}
		}
		return Begin(list, allBones, owner, mode, axisIndex, sign, counterRotate, false, null);
	}

	// items: in selection order (the first of a left/right pair leads when mirror is on).
	// mirrorRoot: the character whose centre the mirror goes through (null = no mirror).
	internal bool Begin(List<RotItem> items, List<BoneInfo> allBones, ObjectCtrlInfo owner, FkDragMode mode, int axisIndex, float sign, bool counterRotate, bool mirror, Transform mirrorRoot)
	{
		Cancel();
		if (items == null || items.Count == 0)
		{
			return false;
		}
		this.owner = owner;
		this.mode = mode;
		axis = ((axisIndex == 0) ? Vector3.right : ((axisIndex == 1) ? Vector3.up : Vector3.forward));
		axisSign = sign;
		axisIdx = axisIndex;
		counter = counterRotate;
		sum = Vector2.zero;
		rollDirSet = false;
		this.mirrorRoot = (mirror ? mirrorRoot : null);
		mirrorOn = mirror;
		Camera main = Camera.main;
		Transform val = (((Object)(object)main != (Object)null) ? ((Component)main).transform : null);
		camRight = (((Object)(object)val != (Object)null) ? val.right : Vector3.right);
		camUp = (((Object)(object)val != (Object)null) ? val.up : Vector3.up);
		camForward = (((Object)(object)val != (Object)null) ? val.forward : Vector3.forward);
		DragDollBridge.Prepare(owner);
		Capture(items, allBones, axisIndex);
		if (mirror && (Object)(object)mirrorRoot != (Object)null)
		{
			Pair();
		}
		// 2.0-b19: finger spread (Counter opposite on, FK Y or Z box; 2.0-b20: FK X too)
		Spreading = false;
		if (mirror && mode == FkDragMode.Local && axisIndex >= 0 && axisIndex <= 2)
		{
			SetSpread();
		}
		Active = entries.Count > 0;
		return Active;
	}

	private void Capture(List<RotItem> items, List<BoneInfo> allBones, int axisIndex)
	{
		Dictionary<Transform, BoneInfo> dictionary = new Dictionary<Transform, BoneInfo>();
		if (allBones != null)
		{
			foreach (BoneInfo allBone in allBones)
			{
				Transform val = Target(allBone);
				if ((Object)(object)val != (Object)null && !dictionary.ContainsKey(val))
				{
					dictionary.Add(val, allBone);
				}
			}
		}
		HashSet<Transform> hashSet = new HashSet<Transform>();
		foreach (RotItem item in items)
		{
			Transform val2 = ItemTarget(item);
			if ((Object)(object)val2 != (Object)null)
			{
				hashSet.Add(val2);
			}
		}
		float num = Hs1Settings.FingerWeight();
		foreach (RotItem item2 in items)
		{
			Transform val3 = ItemTarget(item2);
			ChangeAmount changeAmount = ItemAmount(item2);
			if ((Object)(object)val3 == (Object)null || changeAmount == null)
			{
				continue;
			}
			Entry entry = new Entry();
			entry.bone = item2.bone;
			entry.amount = changeAmount;
			entry.key = ItemKey(item2);
			entry.name = item2.name;
			entry.t = val3;
			entry.start = Quaternion.Euler(changeAmount.rot);
			entry.parentWorld = (((Object)(object)val3.parent != (Object)null) ? val3.parent.rotation : Quaternion.identity);
			if (item2.bone != null && Hs1Settings.Reversed(item2.name, axisIndex))
			{
				entry.flip = -1f;
			}
			Remember(entry.key, changeAmount);
			if (counter && item2.bone != null)
			{
				bool flag = IsHand(val3);
				List<BoneInfo> list = new List<BoneInfo>();
				FindChildren(val3, dictionary, hashSet, list);
				Quaternion rotation = val3.rotation;
				foreach (BoneInfo item3 in list)
				{
					Transform val4 = Target(item3);
					float num2 = 1f;
					if (flag)
					{
						num2 = (IsThumb(val4) ? 0f : num);
					}
					if (!(num2 <= 0f))
					{
						Child child = new Child();
						child.bone = item3;
						child.t = val4;
						child.start = Quaternion.Euler(Amount(item3).rot);
						Quaternion val5 = (((Object)(object)val4.parent != (Object)null) ? val4.parent.rotation : rotation);
						child.m = Quaternion.Inverse(rotation) * val5;
						child.mInv = Quaternion.Inverse(child.m);
						child.weight = num2;
						entry.children.Add(child);
						Remember(((ObjectInfo)item3.boneInfo).dicKey, Amount(item3));
					}
				}
			}
			entries.Add(entry);
		}
	}

	// Mirror rotate: the later of a left/right pair follows the earlier one, mirrored. Followers are moved
	// behind their leads so the lead is always turned first.
	private void Pair()
	{
		Mirrored = false;
		List<Entry> list = new List<Entry>();
		List<Entry> list2 = new List<Entry>();
		HashSet<Entry> hashSet = new HashSet<Entry>();
		foreach (Entry entry in entries)
		{
			if (hashSet.Contains(entry))
			{
				continue;
			}
			string text = Hs1Settings.MirrorName(entry.name);
			if (text == null)
			{
				continue;
			}
			foreach (Entry entry2 in entries)
			{
				if (entry2 != entry && !hashSet.Contains(entry2) && entry2.name != null && entry2.name.Equals(text, StringComparison.OrdinalIgnoreCase))
				{
					entry2.lead = entry;
					entry2.mirrorSign = (Hs1Settings.MirrorOpposite(entry.name, entry2.name, axisIdx) ? (-1f) : 1f);
					hashSet.Add(entry);
					hashSet.Add(entry2);
					Mirrored = true;
					break;
				}
			}
		}
		foreach (Entry entry3 in entries)
		{
			if (entry3.lead == null)
			{
				list.Add(entry3);
			}
			else
			{
				list2.Add(entry3);
			}
		}
		entries.Clear();
		entries.AddRange(list);
		entries.AddRange(list2);
	}

	// 2.0-b19: finger spread. When every selected bone (not counting the other hand's partners) is a finger bone,
	// each hand's fingers get evenly spaced weights from -1 (thumb side) to +1 (little finger side) by finger:
	// 2 fingers +-1; 3: -1, 0, +1; 4: -1, -1/3, +1/3, +1; 5: -1, -1/2, 0, +1/2, +1 (the middle finger stays).
	// Several joints of one finger share its weight. The other hand's selected partners follow mirrored.
	internal bool Spreading { get; private set; }

	private void SetSpread()
	{
		Dictionary<string, List<Entry>> dictionary = new Dictionary<string, List<Entry>>();
		foreach (Entry entry in entries)
		{
			if (entry.lead != null)
			{
				continue;
			}
			if (entry.bone == null || FingerRank(entry.name) < 0)
			{
				return;
			}
			string key = Side(entry.name);
			List<Entry> value;
			if (!dictionary.TryGetValue(key, out value))
			{
				value = new List<Entry>();
				dictionary.Add(key, value);
			}
			value.Add(entry);
		}
		foreach (List<Entry> value2 in dictionary.Values)
		{
			List<int> list = new List<int>();
			foreach (Entry item in value2)
			{
				int num = FingerRank(item.name);
				if (!list.Contains(num))
				{
					list.Add(num);
				}
			}
			if (list.Count < 2)
			{
				continue;
			}
			list.Sort();
			foreach (Entry item2 in value2)
			{
				int num2 = list.IndexOf(FingerRank(item2.name));
				item2.spread = -1f + 2f * (float)num2 / (float)(list.Count - 1);
				item2.spreading = true;
				Spreading = true;
			}
		}
	}

	// thumb 0, index 1, middle 2, ring 3, little 4; -1 = not a finger
	private static int FingerRank(string name)
	{
		if (name == null)
		{
			return -1;
		}
		string text = name.ToLowerInvariant();
		if (text.Contains("thumb"))
		{
			return 0;
		}
		if (text.Contains("index"))
		{
			return 1;
		}
		if (text.Contains("middle"))
		{
			return 2;
		}
		if (text.Contains("ring"))
		{
			return 3;
		}
		if (text.Contains("little") || text.Contains("pinky"))
		{
			return 4;
		}
		return -1;
	}

	private static string Side(string name)
	{
		string text = name.ToLowerInvariant();
		if (text.EndsWith("_l"))
		{
			return "l";
		}
		if (text.EndsWith("_r"))
		{
			return "r";
		}
		return "";
	}

	// The nearest FK-driven bones below t. FK bones whose group is switched off are looked through, because
	// the animation (or IK) moves them together with t. Selected bones are skipped: they are turned themselves.
	private static void FindChildren(Transform t, Dictionary<Transform, BoneInfo> fk, HashSet<Transform> selected, List<BoneInfo> result)
	{
		for (int i = 0; i < t.childCount; i++)
		{
			Transform child = t.GetChild(i);
			if (fk.TryGetValue(child, out var value))
			{
				if (selected.Contains(child))
				{
					continue;
				}
				if (value.active)
				{
					result.Add(value);
					continue;
				}
			}
			FindChildren(child, fk, selected, result);
		}
	}

	private void Remember(int key, ChangeAmount amount)
	{
		if (!oldValues.ContainsKey(key))
		{
			oldValues.Add(key, amount.rot);
			touched.Add(key, amount);
		}
	}

	// mouseDelta: this frame's mouse movement (Mouse X / Mouse Y); degPerUnit: MoveController's speed setting.
	internal void Update(Vector2 mouseDelta, float degPerUnit)
	{
		if (!Active)
		{
			return;
		}
		DragDollBridge.Prepare(owner);
		sum += mouseDelta;
		Quaternion val = Quaternion.identity;
		float num = 0f;
		if (mode == FkDragMode.Local)
		{
			num = axisSign * sum.x * degPerUnit;
		}
		else if (mode == FkDragMode.Free)
		{
			val = Quaternion.AngleAxis(sum.y * degPerUnit, camRight) * Quaternion.AngleAxis((0f - sum.x) * degPerUnit, camUp);
		}
		else
		{
			if (!rollDirSet)
			{
				if (sum.magnitude < 0.05f)
				{
					return;
				}
				rollDir = sum.normalized;
				rollDirSet = true;
			}
			val = Quaternion.AngleAxis(Vector2.Dot(sum, rollDir) * degPerUnit, camForward);
		}
		foreach (Entry entry in entries)
		{
			Quaternion q;
			if (entry.lead != null && mode == FkDragMode.Local)
			{
				// hs1.5: the follower gets the lead's drag (the same way, or the other way on mirror-opposite axes),
				// turned through its own reverse setting
				// 2.0-b20: while spreading, the other hand's fingers skip the Counter opposite table (it lists every
				// finger as turning the other way) and follow the reverse table only, so both hands spread alike
				// 2.0-b21: on X the Counter opposite table applies again (user: the hands differed on X)
				q = entry.start * Quaternion.AngleAxis(num * entry.lead.spread * ((entry.lead.spreading && axisIdx != 0) ? 1f : entry.mirrorSign) * entry.flip * ExtraSign(entry, entry.lead), axis);
			}
			else if (entry.lead != null)
			{
				q = MirrorFrom(entry.lead, entry);
			}
			else if (mode == FkDragMode.Local)
			{
				q = entry.start * Quaternion.AngleAxis(num * entry.spread * entry.flip * ExtraSign(entry, entry), axis);
			}
			else
			{
				q = Quaternion.Inverse(entry.parentWorld) * val * entry.parentWorld * entry.start;
			}
			Apply(entry, q);
		}
	}

	// 2.0-b21 (user): with Counter opposite on, thumbs turn the other way on X; while spreading, the Z box turns
	// the other way. spreadSource = the entry whose hand decides whether it is spreading (the lead for followers).
	private float ExtraSign(Entry e, Entry spreadSource)
	{
		float num = 1f;
		if (mirrorOn && axisIdx == 0 && e.bone != null && e.name != null && e.name.ToLowerInvariant().Contains("thumb"))
		{
			num = 0f - num;
		}
		if (axisIdx == 2 && spreadSource != null && spreadSource.spreading)
		{
			num = 0f - num;
		}
		return num;
	}

	// The follower's new rotation: the lead's turn this action (in world space), mirrored across the
	// character's centre plane, applied to the follower's start pose.
	private Quaternion MirrorFrom(Entry lead, Entry e)
	{
		Quaternion val = Quaternion.Euler(lead.amount.rot);
		Quaternion val2 = lead.parentWorld * val * Quaternion.Inverse(lead.start) * Quaternion.Inverse(lead.parentWorld);
		Quaternion rotation = mirrorRoot.rotation;
		Quaternion val3 = Quaternion.Inverse(rotation) * val2 * rotation;
		val3 = new Quaternion(val3.x, 0f - val3.y, 0f - val3.z, val3.w);
		Quaternion val4 = rotation * val3 * Quaternion.Inverse(rotation);
		return Quaternion.Inverse(e.parentWorld) * val4 * e.parentWorld * e.start;
	}

	// Reset: axisIndex -1 = all three axes, otherwise only that axis is set to 0.
	internal void Reset(int axisIndex)
	{
		if (!Active)
		{
			return;
		}
		foreach (Entry entry in entries)
		{
			Vector3 val = oldValues[entry.key];
			Vector3 euler = ((axisIndex < 0) ? Vector3.zero : val);
			switch (axisIndex)
			{
			case 0:
				euler.x = 0f;
				break;
			case 1:
				euler.y = 0f;
				break;
			case 2:
				euler.z = 0f;
				break;
			}
			Apply(entry, Quaternion.Euler(euler), euler);
		}
	}

	private void Apply(Entry e, Quaternion q, Vector3? exactEuler = null)
	{
		if (Hs1Settings.HingeLock && !exactEuler.HasValue && e.bone != null)
		{
			q = Hinge.Constrain(e.t, q);
		}
		e.amount.rot = exactEuler ?? Clean(q.eulerAngles);
		if (e.children.Count == 0)
		{
			return;
		}
		Quaternion val = Quaternion.Inverse(Quaternion.Euler(e.amount.rot)) * e.start;
		foreach (Child child in e.children)
		{
			Quaternion val2 = ((child.weight >= 1f) ? val : Quaternion.Slerp(Quaternion.identity, val, child.weight));
			Quaternion val3 = child.mInv * val2 * child.m * child.start;
			if (Hs1Settings.HingeLock)
			{
				val3 = Hinge.Constrain(child.t, val3);
			}
			Amount(child.bone).rot = Clean(val3.eulerAngles);
		}
	}

	// Ends the action and adds one undo step with every bone that changed.
	internal int End()
	{
		ICommand command = Finish();
		NodeGesture.Push(command);
		return (command != null) ? 1 : 0;
	}

	// Ends the action and returns its undo step (null when nothing changed) without adding it.
	internal ICommand Finish()
	{
		if (!Active)
		{
			return null;
		}
		Active = false;
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (KeyValuePair<int, ChangeAmount> item in touched)
		{
			Vector3 val = oldValues[item.Key];
			Vector3 rot = item.Value.rot;
			if (val != rot)
			{
				EqualsInfo equalsInfo = new EqualsInfo();
				equalsInfo.dicKey = item.Key;
				equalsInfo.oldValue = val;
				equalsInfo.newValue = rot;
				list.Add(equalsInfo);
			}
		}
		Clear();
		if (list.Count == 0)
		{
			return null;
		}
		return (ICommand)(object)new RotationEqualsCommand(list.ToArray());
	}

	internal void Cancel()
	{
		Active = false;
		Clear();
	}

	private void Clear()
	{
		entries.Clear();
		oldValues.Clear();
		touched.Clear();
		owner = null;
		mirrorRoot = null;
		Mirrored = false;
		Spreading = false;
		mirrorOn = false;
	}

	private static Transform Target(BoneInfo b)
	{
		if (b == null || (Object)(object)b.guideObject == (Object)null)
		{
			return null;
		}
		return b.guideObject.transformTarget;
	}

	private static Transform ItemTarget(RotItem item)
	{
		if (item.bone != null)
		{
			return Target(item.bone);
		}
		return ((Object)(object)item.guide != (Object)null) ? item.guide.transformTarget : null;
	}

	private static ChangeAmount ItemAmount(RotItem item)
	{
		if (item.bone != null)
		{
			return (item.bone.boneInfo != null) ? Amount(item.bone) : null;
		}
		return ((Object)(object)item.guide != (Object)null) ? item.guide.changeAmount : null;
	}

	private static int ItemKey(RotItem item)
	{
		if (item.bone != null)
		{
			return ((ObjectInfo)item.bone.boneInfo).dicKey;
		}
		return item.guide.dicKey;
	}

	private static ChangeAmount Amount(BoneInfo b)
	{
		return ((ObjectInfo)b.boneInfo).changeAmount;
	}

	private static Vector3 Clean(Vector3 v)
	{
		v.x = Mathf.Repeat(v.x, 360f);
		v.y = Mathf.Repeat(v.y, 360f);
		v.z = Mathf.Repeat(v.z, 360f);
		return v;
	}

	private static bool IsHand(Transform t)
	{
		string text = ((Object)t).name.ToLowerInvariant();
		return text.EndsWith("_j_hand_r") || text.EndsWith("_j_hand_l");
	}

	private static bool IsThumb(Transform t)
	{
		return (Object)(object)t != (Object)null && ((Object)t).name.ToLowerInvariant().Contains("thumb");
	}
}
