using System;
using System.Reflection;
using Studio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using CameraControl = Studio.CameraControl;
using CameraData = Studio.CameraControl.CameraData;

// 2.0-b14: the camera boxes of row 3.
//  Tilt         drag = roll the camera (2.0-b15: drag right = the camera rolls clockwise); middle-click = level.
//  FOV          drag right = wider view, left = narrower; middle-click = the game's default view angle.
//  Look / Walk  left-drag = look around from where the camera stands; right-drag = walk (mouse up / down =
//               forward / back on the level, left / right = sideways, at the speed slider's rate; 2.0-b15:
//               Alt = fly: forward / back along the view, sideways along the camera's own right). The focus point (the crosshair the camera orbits) stays where it
//               is, so the camera may look past it. Middle-click = turn the camera, where it stands, to face
//               its focus point again.
// The game keeps no undo for the camera, so these have none either (Copy / Paste Camera keeps a view).
internal partial class MoveCtrlWindow
{
	private readonly CameraGesture cameraGesture = new CameraGesture();

	// 2.2-b10: Look / Walk starts when the mouse moves (a double-click opens its menu without locking the cursor)
	private bool lookPending;

	private PointerEventData.InputButton lookPendingInput;

	private RectTransform lookMenu;

	private Text lookMenuText;

