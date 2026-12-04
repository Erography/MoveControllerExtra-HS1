using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using BoneInfo = Studio.OCIChar.BoneInfo;

// Keeps track of which FK bones MoveController works on.
// hs1.4: the selection is a list of runs. Each run is a range of neighbouring bones (in the character's bone
// list) around its anchor bone: the bone that was Shift+clicked (or the bone the game has selected).
// Scroll / Shift+scroll / Alt+scroll over the window act on every run, so each Shift+clicked bone keeps its own
// chain. The first run's anchor is the bone the game has selected.
internal class FkManagerService
{
	private sealed class Run
	{
		public int s;

		public int e;

		// the bone the run grows from (Shift+scroll) and moves with (scroll)
		public int a;

		public Run(int i)
		{
			s = i;
			e = i;
			a = i;
		}

		public bool Has(int i)
		{
			return i >= s && i <= e;
		}
	}

	// the bone the game has selected
	private int activeBoneIndex = 0;

	private List<BoneInfo> bones = null;

	// in the order they were added (the first selected bone leads in mirror rotate)
	private readonly List<Run> runs = new List<Run>();

	private readonly HashSet<GuideObject> highlighted = new HashSet<GuideObject>();

	public BoneInfo ActiveBone { get; set; } = null;

	// The character (or FK item) the bones belong to.
	public ObjectCtrlInfo Owner { get; private set; }

	public List<BoneInfo> AllBones => bones;

	private int Last => (bones == null) ? (-1) : (bones.Count - 1);

	private bool InSet(int i)
	{
		foreach (Run run in runs)
		{
			if (run.Has(i))
			{
				return true;
			}
		}
		return false;
	}

	private static bool GameSelected(GuideObject g)
	{
		if (!Singleton<GuideObjectManager>.IsInstance())
		{
			return false;
		}
		GuideObject[] selectObjects = Singleton<GuideObjectManager>.Instance.selectObjects;
		if (selectObjects == null)
		{
			return false;
		}
		for (int i = 0; i < selectObjects.Length; i++)
		{
			if ((Object)(object)selectObjects[i] == (Object)(object)g)
			{
				return true;
			}
		}
		return false;
	}

	// Shows the selected bones as active FK nodes (the same highlight MoveController always used).
	private void RefreshHighlight()
	{
		HashSet<GuideObject> hashSet = new HashSet<GuideObject>();
		if (bones != null)
		{
			for (int i = 0; i < bones.Count; i++)
			{
				if (InSet(i) && bones[i] != null && (Object)(object)bones[i].guideObject != (Object)null)
				{
					hashSet.Add(bones[i].guideObject);
				}
			}
		}
		foreach (GuideObject item in highlighted)
		{
			if ((Object)(object)item != (Object)null && !hashSet.Contains(item) && !GameSelected(item))
			{
				item.isActive = false;
			}
		}
		highlighted.Clear();
		foreach (GuideObject item2 in hashSet)
		{
			if (!item2.isActive)
			{
				item2.isActive = true;
			}
			highlighted.Add(item2);
		}
	}

	internal void reset()
	{
		runs.Clear();
		foreach (GuideObject item in highlighted)
		{
			if ((Object)(object)item != (Object)null && !GameSelected(item))
			{
				item.isActive = false;
			}
		}
		highlighted.Clear();
		if (bones != null)
		{
			foreach (BoneInfo bone in bones)
			{
				if (bone != null && (Object)(object)bone.guideObject != (Object)null && bone.guideObject.isActive && !GameSelected(bone.guideObject))
				{
					bone.guideObject.isActive = false;
				}
			}
		}
	}

	public void reset(BoneInfo activeBone)
	{
		reset();
		if (!activeBone.guideObject.isActive)
		{
			activeBone.guideObject.isActive = true;
		}
		highlighted.Add(activeBone.guideObject);
	}

	// Makes bone i the game's selected bone without touching the selection.
	private void Select(int i)
	{
		if (bones == null || i < 0 || i > Last || bones[i] == null)
		{
			return;
		}
		activeBoneIndex = i;
		ActiveBone = bones[i];
		if ((Object)(object)Singleton<GuideObjectManager>.Instance.selectObject != (Object)(object)bones[i].guideObject)
		{
			Singleton<GuideObjectManager>.Instance.selectObject = bones[i].guideObject;
		}
	}

