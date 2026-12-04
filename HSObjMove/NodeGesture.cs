using System;
using System.Collections.Generic;
using Studio;
using UnityEngine;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using MoveEqualsCommand = Studio.GuideCommand.MoveEqualsCommand;

// HS1 fix build: one move action on the bottom row: IK nodes (their stored position, the game's own value)
// or item parts (moved through HSPE). Values are worked out from the start of the action and the whole
// action is one undo step.
internal sealed class NodeGesture
{
	internal sealed class Target
	{
		// IK node: its guide (position stored in guide.changeAmount.pos, in its parent's space).
		public GuideObject ik;

		// Item part: the part and HSPE's bones editor of its item.
		public Transform part;

		public object editor;

		// hs1.3, IK nodes: the name used to find the left/right partner (mirror move), and the character.
		public string name;

		public Transform root;

		internal Transform T => ((Object)(object)ik != (Object)null) ? ik.transformTarget : part;
	}

	private sealed class State
	{
		public Target target;

		public Vector3 start;

		public bool startSet;

		public Quaternion parentRot;

		public float parentScale;

		public Quaternion localRot;

		// mirror move: this node follows lead, mirrored across the character's centre
		public State lead;

		// this action's move in world space (set for leads)
		public Vector3 world;
	}

	private readonly List<State> states = new List<State>();

	// 0/1/2 = along X/Y/Z, -1 = the camera's ground plane (X and Z), -2 = the screen plane
	private int axis;

	private Vector2 sum;

	private Vector3 camRight;

	private Vector3 camUp;

	private Vector3 camFlatForward;

	internal bool Active { get; private set; }

	// True when this action mirrors at least one left/right pair.
	internal bool Mirrored { get; private set; }

	internal bool Begin(List<Target> targets, int axis)
	{
		return Begin(targets, axis, false);
	}

	// targets: in selection order (the first of a left/right pair leads when mirror is on).
	internal bool Begin(List<Target> targets, int axis, bool mirror)
	{
		Cancel();
		if (targets == null || targets.Count == 0)
		{
			return false;
		}
		this.axis = axis;
		sum = Vector2.zero;
		Camera main = Camera.main;
		Transform val = (((Object)(object)main != (Object)null) ? ((Component)main).transform : null);
		camRight = (((Object)(object)val != (Object)null) ? val.right : Vector3.right);
		camUp = (((Object)(object)val != (Object)null) ? val.up : Vector3.up);
		Vector3 val2 = (((Object)(object)val != (Object)null) ? val.forward : Vector3.forward);
		val2.y = 0f;
		camFlatForward = ((val2.sqrMagnitude > 1E-06f) ? val2.normalized : Vector3.forward);
		Vector3 val3 = camRight;
		val3.y = 0f;
		if (val3.sqrMagnitude > 1E-06f)
		{
			camRight = ((axis == -1) ? val3.normalized : camRight);
		}
		foreach (Target target in targets)
		{
			Transform t = target.T;
			if ((Object)(object)t == (Object)null)
			{
				continue;
			}
			State state = new State();
			state.target = target;
			if ((Object)(object)target.ik != (Object)null)
			{
				state.start = target.ik.changeAmount.pos;
				state.startSet = true;
			}
			else
			{
				state.startSet = HspeBridge.HasPosition(target.editor, t, out state.start);
				if (!state.startSet)
				{
					state.start = t.localPosition;
				}
			}
			Transform parent = t.parent;
			state.parentRot = (((Object)(object)parent != (Object)null) ? parent.rotation : Quaternion.identity);
			float num = (((Object)(object)parent != (Object)null) ? Mathf.Abs(parent.lossyScale.x) : 1f);
			state.parentScale = ((num > 1E-05f) ? num : 1f);
			state.localRot = t.localRotation;
			states.Add(state);
		}
		Mirrored = false;
		if (mirror)
		{
			Pair();
		}
		Active = states.Count > 0;
		return Active;
	}

	// The later of a left/right pair (same character) follows the earlier one; followers go last.
	private void Pair()
	{
		List<State> list = new List<State>();
		List<State> list2 = new List<State>();
		HashSet<State> hashSet = new HashSet<State>();
		foreach (State state in states)
		{
			if (hashSet.Contains(state) || (Object)(object)state.target.ik == (Object)null || (Object)(object)state.target.root == (Object)null)
			{
				continue;
			}
			string text = Hs1Settings.MirrorName(state.target.name);
			if (text == null)
			{
				continue;
			}
			foreach (State state2 in states)
			{
				if (state2 != state && !hashSet.Contains(state2) && (Object)(object)state2.target.ik != (Object)null && (Object)(object)state2.target.root == (Object)(object)state.target.root && state2.target.name != null && state2.target.name.Equals(text, StringComparison.OrdinalIgnoreCase))
				{
					state2.lead = state;
					hashSet.Add(state);
					hashSet.Add(state2);
					Mirrored = true;
					break;
				}
			}
		}
		foreach (State state3 in states)
		{
			if (state3.lead == null)
			{
				list.Add(state3);
			}
			else
			{
				list2.Add(state3);
			}
		}
		states.Clear();
		states.AddRange(list);
		states.AddRange(list2);
	}