	private void InitCameraBox(Button button, CameraGesture.Mode mode)
	{
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (!((Selectable)button).interactable || Busy || (int)pointerEventData.button == 2)
			{
				return;
			}
			pointerEventData.useDragThreshold = false;
			if (mode == CameraGesture.Mode.Look)
			{
				lookPending = true;
				lookPendingInput = pointerEventData.button;
				return;
			}
			if (cameraGesture.Begin(mode))
			{
				gestureButton = button;
				gestureInput = pointerEventData.button;
				LockCursor();
				pressColor(button);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (mode == CameraGesture.Mode.Look && lookPending && pointerEventData.button == lookPendingInput && !Busy)
			{
				lookPending = false;
				if (cameraGesture.Begin(((int)pointerEventData.button == 1) ? CameraGesture.Mode.Walk : CameraGesture.Mode.Look))
				{
					gestureButton = button;
					gestureInput = pointerEventData.button;
					LockCursor();
					pressColor(button);
				}
			}
			if (cameraGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				cameraGesture.Update(ScaledMouse(), CameraSpeed(cameraGesture.CurrentMode), AltHeld());
			}
		}));
		AddMiddleClick(eventTrigger, button, delegate
		{
			CameraGesture.ResetMode(mode);
		});
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			lookPending = false;
			if (cameraGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
		}));
		if (mode == CameraGesture.Mode.Look)
		{
			eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
			{
				PointerEventData pointerEventData = (PointerEventData)data;
				if ((int)pointerEventData.button != 2 && !Busy && pointerEventData.clickCount >= 2)
				{
					SetLookMenu(!((Component)lookMenu).gameObject.activeSelf);
				}
				EventSystem.current.SetSelectedGameObject((GameObject)null);
			}));
		}
	}

	// 2.2-b10: the Look / Walk menu (double-click): Move crosshair (was "Move crosshair on look/walk" in the
	// options). A click on the option switches it at once; a click outside, Enter or Esc closes the menu.
	private void BuildLookMenu()
	{
		lookMenu = NewRect("LookMenu", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)lookMenu).GetComponent<Image>();
		component.sprite = UiArt.RoundBox;
		component.type = (Image.Type)1;
		((Graphic)component).color = new Color(0.22f, 0.22f, 0.24f, 0.95f);
		((Graphic)component).raycastTarget = true;
		lookMenu.anchorMin = new Vector2(0f, 1f);
		lookMenu.anchorMax = new Vector2(0f, 1f);
		lookMenu.pivot = new Vector2(0f, 0.5f);
		lookMenu.sizeDelta = new Vector2(146f, 34f);
		RectTransform rectTransform = MenuButton(new Vector2(6f, 17f), new Vector2(134f, 22f), delegate
		{
			Hs1Settings.MoveCrosshair = !Hs1Settings.MoveCrosshair;
			Hs1Settings.Save("moveCrosshairOnLookWalk", Hs1Settings.MoveCrosshair);
			RefreshLookMenu();
		}, lookMenu);
		lookMenuText = NewText("Text", (Transform)rectTransform, "", 14, (TextAnchor)3);
		lookMenuText.resizeTextForBestFit = false;
		((Graphic)lookMenuText).color = new Color(0.92f, 0.92f, 0.92f, 1f);
		RectTransform rectTransform2 = ((Graphic)lookMenuText).rectTransform;
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = Vector2.zero;
		rectTransform2.offsetMax = Vector2.zero;
		Help((Component)(object)rectTransform, "Move crosshair", "Click: the camera's focus point (the crosshair) comes along with Look / Walk, or stays.");
		((Component)lookMenu).gameObject.SetActive(false);
	}

	private void RefreshLookMenu()
	{
		if ((Object)(object)lookMenuText != (Object)null)
		{
			lookMenuText.text = (Hs1Settings.MoveCrosshair ? "● " : "○ ") + Translation.T("Move crosshair");
			// as wide as the (translated) text needs
			float num = Mathf.Max(146f, lookMenuText.preferredWidth + 24f);
			lookMenu.sizeDelta = new Vector2(num, lookMenu.sizeDelta.y);
			RectTransform rectTransform = (RectTransform)((Component)lookMenuText).transform.parent;
			rectTransform.sizeDelta = new Vector2(num - 12f, rectTransform.sizeDelta.y);
		}
	}

	private void SetLookMenu(bool open)
	{
		if ((Object)(object)lookMenu == (Object)null)
		{
			return;
		}
		if (open)
		{
			CloseOrbitMenu(true);
		}
		((Component)lookMenu).gameObject.SetActive(open);
		if (open)
		{
			((Transform)lookMenu).SetAsLastSibling();
			RefreshLookMenu();
			PlaceMenuAt(lookMenu, LookButton, movePanel.rect.width, movePanel.rect.height);
		}
	}

	private void UpdateLookMenuClose()
	{
		if ((Object)(object)lookMenu == (Object)null || !((Component)lookMenu).gameObject.activeSelf)
		{
			return;
		}
		if (!IsVisible || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape))
		{
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				inputGuardUntil = Time.frameCount + 10;
			}
			SetLookMenu(false);
		}
		else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
		{
			Vector2 screen = (Vector2)Input.mousePosition;
			if (!Contains(lookMenu, screen) && !Contains((RectTransform)((Component)LookButton).transform, screen))
			{
				SetLookMenu(false);
			}
		}
	}

	// Tilt: the rotate boxes' speed; FOV: half of it; Look: the game's own camera turn speed (its options);
	// Walk: the move boxes' speed (both follow the speed slider except Look).
	private float CameraSpeed(CameraGesture.Mode mode)
	{
		switch (mode)
		{
		case CameraGesture.Mode.Tilt:
			return moveObjectService.RotationSpeed;
		case CameraGesture.Mode.Fov:
			return moveObjectService.RotationSpeed * 0.5f;
		case CameraGesture.Mode.Walk:
			return moveObjectService.MoveSpeed;
		default:
		{
			CameraControl cam = CameraGesture.Ctrl;
			float num = (((Object)(object)cam != (Object)null) ? cam.xRotSpeed : 0f);
			return (num > 0.01f) ? num : 2f;
		}
		}
	}

	// 2.0-b16: the F key. The game (or HSStudioNEOAddon's shortcut keys, with HSUS's "centre on the selected
	// node") moves the focus point onto the selected object; the camera keeps its offset from the focus point.
	// That centres the object only while the camera looks straight at its focus point. After Look / Walk it may
	// not, so then F also does what middle-click on Look / Walk does: the camera turns, where it stands, to face
	// the focus point. With nothing selected the focus point stays and F just turns the camera to it. When the
	// camera already looks at its focus point, F is left exactly as the game does it.
	private void CheckFocusKey()
	{
		if (!Input.GetKeyDown(KeyCode.F) || Typing())
		{
			return;
		}
		try
		{
			if (Singleton<global::Studio.Studio>.IsInstance() && Singleton<global::Studio.Studio>.Instance.isInputNow)
			{
				return;
			}
			CameraGesture.AimIfLookingAway();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] F key: " + ex.Message));
		}
	}

	private void SetCameraBoxesEnabled()
	{
		bool on = (Object)(object)CameraGesture.Ctrl != (Object)null;
		SetEnabled(TiltButton, on);
		SetEnabled(FovButton, on);
		SetEnabled(LookButton, on);
	}
}