	// hs1.5: makes these bones of owner the selection (one run each, in this order); the first becomes the
	// game's selected bone. Used by Select / Add Opposite and Paste Selection.
	internal bool SelectGuides(ObjectCtrlInfo owner, List<GuideObject> guides)
	{
		if (owner == null || (Object)(object)owner.guideObject == (Object)null || guides == null || guides.Count == 0)
		{
			return false;
		}
		ObjectCtrlInfo owner2;
		List<BoneInfo> bonesIfExist = getBonesIfExist(owner.guideObject, out owner2);
		if (bonesIfExist == null)
		{
			return false;
		}
		List<int> list = new List<int>();
		foreach (GuideObject guide in guides)
		{
			for (int i = 0; i < bonesIfExist.Count; i++)
			{
				if (bonesIfExist[i] != null && (Object)(object)bonesIfExist[i].guideObject == (Object)(object)guide && !list.Contains(i))
				{
					list.Add(i);
					break;
				}
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		reset();
		bones = bonesIfExist;
		Owner = owner2;
		foreach (int item in list)
		{
			runs.Add(new Run(item));
		}
		Select(list[0]);
		RefreshHighlight();
		return true;
	}

	// Only the game's selected bone stays selected.
	internal void SelectOnly()
	{
		if (bones == null || ActiveBone == null)
		{
			return;
		}
		if (runs.Count != 1 || runs[0].s != activeBoneIndex || runs[0].e != activeBoneIndex)
		{
			runs.Clear();
			runs.Add(new Run(activeBoneIndex));
			RefreshHighlight();
		}
	}

	// A plain click on a node: the Shift+click extras are dropped (the game then selects the clicked node).
	internal void ClearExtras()
	{
		SelectOnly();
	}

	private int IndexOf(GuideObject guide)
	{
		if (bones == null || (Object)(object)guide == (Object)null)
		{
			return -1;
		}
		for (int i = 0; i < bones.Count; i++)
		{
			if (bones[i] != null && (Object)(object)bones[i].guideObject == (Object)(object)guide)
			{
				return i;
			}
		}
		return -1;
	}

	// Takes bone i out of every run (a run is cut in two when i is in its middle).
	private void Cut(int i)
	{
		for (int num = runs.Count - 1; num >= 0; num--)
		{
			Run run = runs[num];
			if (!run.Has(i))
			{
				continue;
			}
			if (run.s == run.e)
			{
				runs.RemoveAt(num);
			}
			else if (i == run.s)
			{
				run.s++;
				if (run.a < run.s)
				{
					run.a = run.s;
				}
			}
			else if (i == run.e)
			{
				run.e--;
				if (run.a > run.e)
				{
					run.a = run.e;
				}
			}
			else
			{
				Run run2 = new Run(i + 1);
				run2.e = run.e;
				run.e = i - 1;
				if (run.a > i)
				{
					run2.a = run.a;
					run.a = run.e;
				}
				runs.Insert(num + 1, run2);
			}
		}
	}

	// Shift+click: true when the node is an FK bone of the character being worked on and was added/removed.
	internal bool ToggleBone(GuideObject guide)
	{
		if (bones == null || ActiveBone == null)
		{
			return false;
		}
		int num = IndexOf(guide);
		if (num < 0)
		{
			return false;
		}
		if (InSet(num))
		{
			return RemoveFromSet(guide);
		}
		runs.Add(new Run(num));
		RefreshHighlight();
		return true;
	}

	// Is this node one of the selected bones?
	internal bool InSetGuide(GuideObject guide)
	{
		int num = IndexOf(guide);
		return num >= 0 && ActiveBone != null && InSet(num);
	}

	// The selected bones: the game's selected bone first, then each run (its anchor first, then the rest of
	// the run), in the order the runs were added.
	private List<int> SetOrder()
	{
		List<int> list = new List<int>();
		if (bones == null)
		{
			return list;
		}
		if (InSet(activeBoneIndex))
		{
			list.Add(activeBoneIndex);
		}
		foreach (Run run in runs)
		{
			if (!list.Contains(run.a))
			{
				list.Add(run.a);
			}
			for (int i = run.s; i <= run.e; i++)
			{
				if (!list.Contains(i))
				{
					list.Add(i);
				}
			}
		}
		return list;
	}

	// Makes another bone of the selection the game's selected bone; the selection stays the same.
	internal bool SwitchActive(GuideObject guide)
	{
		int num = IndexOf(guide);
		if (num < 0 || ActiveBone == null || !InSet(num))
		{
			return false;
		}
		if (num != activeBoneIndex)
		{
			Select(num);
			RefreshHighlight();
		}
		return true;
	}

	// Takes a bone out of the selection. When it is the game's selected bone, the anchor of the first run left
	// becomes the game's selected bone. The last bone stays selected.
	internal bool RemoveFromSet(GuideObject guide)
	{
		int num = IndexOf(guide);
		if (num < 0 || ActiveBone == null || !InSet(num))
		{
			return false;
		}
		if (SelectedCount() <= 1)
		{
			return false;
		}
		Cut(num);
		if (num == activeBoneIndex && runs.Count > 0)
		{
			Select(runs[0].a);
		}
		RefreshHighlight();
		return true;
	}

	// The selected bones in selection order (see SetOrder).
	internal List<BoneInfo> getOrderedBoneInfos()
	{
		List<BoneInfo> list = new List<BoneInfo>();
		foreach (int item in SetOrder())
		{
			if (bones[item] != null && bones[item].boneInfo != null)
			{
				list.Add(bones[item]);
			}
		}
		return list;
	}

	// The run the game's selected bone is in (null if none).
	private Run ActiveRun()
	{
		foreach (Run run in runs)
		{
			if (run.Has(activeBoneIndex))
			{
				return run;
			}
		}
		return null;
	}

	// Moves every run one bone up (+1) or down (-1), keeping its length. A run at the end of the list stays.
	// The game's selected bone moves with its run.
	private void Slide(int d)
	{
		if (bones == null || runs.Count == 0)
		{
			return;
		}
		Run run = ActiveRun();
		int num = activeBoneIndex;
		foreach (Run run2 in runs)
		{
			if (run2.s + d >= 0 && run2.e + d <= Last)
			{
				run2.s += d;
				run2.e += d;
				run2.a += d;
				if (run2 == run)
				{
					num += d;
				}
			}
		}
		Select(num);
		RefreshHighlight();
	}

	// Alt+scroll: every run becomes its anchor bone only, then moves one bone up or down.
	private void Step(int d)
	{
		if (bones == null || runs.Count == 0)
		{
			return;
		}
		Run run = ActiveRun();
		foreach (Run run2 in runs)
		{
			run2.s = run2.a;
			run2.e = run2.a;
		}
		int num = ((run != null) ? run.a : activeBoneIndex);
		foreach (Run run3 in runs)
		{
			if (run3.a + d >= 0 && run3.a + d <= Last)
			{
				bool flag = run3 == run;
				run3.a += d;
				run3.s = run3.a;
				run3.e = run3.a;
				if (flag)
				{
					num = run3.a;
				}
			}
		}
		Select(num);
		RefreshHighlight();
	}

	// Shift+scroll up on one run (the original MoveController rule): shrink from below the anchor if the run
	// reaches below it, otherwise grow upwards.
	private void Grow(int d)
	{
		if (bones == null)
		{
			return;
		}
		foreach (Run run in runs)
		{
			if (d > 0)
			{
				if (run.s < run.a)
				{
					run.s++;
				}
				else if (run.e < Last)
				{
					run.e++;
				}
			}
			else if (run.e > run.a)
			{
				run.e--;
			}
			else if (run.s > 0)
			{
				run.s--;
			}
		}
		RefreshHighlight();
	}

	public void up()
	{
		Step(1);
	}

	public void down()
	{
		Step(-1);
	}

	public void multiUp()
	{
		Grow(1);
	}

	public void multiDown()
	{
		Grow(-1);
	}

	public void slideUp()
	{
		Slide(1);
	}

	public void slideDown()
	{
		Slide(-1);
	}

	// The bones the FK boxes act on, in the character's bone order.
	internal List<BoneInfo> getActiveBoneInfos()
	{
		List<BoneInfo> list = new List<BoneInfo>();
		if (bones == null || bones.Count == 0)
		{
			return list;
		}
		for (int i = 0; i < bones.Count; i++)
		{
			if (InSet(i) && bones[i] != null && bones[i].boneInfo != null)
			{
				list.Add(bones[i]);
			}
		}
		return list;
	}

	internal int SelectedCount()
	{
		if (bones == null || ActiveBone == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < bones.Count; i++)
		{
			if (InSet(i))
			{
				num++;
			}
		}
		return num;
	}

	internal static List<BoneInfo> getBonesIfExist(GuideObject guide, out ObjectCtrlInfo owner)
	{
		owner = null;
		List<BoneInfo> result = null;
		Singleton<global::Studio.Studio>.Instance.dicObjectCtrl.TryGetValue(guide.dicKey, out var value);
		if (value != null)
		{
			OCIItem val = value as OCIItem;
			if (val != null)
			{
				if (val.isFK && (Object)(object)val.itemFKCtrl != (Object)null && ((Behaviour)val.itemFKCtrl).enabled)
				{
					result = val.listBones;
					owner = value;
				}
			}
			else
			{
				OCIChar val2 = value as OCIChar;
				if (val2 != null && (Object)(object)val2.fkCtrl != (Object)null && ((Behaviour)val2.fkCtrl).enabled)
				{
					result = ChainOrder(val2.listBones);
					owner = value;
				}
			}
		}
		return result;
	}

	// hs1.6: the game lists the right arm, the left arm, then all right fingers and all left fingers, so scrolling
	// went from the right wrist to the left shoulder and from the left wrist to the right thumb. MoveController
	// uses a copy in which each hand's fingers come right after that hand's wrist. Cached per character list, so
	// the same copy comes back every frame (the selection code compares lists by reference).
	private static readonly Dictionary<List<BoneInfo>, KeyValuePair<int, List<BoneInfo>>> chainCache = new Dictionary<List<BoneInfo>, KeyValuePair<int, List<BoneInfo>>>();

	private static List<BoneInfo> ChainOrder(List<BoneInfo> source)
	{
		if (source == null)
		{
			return null;
		}
		KeyValuePair<int, List<BoneInfo>> value;
		if (chainCache.TryGetValue(source, out value) && value.Key == source.Count)
		{
			return value.Value;
		}
		if (chainCache.Count > 64)
		{
			chainCache.Clear();
		}
		List<BoneInfo> list = new List<BoneInfo>();
		List<BoneInfo> list2 = new List<BoneInfo>();
		List<BoneInfo> list3 = new List<BoneInfo>();
		foreach (BoneInfo item in source)
		{
			string text = Short(item);
			if (IsFinger(text, "_r"))
			{
				list2.Add(item);
			}
			else if (IsFinger(text, "_l"))
			{
				list3.Add(item);
			}
		}
		bool flag = false;
		bool flag2 = false;
		foreach (BoneInfo item2 in source)
		{
			string text2 = Short(item2);
			if (IsFinger(text2, "_r") || IsFinger(text2, "_l"))
			{
				continue;
			}
			list.Add(item2);
			if (text2 == "hand_r")
			{
				list.AddRange(list2);
				flag = true;
			}
			else if (text2 == "hand_l")
			{
				list.AddRange(list3);
				flag2 = true;
			}
		}
		if (!flag || !flag2 || list.Count != source.Count)
		{
			list = source;
		}
		chainCache[source] = new KeyValuePair<int, List<BoneInfo>>(source.Count, list);
		return list;
	}

	// bone name without cf_J_ / cm_J_, lower case
	private static string Short(BoneInfo b)
	{
		if (b == null || (Object)(object)b.guideObject == (Object)null || (Object)(object)b.guideObject.transformTarget == (Object)null)
		{
			return "";
		}
		string text = ((Object)b.guideObject.transformTarget).name.ToLowerInvariant();
		return (text.StartsWith("cf_j_") || text.StartsWith("cm_j_")) ? text.Substring(5) : text;
	}

	private static bool IsFinger(string s, string side)
	{
		return s.StartsWith("hand_") && s.EndsWith(side) && (s.Contains("thumb") || s.Contains("index") || s.Contains("middle") || s.Contains("ring") || s.Contains("little"));
	}

	// Is this guide one of the FK bones of the current character/item (or of any FK owner up its chain)?
	internal bool IsFkGuide(GuideObject g)
	{
		if ((Object)(object)g == (Object)null)
		{
			return false;
		}
		GuideObject val = g;
		while ((Object)(object)val != (Object)null)
		{
			List<BoneInfo> bonesIfExist = getBonesIfExist(val, out var _);
			if (bonesIfExist != null)
			{
				foreach (BoneInfo item in bonesIfExist)
				{
					if (item != null && (Object)(object)item.guideObject == (Object)(object)g)
					{
						return true;
					}
				}
			}
			val = val.parentGuide;
		}
		return false;
	}

	internal bool checkIfFkNodeSelected()
	{
		GuideObject val = Singleton<GuideObjectManager>.Instance.selectObject;
		if (ActiveBone != null && (Object)(object)val == (Object)(object)ActiveBone.guideObject)
		{
			return true;
		}
		if ((Object)(object)val != (Object)null)
		{
			GuideObject val2 = val;
			while (true)
			{
				ObjectCtrlInfo owner;
				List<BoneInfo> bonesIfExist = getBonesIfExist(val2, out owner);
				if (bonesIfExist != null)
				{
					for (int i = 0; i < bonesIfExist.Count; i++)
					{
						BoneInfo val3 = bonesIfExist[i];
						if (val3 != null && (Object)(object)val3.guideObject == (Object)(object)val)
						{
							if (ActiveBone != val3 || bones != bonesIfExist)
							{
								reset();
								bones = bonesIfExist;
								Owner = owner;
								reset(val3);
							}
							activeBoneIndex = i;
							ActiveBone = val3;
							if (runs.Count == 0)
							{
								runs.Add(new Run(i));
							}
							return true;
						}
					}
				}
				if ((Object)(object)val2.parentGuide == (Object)null)
				{
					break;
				}
				val2 = val2.parentGuide;
			}
		}
		if (ActiveBone != null || highlighted.Count != 0)
		{
			reset();
		}
		ActiveBone = null;
		return false;
	}
}