	// delta: this frame's mouse movement, already multiplied by the Ctrl/Shift speed; speed: world units per unit
	// for item parts; ikSpeed: the same for IK nodes.
	internal void Update(Vector2 delta, float speed, float ikSpeed)
	{
		if (!Active)
		{
			return;
		}
		sum += delta;
		foreach (State state in states)
		{
			if (state.lead != null)
			{
				Vector3 val5 = state.lead.world;
				Quaternion rotation = state.target.root.rotation;
				Vector3 val6 = Quaternion.Inverse(rotation) * val5;
				val6 = Vector3.Scale(val6, Hs1Settings.MirrorIkFlip);
				val5 = rotation * val6;
				Write(state.target, state.start + Quaternion.Inverse(state.parentRot) * val5 / state.parentScale);
				continue;
			}
			float num = (((Object)(object)state.target.ik != (Object)null) ? ikSpeed : speed);
			Vector3 val;
			if (axis >= 0)
			{
				Vector3 val2 = ((axis == 0) ? Vector3.right : ((axis == 1) ? Vector3.up : Vector3.forward));
				Vector3 val3 = (((Object)(object)state.target.ik != (Object)null) ? val2 : (state.localRot * val2));
				val = val3 * (sum.x * num / state.parentScale);
			}
			else
			{
				Vector3 val4 = ((axis == -1) ? (camRight * sum.x + camFlatForward * sum.y) : (camRight * sum.x + camUp * sum.y));
				val = Quaternion.Inverse(state.parentRot) * val4 * (num / state.parentScale);
			}
			state.world = state.parentRot * val * state.parentScale;
			Write(state.target, state.start + val);
		}
	}

	private static void Write(Target target, Vector3 local)
	{
		if ((Object)(object)target.ik != (Object)null)
		{
			target.ik.changeAmount.pos = local;
		}
		else
		{
			HspeBridge.SetPosition(target.editor, target.part, local);
		}
	}

	// Item parts only: puts an axis (0/1/2), the ground plane axes (-1 = X and Z) or all axes (-3) back to
	// where the part was before it was moved.
	internal void Reset(int which)
	{
		if (!Active)
		{
			return;
		}
		foreach (State state in states)
		{
			if (!((Object)(object)state.target.ik != (Object)null) && state.startSet)
			{
				Vector3 val = HspeBridge.Original(state.target.editor, state.target.part);
				Vector3 start = state.start;
				if (which == 0 || which == -1 || which == -3)
				{
					start.x = val.x;
				}
				if (which == 1 || which == -3)
				{
					start.y = val.y;
				}
				if (which == 2 || which == -1 || which == -3)
				{
					start.z = val.z;
				}
				if ((start - val).sqrMagnitude < 1E-10f)
				{
					HspeBridge.ClearPosition(state.target.editor, state.target.part);
				}
				else
				{
					HspeBridge.SetPosition(state.target.editor, state.target.part, start);
				}
			}
		}
	}

	// Ends the action; returns its undo step (or null when nothing changed). The caller pushes it.
	internal ICommand Finish()
	{
		if (!Active)
		{
			return null;
		}
		Active = false;
		List<EqualsInfo> list = new List<EqualsInfo>();
		List<HspeMoveCommand.Entry> list2 = new List<HspeMoveCommand.Entry>();
		foreach (State state in states)
		{
			Target target = state.target;
			if ((Object)(object)target.ik != (Object)null)
			{
				Vector3 pos = target.ik.changeAmount.pos;
				if (pos != state.start)
				{
					EqualsInfo equalsInfo = new EqualsInfo();
					equalsInfo.dicKey = target.ik.dicKey;
					equalsInfo.oldValue = state.start;
					equalsInfo.newValue = pos;
					list.Add(equalsInfo);
				}
			}
			else if (!((Object)(object)target.part == (Object)null))
			{
				Vector3 position;
				bool flag = HspeBridge.HasPosition(target.editor, target.part, out position);
				if (flag != state.startSet || (flag && position != state.start))
				{
					HspeMoveCommand.Entry entry = new HspeMoveCommand.Entry();
					entry.editor = target.editor;
					entry.t = target.part;
					entry.oldSet = state.startSet;
					entry.oldPos = state.start;
					entry.newSet = flag;
					entry.newPos = position;
					list2.Add(entry);
				}
			}
		}
		states.Clear();
		List<ICommand> list3 = new List<ICommand>();
		if (list.Count > 0)
		{
			list3.Add((ICommand)(object)new MoveEqualsCommand(list.ToArray()));
		}
		if (list2.Count > 0)
		{
			list3.Add(new HspeMoveCommand(list2));
		}
		if (list3.Count == 0)
		{
			return null;
		}
		return (list3.Count == 1) ? list3[0] : new CombinedCommand(list3);
	}

	internal void Cancel()
	{
		Active = false;
		states.Clear();
	}

	internal static void Push(ICommand command)
	{
		if (command == null)
		{
			return;
		}
		try
		{
			Singleton<UndoRedoManager>.Instance.Push(command);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not add the undo step: " + ex.Message));
		}
	}
}