// 2.0-b14: changes the Studio camera's own data (focus point, angles, offset, field of view), which the game
// turns into the camera's position every frame.
internal sealed class CameraGesture
{
	internal enum Mode
	{
		Tilt,
		Fov,
		Look,
		Walk
	}

	private static FieldInfo dataField;

	private static bool dataFieldLooked;

	private CameraControl ctrl;

	// the camera's position and its focus point in the scene when the drag started, and the walk so far
	private Vector3 startCam;

	private Vector3 focus;

	private Vector3 walked;

	private Vector3 walkRight;

	private Vector3 walkForward;

	private float focusDistance;

	// 2.0-b17: "Move crosshair on look around or walk": the focus point comes along with the camera
	private bool carry;

	private Vector3 startFocus;

	// 2.0-b15: Alt+right-drag flies along the camera's own axes
	private Vector3 flyRight;

	private Vector3 flyForward;

	internal bool Active { get; private set; }

	internal Mode CurrentMode { get; private set; }

	internal static CameraControl Ctrl
	{
		get
		{
			if (!Singleton<global::Studio.Studio>.IsInstance())
			{
				return null;
			}
			return Singleton<global::Studio.Studio>.Instance.cameraCtrl;
		}
	}

	// The camera's own data object (changed in place), or a copy that Put hands back with Import.
	internal static CameraData Get(CameraControl c, out bool live)
	{
		live = false;
		if ((Object)(object)c == (Object)null)
		{
			return null;
		}
		if (!dataFieldLooked)
		{
			dataFieldLooked = true;
			try
			{
				dataField = typeof(CameraControl).GetField("cameraData", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			}
			catch (Exception)
			{
			}
			if (dataField == null)
			{
				Debug.LogWarning((object)"[MoveController] camera data field not found; the camera boxes use Export / Import");
			}
		}
		if (dataField != null)
		{
			try
			{
				CameraData cameraData = dataField.GetValue(c) as CameraData;
				if (cameraData != null)
				{
					live = true;
					return cameraData;
				}
			}
			catch (Exception)
			{
			}
		}
		return c.Export();
	}

	internal static void Put(CameraControl c, CameraData d, bool live)
	{
		if (!live && (Object)(object)c != (Object)null && d != null)
		{
			c.Import(d);
		}
	}

	// The value lines: x = the tilt (roll) in degrees, y = the field of view.
	internal static bool Read(out Vector3 v)
	{
		v = Vector3.zero;
		CameraControl c = Ctrl;
		if ((Object)(object)c == (Object)null)
		{
			return false;
		}
		bool live;
		CameraData cameraData = Get(c, out live);
		if (cameraData == null)
		{
			return false;
		}
		v = new Vector3(cameraData.rotate.z, cameraData.parse, 0f);
		return true;
	}

	internal static void SetTilt(float degrees)
	{
		CameraControl c = Ctrl;
		bool live;
		CameraData cameraData = Get(c, out live);
		if (cameraData != null)
		{
			cameraData.rotate = new Vector3(cameraData.rotate.x, cameraData.rotate.y, Mathf.DeltaAngle(0f, degrees));
			Put(c, cameraData, live);
		}
	}

	internal static void SetFov(float fov)
	{
		CameraControl c = Ctrl;
		if ((Object)(object)c != (Object)null)
		{
			c.fieldOfView = Mathf.Clamp(fov, 1f, Mathf.Max(1f, c.limitFov));
		}
	}

	// Middle-click: Tilt = level, FOV = the game's default (as its own reset key does), Look = face the focus point.
	internal static void ResetMode(Mode mode)
	{
		CameraControl c = Ctrl;
		if ((Object)(object)c == (Object)null)
		{
			return;
		}
		try
		{
			switch (mode)
			{
			case Mode.Tilt:
				SetTilt(0f);
				break;
			case Mode.Fov:
			{
				CameraData cameraData = c.ExportResetData();
				if (cameraData != null && cameraData.parse > 0f)
				{
					SetFov(cameraData.parse);
				}
				break;
			}
			default:
				AimAtFocus(c);
				break;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] camera reset: " + ex.Message));
		}
	}

	// Turns the camera where it stands so that it looks straight at its focus point; the tilt stays.
	private static void AimAtFocus(CameraControl c)
	{
		bool live;
		CameraData cameraData = Get(c, out live);
		if (cameraData == null)
		{
			return;
		}
		Quaternion baseRot = BaseRotation(c);
		Vector3 val = FocusWorld(c, cameraData);
		Vector3 val2 = CameraWorld(c, cameraData, val);
		Vector3 val3 = val - val2;
		float magnitude = val3.magnitude;
		if (magnitude < 0.0001f)
		{
			return;
		}
		Vector3 val4 = Quaternion.Inverse(baseRot) * (val3 / magnitude);
		float x = (0f - Mathf.Asin(Mathf.Clamp(val4.y, -1f, 1f))) * 57.29578f;
		float y = Mathf.Atan2(val4.x, val4.z) * 57.29578f;
		cameraData.rotate = new Vector3(x, y, cameraData.rotate.z);
		cameraData.distance = new Vector3(0f, 0f, 0f - magnitude);
		Put(c, cameraData, live);
	}

	private static Quaternion BaseRotation(CameraControl c)
	{
		return ((Object)(object)c.transBase != (Object)null) ? c.transBase.rotation : Quaternion.identity;
	}

	private static Vector3 FocusWorld(CameraControl c, CameraData d)
	{
		return ((Object)(object)c.transBase != (Object)null) ? c.transBase.TransformPoint(d.pos) : d.pos;
	}

	// where the game puts the camera for this data (as in CameraControl.CameraUpdate)
	private static Vector3 CameraWorld(CameraControl c, CameraData d, Vector3 focusWorld)
	{
		return BaseRotation(c) * Quaternion.Euler(d.rotate) * d.distance + focusWorld;
	}

	internal bool Begin(Mode mode)
	{
		Active = false;
		ctrl = Ctrl;
		if ((Object)(object)ctrl == (Object)null)
		{
			return false;
		}
		bool live;
		CameraData cameraData = Get(ctrl, out live);
		if (cameraData == null)
		{
			return false;
		}
		CurrentMode = mode;
		focus = FocusWorld(ctrl, cameraData);
		startCam = CameraWorld(ctrl, cameraData, focus);
		focusDistance = Mathf.Max(0.1f, (startCam - focus).magnitude);
		startFocus = focus;
		carry = Hs1Settings.MoveCrosshair;
		walked = Vector3.zero;
		// walking directions: the camera's right and forward, level with the ground
		Quaternion val = BaseRotation(ctrl) * Quaternion.Euler(cameraData.rotate);
		Vector3 val2 = val * Vector3.right;
		val2.y = 0f;
		if (val2.sqrMagnitude < 1E-06f)
		{
			val2 = Vector3.Cross(val * Vector3.up, Vector3.up);
		}
		walkRight = ((val2.sqrMagnitude > 1E-06f) ? val2.normalized : Vector3.right);
		walkForward = Vector3.Cross(walkRight, Vector3.up).normalized;
		flyRight = val * Vector3.right;
		flyForward = val * Vector3.forward;
		Active = true;
		return true;
	}

	// delta = this frame's mouse movement (speed keys applied); speed = degrees or units per unit of movement.
	internal void Update(Vector2 delta, float speed, bool alt)
	{
		if (!Active || (Object)(object)ctrl == (Object)null)
		{
			return;
		}
		if (delta == Vector2.zero)
		{
			return;
		}
		bool live;
		CameraData cameraData = Get(ctrl, out live);
		if (cameraData == null)
		{
			return;
		}
		switch (CurrentMode)
		{
		case Mode.Tilt:
			cameraData.rotate = new Vector3(cameraData.rotate.x, cameraData.rotate.y, Mathf.DeltaAngle(0f, cameraData.rotate.z - delta.x * speed));
			Put(ctrl, cameraData, live);
			return;
		case Mode.Fov:
			SetFov(cameraData.parse + delta.x * speed);
			return;
		case Mode.Look:
		{
			float yRot = ((ctrl.yRotSpeed > 0.01f) ? ctrl.yRotSpeed : speed);
			float num = Mathf.DeltaAngle(0f, cameraData.rotate.x);
			float num2 = num - delta.y * yRot;
			if (Mathf.Abs(num) <= 90f)
			{
				// no turning over the top (the camera would end up upside down)
				num2 = Mathf.Clamp(num2, -89.9f, 89.9f);
			}
			cameraData.rotate = new Vector3(num2, (cameraData.rotate.y + delta.x * speed) % 360f, cameraData.rotate.z);
			if (carry)
			{
				// the crosshair stays in front of the camera, as far away as it was
				Quaternion val = BaseRotation(ctrl) * Quaternion.Euler(cameraData.rotate);
				SetFocus(cameraData, startCam + val * Vector3.forward * focusDistance);
				cameraData.distance = new Vector3(0f, 0f, 0f - focusDistance);
			}
			else
			{
				Place(cameraData, startCam);
			}
			break;
		}
		case Mode.Walk:
			walked += (alt ? (flyRight * delta.x + flyForward * delta.y) : (walkRight * delta.x + walkForward * delta.y)) * speed;
			if (carry)
			{
				// camera and crosshair move together (the camera keeps its offset from the crosshair)
				SetFocus(cameraData, startFocus + walked);
			}
			else
			{
				Place(cameraData, startCam + walked);
			}
			break;
		}
		Put(ctrl, cameraData, live);
	}

	private void SetFocus(CameraData d, Vector3 worldFocus)
	{
		focus = worldFocus;
		d.pos = (((Object)(object)ctrl.transBase != (Object)null) ? ctrl.transBase.InverseTransformPoint(worldFocus) : worldFocus);
	}

	// Keeps the camera at cam and the focus point where it is by setting the offset. When the focus point would
	// end up behind the camera (the game's zoom would make the camera jump then), it comes along in front of
	// the camera, as far away as it was when the drag started.
	private void Place(CameraData d, Vector3 cam)
	{
		Quaternion val = BaseRotation(ctrl) * Quaternion.Euler(d.rotate);
		Vector3 distance = Quaternion.Inverse(val) * (cam - focus);
		if (distance.z > -0.01f)
		{
			float num = focusDistance;
			focus = cam + val * Vector3.forward * num;
			Vector3 pos = (((Object)(object)ctrl.transBase != (Object)null) ? ctrl.transBase.InverseTransformPoint(focus) : focus);
			d.pos = pos;
			distance = new Vector3(0f, 0f, 0f - num);
		}
		d.distance = distance;
	}

	// 2.0-b16: when the camera does not look straight at its focus point (after Look / Walk), it
	// turns to face it, as middle-click on Look / Walk does.
	internal static void AimIfLookingAway()
	{
		CameraControl c = Ctrl;
		bool live;
		CameraData cameraData = Get(c, out live);
		if (cameraData == null)
		{
			return;
		}
		Vector3 distance = cameraData.distance;
		float num = Mathf.Sqrt(distance.x * distance.x + distance.y * distance.y);
		if (num <= 0.0001f + Mathf.Abs(distance.z) * 0.0001f)
		{
			return;
		}
		AimAtFocus(c);
	}

	internal void End()
	{
		Active = false;
		ctrl = null;
	}
}
