using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using IllusionPlugin;
using Studio;
using UILib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;
using CameraControl = Studio.CameraControl;
using BoneInfo = Studio.OCIChar.BoneInfo;
using IKInfo = Studio.OCIChar.IKInfo;
using EqualsInfo = Studio.GuideCommand.EqualsInfo;
using RotationEqualsCommand = Studio.GuideCommand.RotationEqualsCommand;
using Entry = UnityEngine.EventSystems.EventTrigger.Entry;
using InputButton = UnityEngine.EventSystems.PointerEventData.InputButton;
using ButtonClickedEvent = UnityEngine.UI.Button.ButtonClickedEvent;

// HS1 fix build 1.4.2-hs1.2/hs1.3: the window, rearranged (4 x 5 boxes), with a title bar (gear + close), a settings
// flyout, rotate (FK) and move (IK / item part) rows, speed modifiers and translations.
internal partial class MoveCtrlWindow : MonoBehaviour
{
	private sealed class CheckRow
	{
		public Button button;

		public Image box;

		public Image tick;

		public Text label;

		public bool value;

		public bool enabled = true;

		// 2.2-b9: a settings row is taller by one text line per extra line of its label
		public float height = 21f;
	}

	private MoveObjectService moveObjectService;

	private UndoRedoService undoRedoService;

	private FkManagerService fkManagerService;

	private bool IsVisible = false;

	private Canvas GUI;

	private RectTransform movePanel;

	private Button XZMoveButton;

	private Button YMoveButton;

	private Button XRotButton;

	private Button YRotButton;

	private Button ZRotButton;

	private Button Move2CamButton;

	private Button AnimControlButton;

	private Button ResetButton;

	private Button FreeRotateButton;

	private Button FkXButton;

	private Button FkYButton;

	private Button FkZButton;

	private Button NodeXZButton;

	private Button IkXButton;

	private Button IkYButton;

	private Button IkZButton;

	private Button GearButton;

	private Button CloseButton;

	// hs1.4: info window (keys and mouse buttons), opened with the i button on the title bar
	private Button InfoButton;

	private RectTransform info;

	private Text infoText;

	private bool infoOpen;

	private bool infoLegacy;

	// 2.2: the info window says "Click" or "Double-click" for the value boxes
	private bool infoSingleClick;

	// 2.0-b32: as wide as the main window
	// 2.1: as wide as the vertical main window, in both layouts
	private const float InfoWidth = VerticalWidth;

	private ScrollRect infoScroll;

	// hs1.6: the main window and flyouts are about 35% see-through (the original was 21%)
	private const float PanelAlpha = 0.65f;

	// hs1.4: number of selected bones / IK nodes, bottom right
	private Text countText;

	private int shownCount = -1;

	private Image MoveCtrlButtonImage;

	private Font font;

	// pictures that belong to a box (arcs, rainbow strip, axis letter) and fade with it
	private readonly Dictionary<Button, List<Graphic>> extras = new Dictionary<Button, List<Graphic>>();

	// settings flyout
	private RectTransform flyout;

	private bool flyoutOpen;

	// 2.0-b26: opened with a right-click: stays under the window
	private bool flyoutForceBelow;

	private bool flyoutBelow;

	private float flyoutHeight;

	private CheckRow hingeRow;

	private CheckRow limitsRow;

	private CheckRow legacyRow;

	private CheckRow singleClickRow;


	private Slider speedSlider;

	private Slider sizeSlider;

	private float speedDefault = 5f;

	private float sizeDefault = 0.5f;

	private bool NeverHideObjectHandle;

	private static string MOVE_XZ = "MoveXZ";

	private static string MOVE_Y = "MoveY";

	private Color HighlightColor = Color.blue;

	private Color PressedColor = Color.red;

	private Dictionary<string, Vector3> InputButtonMasks = new Dictionary<string, Vector3>();

	private List<ObjectCtrlInfo> AllSelected = new List<ObjectCtrlInfo>();

	private string ActiveButtonName = "";

	private bool screenPlaneMove;

	private bool objectDragged;

	// 2.0: the drag on a global Rotate box started with the right button (all selected turn around the first one)
	private bool dragRight;

	// 2.2: right-drag on the global Move XZ / Move Y boxes rotates instead of moving (Move Y = like Rotate Y,
	// Move XZ = like Rotate X; b10: Alt+right-drag on Move XZ = like Rotate Z).
	private bool moveRotate;

	// 2.2-b10: Move XZ: Space+drag along X only (1), Space+right-drag along Z only (2); Alt+right-drag = Rotate Z
	private int moveAxisOnly;

	private bool moveRotateZ;

	// 2.2-b10: Ctrl / Alt+drag on a grey Rotate box = Orbit on that world axis (sign of the box's own turn)
	private float rotOrbitSign = 1f;

	private CameraControl cameraControl;

	private readonly FkGesture gesture = new FkGesture();

	private readonly NodeGesture nodeGesture = new NodeGesture();

	// 2.0-b2: whole characters / items on the coloured Move and Scale rows
	private readonly ObjGesture objGesture = new ObjGesture();

	// 2.0-b7: Orbit (pinned pivot, axis menu) and the driving-node marker
	private readonly OrbitGesture orbitGesture = new OrbitGesture();

	private Transform orbitPin;

	private string orbitPinName = "";

	private bool orbitPinShown;

	private int orbitAxis = 1;

	private bool orbitLocal;

	// 2.0-b8: 0 = Local, 1 = Global, 2 = Crosshair (around the camera's focus point); the menu edits copies that
	// are taken over with the tick (or Enter, or a click outside) and dropped with the X (or Esc)
	private int orbitMode = 1;

	private int menuMode = 1;

	private int menuAxis = 1;

	private const string OrbitModeKey = "MoveController.hs1.orbitMode";

	private bool orbitPending;

	private InputButton orbitPendingInput;

	private RectTransform orbitMenu;

	private readonly List<Text> orbitMenuTexts = new List<Text>();

	private const string OrbitAxisKey = "MoveController.hs1.orbitAxis";

	private const string OrbitLocalKey = "MoveController.hs1.orbitLocal";

	private RectTransform marker;

	private int plainPressFrame = -1;

	private bool plainPressed;

	private int plainClickFrame = -1;

	private Vector2 plainClickPos;

	private Button gestureButton;

	private InputButton gestureInput;

	private Button middleButton;

	private bool cursorLocked;

	private bool grab;

	private Dictionary<GuideObject, bool[]> ringGuides = new Dictionary<GuideObject, bool[]>();

	// ---- 2.0 ----
	// new boxes (Orbit, camera boxes and the Scale row work from later test builds; they stay greyed until then)
	private Button OrbitButton;

	private Button TiltButton;

	private Button FovButton;

	private Button LookButton;

	private Button ScaleAllButton;

	private Button ScaleXButton;

	private Button ScaleYButton;

	private Button ScaleZButton;

	private readonly List<Button> laterButtons = new List<Button>();

	// the number under each box (filled from build 2)
	private readonly Dictionary<Button, Text> valueTexts = new Dictionary<Button, Text>();

	// bottom row
	private Button CopyCamButton;

	private Button PasteCamButton;

	private Button CounterButton;

	private global::Studio.CameraControl.CameraData camClip;

	// tools menu (wrench): opens beside the window like the info window
	private Button ToolsButton;

	private RectTransform tools;

	private bool toolsOpen;

	// 2.0-b24: opened with a left-click (2.1: each click has its own remembered place, see Layout.cs)
	private bool toolsForceLeft = true;

	private void OpenTools(bool left)
	{
		bool flag = !toolsOpen || toolsForceLeft != left;
		toolsForceLeft = left;
		SetTools(false);
		SetTools(flag);
		Remember(ToolsKey, toolsOpen);
		Remember(ToolsRightKey, !toolsForceLeft);
		EventSystem.current.SetSelectedGameObject((GameObject)null);
	}

	private const float ToolsWidth = 204f;

	private const string ToolsKey = "MoveController.hs1.toolsOpen";

	private const string OpenKey = "MoveController.hs1.windowOpen";

	// pop-up message (Camera copied, Counterrotate/Countermove ON ...)
	private RectTransform toast;

	private Text toastText;

	private float toastUntil;

	// node size: one size for the FK spheres of every character and item, tied to the game's FK size slider
	private const string SizeKey = "MoveController.hs1.fkSize";

	private Slider gameSizeSlider;

	private float sizeLinkNext;

	private int sizeLinkTries;

	private bool sizeLinkGaveUp;

	private bool sizeSync;

	private bool sizeLinking;

	// a size was set (now or in an earlier session): only then does it go onto newly selected characters
	private bool sizeChosen;

	private ObjectCtrlInfo lastSized;

	// the window sticks to the screen edges within this many pixels
	private const float SnapPixels = 14f;

	// hs1.5: Select / Add Opposite, Copy / Paste Selection; the copied node names (FK bones or IK nodes)
	private Button SelectOppButton;

	private Button AddOppButton;

	private Button CopySelButton;

	private Button PasteSelButton;

	private bool fkSelected;

	private bool partSelected;

	private readonly List<GuideObject> ikSelected = new List<GuideObject>();

	// hs1.3: IK nodes added with Shift+click (in the order they were added), the character and IK entry of each
	// selected IK node, and the selected IK nodes that can be rotated (FK boxes light up for those).
	private readonly List<GuideObject> ikExtras = new List<GuideObject>();

	private readonly Dictionary<GuideObject, OCIChar> ikChar = new Dictionary<GuideObject, OCIChar>();

	private readonly Dictionary<GuideObject, IKInfo> ikInfo = new Dictionary<GuideObject, IKInfo>();

	private readonly List<GuideObject> ikRot = new List<GuideObject>();

	// 2.0-b15: DragDoll's wrist / ankle spheres (IK hand and foot targets of a character with DragDoll on) can't
	// be turned themselves; the rotate boxes turn the FK bone they move (or the nearest FK bone above it)
	// instead, as the game's own rotate controls do. Only bones of one character (the first one found).
	private readonly List<BoneInfo> ikFkBones = new List<BoneInfo>();

	private OCIChar ikFkOwner;

	private readonly Dictionary<IKInfo, BoneInfo> ikFkCache = new Dictionary<IKInfo, BoneInfo>();

	// hs1.3: rotatable IK nodes selected (and no FK node) / only characters or items selected (no node)
	private bool rotIk;

	private bool objectsOnly;

	// hs1.3: the Counter opposite setting of the drag in progress
	private bool dragMirror;

	private const string PosKeyX = "MoveController.hs1.panelX";

	private const string PosKeyY = "MoveController.hs1.panelY";

	private static readonly float[] ColCenter = new float[4] { 27.1f, 76.6f, 126.6f, 176.6f };

	// hs1.3: set to the window's own text colour (dark gray) when the window is built
	private Color TextOn = Color.black;

	private static readonly Color TextOff = Color.gray;

	public static MoveCtrlWindow self { get; private set; }

	internal bool WindowVisible => IsVisible;

	private bool Busy => gesture.Active || nodeGesture.Active || objGesture.Active || orbitGesture.Active || gazeGesture.Active || cameraGesture.Active || ActiveButtonName != "";

	// true while the Studio camera must ignore the mouse (see Hs1Patches.CameraPrefix).
	internal static bool BlockCamera
	{
		get
		{
			MoveCtrlWindow moveCtrlWindow = self;
			if ((Object)(object)moveCtrlWindow == (Object)null || !moveCtrlWindow.IsVisible)
			{
				return false;
			}
			if (moveCtrlWindow.grab || moveCtrlWindow.HelpTakesMouse || moveCtrlWindow.gesture.Active || moveCtrlWindow.nodeGesture.Active || moveCtrlWindow.objGesture.Active || moveCtrlWindow.orbitGesture.Active || moveCtrlWindow.gazeGesture.Active || moveCtrlWindow.cameraGesture.Active || moveCtrlWindow.dragItem != null || moveCtrlWindow.dragMisc != null)
			{
				return true;
			}
			// Hovering with no button held: blocks the wheel zoom. A camera drag that started elsewhere and
			// passes over the window is not interrupted.
			bool flag = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
			return !flag && moveCtrlWindow.PointerOverWindow();
		}
	}

	protected virtual void Awake()
	{
		self = this;
		cameraControl = Object.FindObjectOfType<CameraControl>();
		Hs1Settings.Load();
		Translation.Load();
		Hs1Patches.Install();
	}

	private void Start()
	{
		NeverHideObjectHandle = !ModPrefs.GetBool("MoveController", "hideObjectHandleWhenFkActive", true, true);
		undoRedoService = new UndoRedoService();
		moveObjectService = new MoveObjectService(cameraControl, undoRedoService);
		undoRedoService.setMoveObjectService(moveObjectService);
		fkManagerService = new FkManagerService();
		SpawnGUI();
		Debug.Log((object)("[MoveController] " + MoveCtrlPlugin.PLUGIN_VERSION + " window ready"));
		// 2.0: the window opens again if it was open when the game was closed
		if (Remembered(OpenKey))
		{
			SetVisible(true);
		}
	}

	private void OnDestroy()
	{
		Canvas.willRenderCanvases -= OnWillRenderCanvases;
		FinishGesture();
		UnlockCursor();
		RestoreRings();
		if ((Object)(object)self == (Object)(object)this)
		{
			self = null;
		}
	}

	protected virtual void Update()
	{
		// 2.0-b24: DragDoll switched on again after a character paste
		DragDollBridge.Tick();
		if (Hs1Settings.ShortcutPressed() && !Typing())
		{
			SetVisible(!IsVisible);
		}
		if (AllSelected.Count > 0 && (Object)(object)AllSelected[0].guideObject != (Object)null)
		{
			AllSelected[0].guideObject.visible = true;
		}
		AllSelected.Clear();
		TreeNodeObject[] selectNodes = Singleton<global::Studio.Studio>.Instance.treeNodeCtrl.selectNodes;
		TreeNodeObject[] array = selectNodes;
		foreach (TreeNodeObject key in array)
		{
			if (Singleton<global::Studio.Studio>.Instance.dicInfo.TryGetValue(key, out var value))
			{
				AllSelected.Add(value);
			}
		}
		SetEnabled(AnimControlButton, AllSelected.Count() > 0 && AllSelected[0] is OCIChar);
		fkSelected = fkManagerService.checkIfFkNodeSelected() && AllSelected.Count > 0;
		partSelected = fkSelected && fkManagerService.Owner is OCIItem && HspeBridge.Available;
		FindIkSelection();
		// 2.0-b10: a selected gaze point is moved by the coloured Move row (world axes); nothing else works on it
		DetectGaze();
		bool flag = !fkSelected && ikSelected.Count > 0;
		rotIk = flag && (ikRot.Count > 0 || ikFkBones.Count > 0);
		objectsOnly = !fkSelected && !flag && AllSelected.Count > 0 && (Object)(object)gazeGuide == (Object)null;
		SetEnabled(FkXButton, fkSelected || rotIk || objectsOnly);
		SetEnabled(FkYButton, fkSelected || rotIk || objectsOnly);
		SetEnabled(FkZButton, fkSelected || rotIk || objectsOnly);
		SetEnabled(FreeRotateButton, fkSelected || rotIk || objectsOnly);
		// 2.0-b2: the coloured rows also work on whole characters / items (their own axes); boxes that have
		// nothing to work on are greyed
		bool flag2 = flag || partSelected || objectsOnly || (Object)(object)gazeGuide != (Object)null;
		SetEnabled(ScaleAllButton, objectsOnly);
		SetEnabled(ScaleXButton, objectsOnly);
		SetEnabled(ScaleYButton, objectsOnly);
		SetEnabled(ScaleZButton, objectsOnly);
		bool flag4 = AllSelected.Count > 0;
		SetEnabled(XZMoveButton, flag4);
		SetEnabled(YMoveButton, flag4);
		SetEnabled(XRotButton, flag4);
		SetEnabled(YRotButton, flag4);
		SetEnabled(ZRotButton, flag4);
		SetEnabled(Move2CamButton, flag4);
		SetEnabled(NodeXZButton, flag2);
		SetEnabled(IkXButton, flag2);
		SetEnabled(IkYButton, flag2);
		SetEnabled(IkZButton, flag2);
		SetEnabled(ResetButton, fkSelected || rotIk || (!flag && AllSelected.Count > 0));
		SetEnabled(CrpButton, fkSelected || ikSelected.Count > 0 || AllSelected.Count > 0);
		UpdateXformButtons();
		bool flag3 = fkSelected || flag;
		SetEnabled(SelectOppButton, flag3);
		SetEnabled(AddOppButton, flag3);
		// 2.0-b23: the Copy/Paste tab (clipboard slots)
		UpdateClipButtons(flag3);
		// 2.0-b25: the FK & IK tab
		UpdateFkIk();
		SetEnabled(PasteCamButton, camClip != null);
		// 2.0-b7: Orbit works on whole objects; Ctrl+click pins / releases the pivot
		if (orbitPin == null && orbitPinShown)
		{
			UpdateOrbitLabel();
		}
		SetEnabled(OrbitButton, AllSelected.Count > 0 || orbitPin != null);
		// 2.0-b14: the camera boxes work whenever there is a Studio camera
		SetCameraBoxesEnabled();
		UpdateOrbitMenuClose();
		UpdateLookMenuClose();
		UpdateMirrorBox();
		if (fkSelected)
		{
			AllSelected[0].guideObject.visible = NeverHideObjectHandle;
		}
		if (IsVisible && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) && PointerOverWindow())
		{
			grab = true;
		}
		UpdateGizmoButtons();
		UpdateCount();
		UpdateToast();
		UpdateSizeLink();
		UpdateValueBoxes();
		ShiftClickCheck();
// hs1.4: a box clicked earlier stays "selected" for the UI; Space (the mirror key) would then click it.
		EventSystem current = EventSystem.current;
		if ((Object)(object)current != (Object)null && (Object)(object)current.currentSelectedGameObject != (Object)null && (Object)(object)GUI != (Object)null && current.currentSelectedGameObject.transform.IsChildOf(((Component)GUI).transform) && (Object)(object)editRoot == (Object)null)
		{
			current.SetSelectedGameObject((GameObject)null);
		}
		UpdateHingeRings();
		// 2.1: the i button: pick a button to have it explained (last, so this frame's click still counts as ours)
		UpdateHelp();
		// 2.2-b5: edit mode, tray
		UpdateEditLayout();
	}

	// Safety net after the UI has handled this frame's mouse release: a drag whose release was missed
	// (for example the window was hidden) is ended here, with its undo step.
	private void LateUpdate()
	{
		// 2.0-b25: FK & IK tab: Animation Ref. and hand patterns, after the animation has run
		RunPendingCopies();
		// 2.0-b31: the window keeps its place on the screen when the UI is rescaled
		UpdatePlacement();
		// 2.1: after the window has moved (a tools menu that is not docked keeps its place on the screen)
		if (flyoutOpen)
		{
			PlaceFlyout();
		}
		if (toolsOpen)
		{
			PlaceTools();
		}
		if (infoOpen)
		{
			PlaceInfo();
		}
		// 2.0-b16: F after Look / Walk (runs after every Update, so after whichever plugin moved the focus point)
		CheckFocusKey();
		// 2.0-b20: driving node ring, when willRenderCanvases does not place it
		MarkerFallback();
		if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
		{
			return;
		}
		grab = false;
		orbitPending = false;
		if (gesture.Active || nodeGesture.Active || objGesture.Active || orbitGesture.Active || gazeGesture.Active || cameraGesture.Active)
		{
			FinishGesture();
		}
		if (ActiveButtonName != "")
		{
			if (objectDragged)
			{
				CreateUndo(dragRight && !ActiveIsMove());
			}
			ActiveButtonName = "";
			objectDragged = false;
			moveRotate = false;
			UnlockCursor();
		}
	}

	private static bool Typing()
	{
		try
		{
			if (GUIUtility.keyboardControl != 0)
			{
				return true;
			}
			EventSystem current = EventSystem.current;
			GameObject val = (((Object)(object)current != (Object)null) ? current.currentSelectedGameObject : null);
			if ((Object)(object)val != (Object)null)
			{
				InputField component = val.GetComponent<InputField>();
				if ((Object)(object)component != (Object)null && component.isFocused)
				{
					return true;
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private void SetVisible(bool visible)
	{
		IsVisible = visible;
		Remember(OpenKey, visible);
		if ((Object)(object)GUI != (Object)null)
		{
			((Component)GUI).gameObject.SetActive(IsVisible);
		}
		if ((Object)(object)MoveCtrlButtonImage != (Object)null)
		{
			((Graphic)MoveCtrlButtonImage).color = (IsVisible ? Color.green : Color.white);
		}
		if (!IsVisible && editMode)
		{
			SetEditMode(false);
		}
		if ((Object)(object)tray != (Object)null)
		{
			UpdateTrayVisible();
		}
		if (!IsVisible)
		{
			FinishGesture();
			if (fkManagerService != null)
			{
				fkManagerService.ClearExtras();
			}
			ClearIkExtras();
			RestoreRings();
			SetFlyout(false);
			SetTools(false);
			HideToast();
			CancelHelp();
			// 2.1: a dragged info window opens in its place again
			infoMoved = false;
			grab = false;
			middleButton = null;
		}
		else
		{
			ClampPanel();
			SetFlyout(FlyoutRemembered());
			SetTools(Remembered(ToolsKey));
		}
	}

	// hs1.6: the settings flyout opens again if it was open when the game was closed (the info window doesn't).
	private const string FlyoutKey = "MoveController.hs1.flyoutOpen";

	private static bool FlyoutRemembered()
	{
		try
		{
			return PlayerPrefs.GetInt(FlyoutKey, 0) == 1;
		}
		catch (Exception)
		{
			return false;
		}
	}

	// 2.0: other things remembered between sessions the same way (window open, tools menu open)
	private static bool Remembered(string key)
	{
		try
		{
			return PlayerPrefs.GetInt(key, 0) == 1;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void Remember(string key, bool on)
	{
		try
		{
			if (PlayerPrefs.GetInt(key, -1) != (on ? 1 : 0))
			{
				PlayerPrefs.SetInt(key, on ? 1 : 0);
				PlayerPrefs.Save();
			}
		}
		catch (Exception)
		{
		}
	}

	private static void RememberFlyout(bool open)
	{
		try
		{
			PlayerPrefs.SetInt(FlyoutKey, open ? 1 : 0);
			PlayerPrefs.Save();
		}
		catch (Exception)
		{
		}
	}

	// The IK nodes selected in the scene: the game's selected IK node(s) first, then the Shift+click ones.
	private void FindIkSelection()
	{
		ikSelected.Clear();
		ikChar.Clear();
		ikInfo.Clear();
		ikRot.Clear();
		ikFkBones.Clear();
		ikFkOwner = null;
		if (fkSelected || !Singleton<GuideObjectManager>.IsInstance())
		{
			ClearIkExtras();
			return;
		}
		GuideObject[] selectObjects = Singleton<GuideObjectManager>.Instance.selectObjects;
		if (selectObjects != null)
		{
			foreach (GuideObject val in selectObjects)
			{
				AddIk(val);
			}
		}
		if (ikSelected.Count == 0)
		{
			ClearIkExtras();
			return;
		}
		for (int num = ikExtras.Count - 1; num >= 0; num--)
		{
			GuideObject val2 = ikExtras[num];
			if ((Object)(object)val2 == (Object)null || ikSelected.Contains(val2) || !AddIk(val2))
			{
				ikExtras.RemoveAt(num);
			}
		}
		// AddIk above went backwards through the extras: put them back in the order they were added.
		List<GuideObject> list = new List<GuideObject>();
		list.Add(ikSelected[0]);
		for (int i = 1; i < ikSelected.Count; i++)
		{
			if (!ikExtras.Contains(ikSelected[i]))
			{
				list.Add(ikSelected[i]);
			}
		}
		foreach (GuideObject ikExtra in ikExtras)
		{
			list.Add(ikExtra);
			if (!ikExtra.isActive)
			{
				ikExtra.isActive = true;
			}
		}
		ikSelected.Clear();
		ikSelected.AddRange(list);
		foreach (GuideObject item in ikSelected)
		{
			OCIChar value;
			if (!ikChar.TryGetValue(item, out value))
			{
				continue;
			}
			if (!DragDollBridge.IsActive(value))
			{
				if (item.enableRot)
				{
					ikRot.Add(item);
				}
			}
			else
			{
				// 2.0-b15: DragDoll on: the FK bone behind the wrist / ankle sphere
				IKInfo value2;
				if ((ikFkOwner == null || ikFkOwner == value) && ikInfo.TryGetValue(item, out value2))
				{
					BoneInfo boneInfo = FkBoneFor(value, value2);
					if (boneInfo != null && !ikFkBones.Contains(boneInfo))
					{
						ikFkOwner = value;
						ikFkBones.Add(boneInfo);
					}
				}
			}
		}
	}

	// 2.0-b15: the FK bone an IK sphere moves: its bone, or the nearest bone above it that has an FK node. Only for
	// spheres that end a limb (hands and feet), not elbows, knees, shoulders or the body.
	private BoneInfo FkBoneFor(OCIChar chara, IKInfo info)
	{
		BoneInfo value;
		if (ikFkCache.TryGetValue(info, out value))
		{
			if (value == null || ((Object)(object)value.guideObject != (Object)null && value.boneInfo != null))
			{
				return value;
			}
			ikFkCache.Remove(info);
		}
		value = null;
		Transform val = (((Object)(object)info.boneObject != (Object)null) ? info.boneObject : info.targetObject);
		string text = (((Object)(object)val != (Object)null) ? ((Object)val).name.ToLowerInvariant() : "");
		if ((text.Contains("hand") || text.Contains("foot") || text.Contains("leg03") || text.Contains("ankle")) && chara.listBones != null)
		{
			Transform val2 = val;
			int num = 0;
			while ((Object)(object)val2 != (Object)null && value == null && num < 6)
			{
				foreach (BoneInfo listBone in chara.listBones)
				{
					if (listBone != null && listBone.boneInfo != null && (Object)(object)listBone.guideObject != (Object)null && (Object)(object)listBone.guideObject.transformTarget == (Object)(object)val2)
					{
						value = listBone;
						break;
					}
				}
				val2 = val2.parent;
				num++;
			}
		}
		ikFkCache[info] = value;
		if (value != null)
		{
			Debug.Log((object)("[MoveController] DragDoll sphere " + text + " turns FK bone " + ((Object)value.guideObject.transformTarget).name));
		}
		else if (text != "")
		{
			Debug.Log((object)("[MoveController] DragDoll sphere " + text + ": no FK bone for the rotate boxes"));
		}
		return value;
	}

	private bool AddIk(GuideObject g)
	{
		if ((Object)(object)g == (Object)null || ikSelected.Contains(g))
		{
			return false;
		}
		OCIChar chara;
		IKInfo info;
		if (!FindIk(g, out chara, out info))
		{
			return false;
		}
		ikSelected.Add(g);
		ikChar[g] = chara;
		ikInfo[g] = info;
		return true;
	}

	// Is this node an IK node of a character in the scene?
	private static bool FindIk(GuideObject g, out OCIChar chara, out IKInfo info)
	{
		chara = null;
		info = null;
		if ((Object)(object)g == (Object)null || !Singleton<global::Studio.Studio>.IsInstance())
		{
			return false;
		}
		foreach (ObjectCtrlInfo value in Singleton<global::Studio.Studio>.Instance.dicObjectCtrl.Values)
		{
			OCIChar val = value as OCIChar;
			if (val == null || val.listIKTarget == null)
			{
				continue;
			}
			foreach (IKInfo item in val.listIKTarget)
			{
				if (item != null && (Object)(object)item.guideObject == (Object)(object)g)
				{
					chara = val;
					info = item;
					return true;
				}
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
		return selectObjects != null && Array.IndexOf(selectObjects, g) >= 0;
	}

	private void ClearIkExtras()
	{
		if (ikExtras.Count == 0)
		{
			return;
		}
		foreach (GuideObject ikExtra in ikExtras)
		{
			if ((Object)(object)ikExtra != (Object)null && ikExtra.isActive && !GameSelected(ikExtra))
			{
				ikExtra.isActive = false;
			}
		}
		ikExtras.Clear();
	}

	// The name used to find the left/right partner of an IK node: the bone it moves (cf_J_Hand_L ...).
	private string IkName(GuideObject g)
	{
		IKInfo value;
		if (ikInfo.TryGetValue(g, out value) && value != null && (Object)(object)value.boneObject != (Object)null)
		{
			return ((Object)value.boneObject).name;
		}
		return ((Object)(object)g.transformTarget != (Object)null) ? ((Object)g.transformTarget).name : null;
	}

	private Transform IkRoot(GuideObject g)
	{
		OCIChar value;
		if (ikChar.TryGetValue(g, out value) && value != null && (Object)(object)((ObjectCtrlInfo)value).guideObject != (Object)null)
		{
			return ((ObjectCtrlInfo)value).guideObject.transformTarget;
		}
		return null;
	}

	private List<NodeGesture.Target> MoveTargets(bool partsOnly)
	{
		List<NodeGesture.Target> list = new List<NodeGesture.Target>();
		if (partSelected)
		{
			object obj = HspeBridge.Editor(fkManagerService.Owner);
			if (obj == null)
			{
				HspeBridge.Warn("HSPE is not ready on this item yet");
				return list;
			}
			foreach (BoneInfo activeBoneInfo in fkManagerService.getActiveBoneInfos())
			{
				if ((Object)(object)activeBoneInfo.guideObject != (Object)null && (Object)(object)activeBoneInfo.guideObject.transformTarget != (Object)null)
				{
					NodeGesture.Target target = new NodeGesture.Target();
					target.part = activeBoneInfo.guideObject.transformTarget;
					target.editor = obj;
					list.Add(target);
				}
			}
		}
		else if (!partsOnly)
		{
			foreach (GuideObject item in ikSelected)
			{
				NodeGesture.Target target2 = new NodeGesture.Target();
				target2.ik = item;
				target2.name = IkName(item);
				target2.root = IkRoot(item);
				list.Add(target2);
			}
		}
		return list;
	}

	private bool PointerOverWindow()
	{
		if ((Object)(object)GUI == (Object)null || !((Component)GUI).gameObject.activeInHierarchy)
		{
			return false;
		}
		// 2.1: while a button to explain is being picked, every click is ours
		if (HelpTakesMouse)
		{
			return true;
		}
		Vector2 val = (Vector2)Input.mousePosition;
		if ((Object)(object)movePanel != (Object)null && Contains(movePanel, val))
		{
			return true;
		}
		if (flyoutOpen && (Object)(object)flyout != (Object)null && Contains(flyout, val))
		{
			return true;
		}
		if (infoOpen && (Object)(object)info != (Object)null && Contains(info, val))
		{
			return true;
		}
		if (toolsOpen && (Object)(object)tools != (Object)null && Contains(tools, val))
		{
			return true;
		}
		if ((Object)(object)orbitMenu != (Object)null && ((Component)orbitMenu).gameObject.activeSelf && Contains(orbitMenu, val))
		{
			return true;
		}
		if ((Object)(object)lookMenu != (Object)null && ((Component)lookMenu).gameObject.activeSelf && Contains(lookMenu, val))
		{
			return true;
		}
		return false;
	}

	private bool Contains(RectTransform rt, Vector2 screen)
	{
		Camera val = (((int)GUI.renderMode == 0) ? null : GUI.worldCamera);
		return RectTransformUtility.RectangleContainsScreenPoint(rt, screen, val);
	}

	// ---- hs1.6: Shift+click on a selected node that hits no ring or arrow ----
	// A selected node shows its rings (or arrows) and hides its centre sphere, so a Shift+click on the node
	// itself hits nothing. Such a click takes the nearest selected node (on screen, within reach) out of the
	// selection. It is looked at one frame later, so a click that a ring, arrow or node did handle is skipped.

	private bool shiftPressed;

	private Vector2 shiftPressPos;

	private int shiftClickFrame = -1;

	private Vector2 shiftClickPos;

	// the frame in which a ring, arrow or node handled a Shift+click
	private int nodeClickFrame = -1;

	private void MarkNodeClick()
	{
		nodeClickFrame = Time.frameCount;
	}

	private void ShiftClickCheck()
	{
		// 2.0-b7: a plain click (no ring, arrow or node hit) near a selected node makes it the driving node
		if (plainClickFrame >= 0 && Time.frameCount > plainClickFrame)
		{
			if (nodeClickFrame < plainPressFrame)
			{
				SwitchDriverNear(plainClickPos);
			}
			plainClickFrame = -1;
		}
		if (Input.GetMouseButtonDown(0))
		{
			bool flag0 = Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303) || Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305) || AltHeld();
			plainPressed = !flag0 && !PointerOverWindow() && !Busy && !OverOtherUI();
			plainPressFrame = Time.frameCount;
			plainClickPos = (Vector2)Input.mousePosition;
		}
		if (Input.GetMouseButtonUp(0) && plainPressed)
		{
			plainPressed = false;
			if (((Vector2)Input.mousePosition - plainClickPos).magnitude <= (float)Hs1Settings.ClickSlop)
			{
				plainClickFrame = Time.frameCount;
			}
		}
		if (shiftClickFrame >= 0 && Time.frameCount > shiftClickFrame)
		{
			if (nodeClickFrame < shiftClickFrame)
			{
				RemoveNearest(shiftClickPos);
			}
			shiftClickFrame = -1;
		}
		bool flag = Input.GetKey((KeyCode)304) || Input.GetKey((KeyCode)303);
		bool flag2 = Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305);
		Vector2 val = (Vector2)Input.mousePosition;
		if (Input.GetMouseButtonDown(0))
		{
			shiftPressed = flag && !flag2 && !PointerOverWindow() && !Busy;
			shiftPressPos = val;
		}
		if (Input.GetMouseButtonUp(0) && shiftPressed)
		{
			shiftPressed = false;
			if (flag && (val - shiftPressPos).magnitude <= (float)Hs1Settings.ClickSlop)
			{
				shiftClickFrame = Time.frameCount;
				shiftClickPos = val;
			}
		}
	}

	private void RemoveNearest(Vector2 screen)
	{
		Camera main = Camera.main;
		if ((Object)(object)main == (Object)null || Busy)
		{
			return;
		}
		List<GuideObject> list = new List<GuideObject>();
		if (fkSelected)
		{
			if (fkManagerService.SelectedCount() < 2)
			{
				return;
			}
			foreach (BoneInfo activeBoneInfo in fkManagerService.getActiveBoneInfos())
			{
				list.Add(activeBoneInfo.guideObject);
			}
		}
		else
		{
			if (ikSelected.Count < 2)
			{
				return;
			}
			list.AddRange(ikSelected);
		}
		float num = Mathf.Max(16f, 28f * (float)Screen.height / 1080f);
		GuideObject guideObject = null;
		foreach (GuideObject item in list)
		{
			if ((Object)(object)item == (Object)null || (Object)(object)item.transformTarget == (Object)null)
			{
				continue;
			}
			Vector3 val = main.WorldToScreenPoint(item.transformTarget.position);
			if (!(val.z <= 0f))
			{
				float magnitude = (new Vector2(val.x, val.y) - screen).magnitude;
				if (magnitude < num)
				{
					num = magnitude;
					guideObject = item;
				}
			}
		}
		if ((Object)(object)guideObject == (Object)null)
		{
			return;
		}
		if (fkSelected)
		{
			fkManagerService.RemoveFromSet(guideObject);
		}
		else
		{
			RemoveIk(guideObject);
		}
		Debug.Log((object)("[MoveController] Shift+click near selected node " + NodeName(guideObject) + ": taken out"));
	}

	// ---- Shift+click on FK nodes (called from Hs1Patches) ----

	internal void OnPlainNodeClick()
	{
		MarkNodeClick();
		if (fkManagerService != null)
		{
			fkManagerService.ClearExtras();
		}
		ClearIkExtras();
	}

	// Shift+click on a node: FK bone selected = add/remove that bone; IK node selected = add/remove that IK node.
	internal bool OnShiftNodeClick(GuideObject guide)
	{
		MarkNodeClick();
		if (fkManagerService == null || Busy)
		{
			return false;
		}
		if (fkSelected)
		{
			return fkManagerService.ToggleBone(guide);
		}
		if (ikSelected.Count == 0 || (Object)(object)guide == (Object)null)
		{
			return false;
		}
		OCIChar chara;
		IKInfo info;
		if (!FindIk(guide, out chara, out info))
		{
			return false;
		}
		if (ikExtras.Contains(guide))
		{
			RemoveIk(guide);
		}
		else if (!GameSelected(guide))
		{
			ikExtras.Add(guide);
			guide.isActive = true;
		}
		else
		{
			RemoveIk(guide);
		}
		return true;
	}

	// hs1.3: a press on a ring or arrow of a selected node that is not the game's selected node makes it the
	// game's selected node (the selection stays), so the game turns/moves the node that was grabbed.
	internal void OnHandlePress(GuideObject guide)
	{
		MarkNodeClick();
		if (Busy || fkManagerService == null || (Object)(object)guide == (Object)null || GameSelected(guide))
		{
			return;
		}
		if (fkSelected)
		{
			if (fkManagerService.InSetGuide(guide))
			{
				fkManagerService.SwitchActive(guide);
			}
		}
		else if (ikExtras.Contains(guide))
		{
			GuideObject selectObject = Singleton<GuideObjectManager>.Instance.selectObject;
			ikExtras.Remove(guide);
			if ((Object)(object)selectObject != (Object)null && ikSelected.Contains(selectObject) && !ikExtras.Contains(selectObject))
			{
				ikExtras.Insert(0, selectObject);
			}
			Singleton<GuideObjectManager>.Instance.selectObject = guide;
			foreach (GuideObject ikExtra in ikExtras)
			{
				if ((Object)(object)ikExtra != (Object)null && !ikExtra.isActive)
				{
					ikExtra.isActive = true;
				}
			}
		}
	}

	// hs1.3: a click (no drag) on a ring or arrow of a selected node: plain = only that node stays selected,
	// Shift = that node leaves the selection.
	internal void OnHandleClick(GuideObject guide, bool shift)
	{
		MarkNodeClick();
		if (Busy || fkManagerService == null || (Object)(object)guide == (Object)null)
		{
			return;
		}
		if (fkSelected)
		{
			if (fkManagerService.InSetGuide(guide))
			{
				if (shift)
				{
					MarkNodeClick();
					bool flag = fkManagerService.RemoveFromSet(guide);
					Debug.Log((object)("[MoveController] Shift+click on selected bone " + NodeName(guide) + (flag ? ": taken out" : ": kept (last bone)")));
				}
				else
				{
					fkManagerService.SelectOnly();
				}
			}
			else
			{
				Debug.Log((object)("[MoveController] click on bone " + NodeName(guide) + ": not in the selection"));
			}
		}
		else if (ikExtras.Contains(guide) || ikSelected.Contains(guide))
		{
			if (shift)
			{
				MarkNodeClick();
				RemoveIk(guide);
			}
			else
			{
				ClearIkExtras();
			}
		}
	}

	private static string NodeName(GuideObject g)
	{
		return ((Object)(object)g != (Object)null && (Object)(object)g.transformTarget != (Object)null) ? ((Object)g.transformTarget).name : "?";
	}

	// Takes an IK node out of the selection; when it is the game's selected node, the next one is selected.
	private void RemoveIk(GuideObject guide)
	{
		if (ikExtras.Remove(guide))
		{
			if (guide.isActive && !GameSelected(guide))
			{
				guide.isActive = false;
			}
		}
		else if (ikExtras.Count > 0)
		{
			GuideObject guideObject = ikExtras[0];
			ikExtras.RemoveAt(0);
			Singleton<GuideObjectManager>.Instance.selectObject = guideObject;
			foreach (GuideObject ikExtra in ikExtras)
			{
				if ((Object)(object)ikExtra != (Object)null && !ikExtra.isActive)
				{
					ikExtra.isActive = true;
				}
			}
		}
	}

	internal bool IsFkGuide(GuideObject g)
	{
		return fkManagerService != null && fkManagerService.IsFkGuide(g);
	}

	// ---- Joint hinge hides the rotation rings a hinge joint cannot use ----

	// hs1.5: every selected hinge bone (not only the game's selected one) shows only the ring it can turn on.
	private void UpdateHingeRings()
	{
		Dictionary<GuideObject, bool[]> dictionary = new Dictionary<GuideObject, bool[]>();
		if (IsVisible && Hs1Settings.HingeLock && fkSelected && fkManagerService != null)
		{
			foreach (BoneInfo activeBoneInfo in fkManagerService.getActiveBoneInfos())
			{
				GuideObject guideObject = activeBoneInfo.guideObject;
				if (!((Object)(object)guideObject == (Object)null) && !((Object)(object)guideObject.transformTarget == (Object)null))
				{
					Hinge.Kind kind = Hinge.Of(guideObject.transformTarget);
					if (kind != Hinge.Kind.None)
					{
						dictionary[guideObject] = Hinge.Allowed(kind);
					}
				}
			}
		}
		foreach (KeyValuePair<GuideObject, bool[]> ringGuide in ringGuides)
		{
			if ((Object)(object)ringGuide.Key != (Object)null && !dictionary.ContainsKey(ringGuide.Key))
			{
				SetRings(ringGuide.Key, null);
			}
		}
		foreach (KeyValuePair<GuideObject, bool[]> item in dictionary)
		{
			SetRings(item.Key, item.Value);
		}
		ringGuides = dictionary;
	}

	private void RestoreRings()
	{
		foreach (KeyValuePair<GuideObject, bool[]> ringGuide in ringGuides)
		{
			if ((Object)(object)ringGuide.Key != (Object)null)
			{
				SetRings(ringGuide.Key, null);
			}
		}
		ringGuides = new Dictionary<GuideObject, bool[]>();
	}

	private static void SetRings(GuideObject g, bool[] allowed)
	{
		Transform val = ((Component)g).transform.Find("rotation");
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		for (int i = 0; i < val.childCount; i++)
		{
			Transform child = val.GetChild(i);
			string text = ((Object)child).name.ToLowerInvariant();
			bool flag = true;
			if (allowed != null)
			{
				if (text == "x")
				{
					flag = allowed[0];
				}
				else if (text == "y")
				{
					flag = allowed[1];
				}
				else if (text == "z")
				{
					flag = allowed[2];
				}
			}
			if (((Component)child).gameObject.activeSelf != flag)
			{
				((Component)child).gameObject.SetActive(flag);
			}
		}
	}

	// ---- mouse and keys ----

	private Vector2 getMouseInput()
	{
		return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
	}

	// This frame's mouse movement with the Ctrl (slower) / Shift (faster) speed applied.
	private Vector2 ScaledMouse()
	{
		return getMouseInput() * Hs1Settings.SpeedMultiplier();
	}

	private static bool ShiftHeld()
	{
		return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
	}

	private static bool AltHeld()
	{
		return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
	}

	// The cursor lock MoveController uses while dragging a box. The camera's cursor lock flag is always put back
	// to on afterwards (another plugin leaving it off is what disables camera mouse control).
	private void LockCursor()
	{
		if (!cursorLocked)
		{
			cursorLocked = true;
			if (Singleton<global::Studio.Studio>.IsInstance() && (Object)(object)Singleton<global::Studio.Studio>.Instance.cameraCtrl != (Object)null)
			{
				Singleton<global::Studio.Studio>.Instance.cameraCtrl.isCursorLock = false;
			}
			if (Singleton<GameCursor>.IsInstance())
			{
				Singleton<GameCursor>.Instance.SetCursorLock(true);
			}
		}
	}

	private void UnlockCursor()
	{
		if (cursorLocked)
		{
			cursorLocked = false;
			if (Singleton<global::Studio.Studio>.IsInstance() && (Object)(object)Singleton<global::Studio.Studio>.Instance.cameraCtrl != (Object)null)
			{
				Singleton<global::Studio.Studio>.Instance.cameraCtrl.isCursorLock = true;
			}
			if (Singleton<GameCursor>.IsInstance())
			{
				Singleton<GameCursor>.Instance.SetCursorLock(false);
			}
		}
	}

	// ---- object move / rotate / anim boxes ----

	private bool ActiveIsMove()
	{
		return ActiveButtonName.Equals(MOVE_XZ) || ActiveButtonName.Equals(MOVE_Y);
	}

	private void moveSelected(bool rightButton)
	{
		Vector2 val = ScaledMouse();
		if (moveRotate)
		{
			moveObjectService.RotateObj(AllSelected, Vector3.Scale(new Vector3(val.x, val.x, val.x), MoveRotateMask()));
		}
		else if (ActiveIsMove())
		{
			Vector3 moveAmount;
			if (ActiveButtonName.Equals(MOVE_XZ) && screenPlaneMove)
			{
				// Alt+drag on Move XZ: move in the screen plane, like the game's own move handle.
				Transform transform = ((Component)Camera.main).transform;
				moveAmount = transform.right * val.x + transform.up * val.y;
			}
			else
			{
				moveAmount = ((!ActiveButtonName.Equals(MOVE_XZ)) ? mapInputToAxis(new Vector3(val.x, val.y, val.y)) : (getCameraQuaternion() * mapInputToAxis(new Vector3(val.x, val.y, val.y))));
				// 2.2-b10: Space: only the world X (left-drag) or Z (right-drag) part of the move
				if (moveAxisOnly == 1)
				{
					moveAmount = new Vector3(moveAmount.x, 0f, 0f);
				}
				else if (moveAxisOnly == 2)
				{
					moveAmount = new Vector3(0f, 0f, moveAmount.z);
				}
			}
			moveObjectService.MoveObj(AllSelected, moveAmount);
		}
		else if (rightButton)
		{
			moveObjectService.RotateRelative(AllSelected, mapInputToAxis(new Vector3(val.x, val.x, val.x)));
		}
		else
		{
			moveObjectService.RotateObj(AllSelected, mapInputToAxis(new Vector3(val.x, val.x, val.x)));
		}
	}

	// 2.2: the Rotate box a right-drag on Move XZ / Move Y works like (the same masks as Rotate X / Y / Z).
	private Vector3 MoveRotateMask()
	{
		if (ActiveButtonName.Equals(MOVE_Y))
		{
			return new Vector3(0f, -1f, 0f);
		}
		return moveRotateZ ? new Vector3(0f, 0f, -1f) : new Vector3(1f, 0f, 0f);
	}

	private Vector3 mapInputToAxis(Vector3 input)
	{
		return Vector3.Scale(input, InputButtonMasks[ActiveButtonName]);
	}

	private Quaternion getCameraQuaternion()
	{
		Vector3 eulerAngles = ((Component)Camera.main).transform.rotation.eulerAngles;
		eulerAngles.x = 0f;
		eulerAngles.z = 0f;
		return Quaternion.Euler(eulerAngles);
	}

	private void CreateUndo(bool relativeRotation)
	{
		if (moveRotate)
		{
			undoRedoService.createUndoForRotation(AllSelected);
		}
		else if (ActiveIsMove())
		{
			undoRedoService.CreateUndoForMove(AllSelected);
		}
		else if (relativeRotation)
		{
			undoRedoService.createUndoForRelativeRotation(AllSelected);
		}
		else
		{
			undoRedoService.createUndoForRotation(AllSelected);
		}
	}

	private static Entry NewEntry(EventTriggerType type, UnityAction<BaseEventData> action)
	{
		Entry entry = new Entry();
		entry.eventID = type;
		entry.callback.AddListener(action);
		return entry;
	}

	private static EventTrigger TriggerOf(Button button)
	{
		EventTrigger eventTrigger = ((Component)button).gameObject.GetComponent<EventTrigger>();
		if ((Object)(object)eventTrigger == (Object)null)
		{
			eventTrigger = ((Component)button).gameObject.AddComponent<EventTrigger>();
		}
		return eventTrigger;
	}

	private Button InitMoveButton(Button MoveButton)
	{
		EventTrigger eventTrigger = TriggerOf(MoveButton);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (((Selectable)MoveButton).interactable && !Busy && (int)pointerEventData.button != 2)
			{
				pointerEventData.useDragThreshold = false;
				string name = ((Object)MoveButton).name;
				// 2.2-b10: Ctrl+drag on a grey Rotate box: all selected orbit the crosshair; Alt+drag: Orbit (around
				// the first one, or the pinned pivot) - both on that box's world axis, turning along
				if (name != MOVE_XZ && name != MOVE_Y && (CtrlHeld() || AltHeld()))
				{
					bool flag = CtrlHeld();
					Vector3 val0 = InputButtonMasks[name];
					int num0 = ((val0.x != 0f) ? 0 : ((val0.y != 0f) ? 1 : 2));
					rotOrbitSign = ((val0.x + val0.y + val0.z < 0f) ? (-1f) : 1f);
					Vector3 val1 = ((num0 == 0) ? Vector3.right : ((num0 == 1) ? Vector3.up : Vector3.forward));
					if (orbitGesture.Begin(AllSelected, flag ? null : orbitPin, true, num0, false, flag, CrosshairPos(), val1))
					{
						gestureButton = MoveButton;
						gestureInput = pointerEventData.button;
						LockCursor();
						pressColor(MoveButton);
					}
					return;
				}
				ActiveButtonName = name;
				objectDragged = false;
				screenPlaneMove = !Hs1Settings.LegacyControls && AltHeld();
				LockCursor();
				dragRight = (int)pointerEventData.button == 1;
				moveAxisOnly = ((name == MOVE_XZ && Input.GetKey(KeyCode.Space)) ? (dragRight ? 2 : 1) : 0);
				moveRotate = dragRight && ActiveIsMove() && moveAxisOnly == 0;
				moveRotateZ = moveRotate && name == MOVE_XZ && AltHeld();
				if (moveRotate)
				{
					screenPlaneMove = false;
				}
				if (!ActiveIsMove() || moveRotate)
				{
					// 2.0: a right-drag also moves the objects (around the first one), so both are kept for undo
					undoRedoService.StoreOldRotation(AllSelected);
					undoRedoService.StoreOldPositions(AllSelected);
				}
				else
				{
					undoRedoService.StoreOldPositions(AllSelected);
				}
				pressColor(MoveButton);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			if (orbitGesture.Active && (Object)(object)gestureButton == (Object)(object)MoveButton && ((PointerEventData)data).button == gestureInput)
			{
				// Ctrl orbits around the crosshair here, so it doesn't slow the drag down
				Vector2 val2 = ScaledMouse() * rotOrbitSign;
				if (CtrlHeld() && !Hs1Settings.LegacyControls && Hs1Settings.SlowSpeed > 0.001f)
				{
					val2 /= Hs1Settings.SlowSpeed;
				}
				orbitGesture.Update(val2, moveObjectService.RotationSpeed);
			}
			else if (((Selectable)MoveButton).interactable && ActiveButtonName == ((Object)MoveButton).name)
			{
				objectDragged = true;
				moveSelected(dragRight && !ActiveIsMove());
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if (orbitGesture.Active && (Object)(object)gestureButton == (Object)(object)MoveButton && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
			if (ActiveButtonName == ((Object)MoveButton).name && (int)((PointerEventData)data).button != 2)
			{
				if (objectDragged)
				{
					CreateUndo(dragRight && !ActiveIsMove());
				}
				ActiveButtonName = "";
				objectDragged = false;
				moveRotate = false;
				UnlockCursor();
			}
			liftColor(MoveButton);
		}));
		// 2.0: middle-click released inside the box = reset on the world's axes (see ResetWorld)
		AddMiddleClick(eventTrigger, MoveButton, delegate
		{
			ResetWorld(MoveButton);
		});
		return MoveButton;
	}

	// 2.0: middle-click on the grey boxes, for all selected characters / items: Move XZ puts them at world X = Z = 0,
	// Move Y at world Y = 0 (the floor); Rotate X / Y / Z sets that angle of their world rotation to 0. One undo step.
	private void ResetWorld(Button button)
	{
		if (Busy || AllSelected.Count == 0)
		{
			return;
		}
		string name = ((Object)button).name;
		undoRedoService.StoreOldRotation(AllSelected);
		undoRedoService.StoreOldPositions(AllSelected);
		if (name.Equals(MOVE_XZ))
		{
			moveObjectService.ResetWorldPosition(AllSelected, true);
		}
		else if (name.Equals(MOVE_Y))
		{
			moveObjectService.ResetWorldPosition(AllSelected, false);
		}
		else
		{
			Vector3 val;
			if (!InputButtonMasks.TryGetValue(name, out val))
			{
				return;
			}
			moveObjectService.ResetWorldRotation(AllSelected, (val.x != 0f) ? 0 : ((val.y != 0f) ? 1 : 2));
		}
		undoRedoService.createUndoForRelativeRotation(AllSelected);
	}

	// ---- rotate row: Free Rotate and FK X/Y/Z (axisIndex -1 = Free Rotate) ----
	//  Works on the selected FK bones, or (hs1.3) the selected IK nodes that can be rotated, or (Free Rotate only)
	//  the selected characters/items when no node is selected. Mirror rotate (checkbox, Alt turns it round for
	//  one drag): left/right partner bones turn the mirrored way.
	//  New style:    axis box: left-drag = around that axis; right-drag = same, children keep their direction.
	//                Free Rotate: left-drag = free turn with the camera's axes, children keep their direction;
	//                right-drag = roll around the view direction (children turn along).
	//                Ctrl = slower, Shift = faster. Middle-click released inside the box = reset
	//                (that axis / all axes), Shift+middle = reset keeping the children's direction.
	//  Legacy style: axis box: left-drag = around that axis; right-drag = free turn + counter-rotation;
	//                Shift+right-drag = roll + counter-rotation. Free Rotate: left = free turn, right = free turn +
	//                counter-rotation, Shift = roll. Middle-click resets on press. No speed keys.
	private Button InitFkButton(Button button, int axisIndex)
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
			bool flag = (int)pointerEventData.button == 1;
			bool flag2 = ShiftHeld();
			FkDragMode mode;
			bool counterRotate;
			if (Hs1Settings.LegacyControls)
			{
				if (axisIndex < 0)
				{
					mode = (flag2 ? FkDragMode.Roll : FkDragMode.Free);
					counterRotate = flag;
				}
				else if (flag)
				{
					mode = (flag2 ? FkDragMode.Roll : FkDragMode.Free);
					counterRotate = true;
				}
				else
				{
					mode = FkDragMode.Local;
					counterRotate = false;
				}
			}
			else if (axisIndex < 0)
			{
				// hs1.5: as in the legacy style (left = free turn, right = free turn with children keeping their
				// direction), with Alt for the roll in the screen plane (Shift is the speed key here)
				mode = (AltHeld() ? FkDragMode.Roll : FkDragMode.Free);
				counterRotate = flag;
			}
			else
			{
				mode = FkDragMode.Local;
				counterRotate = flag;
			}
			if (BeginRotate(mode, axisIndex, -1f, counterRotate, Hs1Settings.MirrorNow()))
			{
				gestureButton = button;
				gestureInput = pointerEventData.button;
				LockCursor();
				pressColor(button);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			if (gesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				gesture.Update(ScaledMouse(), moveObjectService.RotationSpeed);
			}
		}));
		AddMiddleClick(eventTrigger, button, delegate
		{
			ResetFk(axisIndex, ShiftHeld());
		});
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if ((gesture.Active || nodeGesture.Active || objGesture.Active || gazeGesture.Active) && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
		}));
		return button;
	}

	// Starts a rotate action on whatever the rotate boxes work on now (see above).
	private bool BeginRotate(FkDragMode mode, int axisIndex, float sign, bool counterRotate, bool mirror)
	{
		List<RotItem> list = new List<RotItem>();
		if (fkSelected)
		{
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				list.Add(RotItem.Of(orderedBoneInfo));
			}
			ObjectCtrlInfo owner = fkManagerService.Owner;
			Transform mirrorRoot = ((owner != null && (Object)(object)owner.guideObject != (Object)null) ? owner.guideObject.transformTarget : null);
			dragMirror = mirror;
			return gesture.Begin(list, fkManagerService.AllBones, owner, mode, Mathf.Max(0, axisIndex), sign, counterRotate, mirror, mirrorRoot);
		}
		if (rotIk)
		{
			foreach (GuideObject item in ikRot)
			{
				list.Add(RotItem.Of(item, IkName(item)));
			}
			// 2.0-b15: and the FK bones behind DragDoll's wrist / ankle spheres (their children can keep their
			// direction like on the FK boxes)
			foreach (BoneInfo ikFkBone in ikFkBones)
			{
				list.Add(RotItem.Of(ikFkBone));
			}
			dragMirror = mirror;
			Transform mirrorRoot2 = ((ikRot.Count > 0) ? IkRoot(ikRot[0]) : ((ikFkOwner != null && (Object)(object)((ObjectCtrlInfo)ikFkOwner).guideObject != (Object)null) ? ((ObjectCtrlInfo)ikFkOwner).guideObject.transformTarget : null));
			return gesture.Begin(list, (ikFkOwner != null) ? ikFkOwner.listBones : null, ikFkOwner, mode, Mathf.Max(0, axisIndex), sign, counterRotate && ikFkBones.Count > 0, mirror, mirrorRoot2);
		}
		if (objectsOnly)
		{
			foreach (ObjectCtrlInfo item2 in AllSelected)
			{
				if ((Object)(object)item2.guideObject != (Object)null && (Object)(object)item2.guideObject.transformTarget != (Object)null)
				{
					list.Add(RotItem.Of(item2.guideObject, null));
				}
			}
			dragMirror = false;
			return gesture.Begin(list, null, null, mode, Mathf.Max(0, axisIndex), sign, false, false, null);
		}
		return false;
	}

	// Rotation reset of the selected FK bones (or rotatable IK nodes): axisIndex -1 = all axes.
	// keepChildren = children keep direction. Free Rotate with only characters/items selected: their rotation.
	private void ResetFk(int axisIndex, bool keepChildren)
	{
		if (Busy)
		{
			return;
		}
		if (objectsOnly && axisIndex < 0)
		{
			ResetObjectRotation();
		}
		else if ((fkSelected || rotIk || objectsOnly) && BeginRotate(FkDragMode.Local, 0, 1f, keepChildren, false))
		{
			gesture.Reset(axisIndex);
			gesture.End();
		}
	}

	// ---- move row: Move XZ (axisIndex -1) and IK X/Y/Z: IK nodes, or item parts through HSPE ----
	//  Drag = move; on Move XZ, right-drag = move in the screen plane. Ctrl/Shift = speed.
	//  hs1.3: IK nodes move at half the old speed x ikMoveSpeed; mirror (checkbox, Alt turns it round for one
	//  drag) moves left/right partner IK nodes the mirrored way.
	//  Item parts: middle-click released inside the box = put that axis (Move XZ: X and Z) back.
	private Button InitNodeButton(Button button, int axisIndex)
	{
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (((Selectable)button).interactable && !Busy && (int)pointerEventData.button != 2)
			{
				pointerEventData.useDragThreshold = false;
				if ((Object)(object)gazeGuide != (Object)null)
				{
					// 2.0-b10: the gaze point, on the world's axes
					if (gazeGesture.Begin(gazeGuide, axisIndex))
					{
						gestureButton = button;
						gestureInput = pointerEventData.button;
						LockCursor();
						pressColor(button);
					}
					return;
				}
				if (objectsOnly)
				{
					// 2.0-b2: whole characters / items along their own axes (Move XZ: their own ground plane)
					if (objGesture.Begin(AllSelected, false, axisIndex))
					{
						gestureButton = button;
						gestureInput = pointerEventData.button;
						LockCursor();
						pressColor(button);
					}
					return;
				}
				int axis = ((axisIndex >= 0) ? axisIndex : ((((int)pointerEventData.button == 1) || (!Hs1Settings.LegacyControls && AltHeld())) ? (-2) : (-1)));
				dragMirror = Hs1Settings.MirrorNow();
				if (nodeGesture.Begin(MoveTargets(false), axis, dragMirror))
				{
					gestureButton = button;
					gestureInput = pointerEventData.button;
					LockCursor();
					pressColor(button);
				}
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			if (objGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				objGesture.Update(ScaledMouse(), moveObjectService.MoveSpeed);
			}
			if (gazeGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				gazeGesture.Update(ScaledMouse(), moveObjectService.MoveSpeed * 0.5f);
			}
			if (nodeGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				nodeGesture.Update(ScaledMouse(), moveObjectService.MoveSpeed, moveObjectService.MoveSpeed * 0.25f * Hs1Settings.IkMoveSpeed);
			}
		}));
		AddMiddleClick(eventTrigger, button, delegate
		{
			if (objectsOnly)
			{
				ResetObjects(false, axisIndex);
			}
			else
			{
				ResetParts(axisIndex);
			}
		});
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if ((gesture.Active || nodeGesture.Active || objGesture.Active || gazeGesture.Active) && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
		}));
		return button;
	}

	// ---- 2.0-b2: Scale row: Scale XYZ (axisIndex -1, all axes together) and Scale X/Y/Z (own axes) ----
	//  Whole characters / items only. Drag right = bigger. Left-drag: objects parented to them scale along
	//  (2.0-b3); right-drag: only the selected ones. Middle-click released inside the box = that axis
	//  (Scale XYZ: all) back to 1, parented objects by the same ratio (2.0-b6); Alt+middle-click = only the selected.
	private Button InitScaleButton(Button button, int axisIndex)
	{
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (((Selectable)button).interactable && !Busy && (int)pointerEventData.button != 2 && objectsOnly)
			{
				pointerEventData.useDragThreshold = false;
				if (objGesture.Begin(AllSelected, true, axisIndex, (int)pointerEventData.button == 0))
				{
					gestureButton = button;
					gestureInput = pointerEventData.button;
					LockCursor();
					pressColor(button);
				}
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			if (objGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				objGesture.Update(ScaledMouse(), moveObjectService.MoveSpeed);
			}
		}));
		AddMiddleClick(eventTrigger, button, delegate
		{
			ResetObjects(true, axisIndex);
		});
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if (objGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
		}));
		return button;
	}

	// Middle-click on the Move row (scale = false) or Scale row (scale = true) with whole objects selected.
	private void ResetObjects(bool scale, int axisIndex)
	{
		if (!objectsOnly || Busy)
		{
			return;
		}
		// 2.0-b6: scale reset also resets the objects parented to them (same ratio); Alt+middle-click: only the selected
		if (objGesture.Begin(AllSelected, scale, axisIndex, scale && !AltHeld()))
		{
			objGesture.Reset();
			NodeGesture.Push(objGesture.Finish());
		}
	}

	// which: 0/1/2 = that axis, -1 = X and Z, -3 = all axes. Item parts only (an IK node has no "original").
	private ICommand ResetPartsCommand(int which)
	{
		if (!partSelected || Busy)
		{
			return null;
		}
		if (!nodeGesture.Begin(MoveTargets(true), 0))
		{
			return null;
		}
		nodeGesture.Reset(which);
		return nodeGesture.Finish();
	}

	private void ResetParts(int which)
	{
		NodeGesture.Push(ResetPartsCommand(which));
	}

	// Middle-click: new style = acts when released inside the same box (moving away first cancels it);
	// legacy style = acts on press.
	private void AddMiddleClick(EventTrigger trigger, Button button, Action action)
	{
		trigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 2 && ((Selectable)button).interactable && !Busy)
			{
				if (Hs1Settings.LegacyControls)
				{
					middleButton = null;
					action();
				}
				else
				{
					middleButton = button;
					pressColor(button);
				}
			}
		}));
		trigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if ((int)pointerEventData.button == 2 && (Object)(object)middleButton == (Object)(object)button)
			{
				middleButton = null;
				liftColor(button);
				if (((Selectable)button).interactable && Contains((RectTransform)((Component)button).transform, pointerEventData.position))
				{
					action();
				}
			}
		}));
	}

	private void FinishGesture()
	{
		if (gesture.Active)
		{
			gesture.End();
		}
		if (nodeGesture.Active)
		{
			NodeGesture.Push(nodeGesture.Finish());
		}
		if (objGesture.Active)
		{
			NodeGesture.Push(objGesture.Finish());
		}
		if (orbitGesture.Active)
		{
			NodeGesture.Push(orbitGesture.Finish());
		}
		if (gazeGesture.Active)
		{
			NodeGesture.Push(gazeGesture.Finish());
		}
		if (cameraGesture.Active)
		{
			cameraGesture.End();
		}
		orbitPending = false;
		UnlockCursor();
		if ((Object)(object)gestureButton != (Object)null)
		{
			liftColor(gestureButton);
		}
		gestureButton = null;
	}

	private Entry getScrollTrigger()
	{
		return NewEntry(EventTriggerType.Scroll, delegate(BaseEventData data)
		{
			if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) && !Busy)
			{
				float y = ((PointerEventData)data).scrollDelta.y;
				bool flag = ShiftHeld();
				bool flag2 = AltHeld();
				if (fkManagerService.ActiveBone != null)
				{
					if (y > 0f)
					{
						if (flag)
						{
							fkManagerService.multiUp();
						}
						else if (flag2)
						{
							fkManagerService.up();
						}
						else
						{
							fkManagerService.slideUp();
						}
					}
					if (y < 0f)
					{
						if (flag)
						{
							fkManagerService.multiDown();
						}
						else if (flag2)
						{
							fkManagerService.down();
						}
						else
						{
							fkManagerService.slideDown();
						}
					}
				}
			}
		});
	}

	// 2.0-b18: left-drag scrubs, right-drag = speed (AnimBox.cs), middle-click restarts
	private Button InitAnimationButton(Button animationButton)
	{
		EventTrigger eventTrigger = TriggerOf(animationButton);
		eventTrigger.triggers.Add(getScrollTrigger());
		bool active = false;
		PointerEventData.InputButton activeInput = PointerEventData.InputButton.Left;
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (((Selectable)animationButton).interactable && !Busy && !active && (int)pointerEventData.button != 2)
			{
				if ((int)pointerEventData.button == 1 && !BeginAnimSpeed())
				{
					return;
				}
				pointerEventData.useDragThreshold = false;
				active = true;
				activeInput = pointerEventData.button;
				LockCursor();
				pressColor(animationButton);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			if (active && ((Selectable)animationButton).interactable && ((PointerEventData)data).button == activeInput)
			{
				if ((int)activeInput == 1)
				{
					DragAnimSpeed(ScaledMouse());
				}
				else
				{
					moveObjectService.controlAnimation(AllSelected, ScaledMouse());
				}
			}
		}));
		AddMiddleClick(eventTrigger, animationButton, delegate
		{
			RestartAnims();
		});
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			if (active && ((PointerEventData)data).button == activeInput)
			{
				active = false;
				EndAnimSpeed();
				UnlockCursor();
				liftColor(animationButton);
			}
		}));
		return animationButton;
	}

	// Reset XYZ: an FK node selected = its rotation to 0 (Shift: children keep their direction); on an item part
	// its position goes back too. No node selected = the rotation of the selected characters/items to 0.
	private Button InitResetButton(Button button)
	{
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if (((Selectable)button).interactable && !Busy && (int)((PointerEventData)data).button == 0)
			{
				// 2.1: Ctrl+click = Reset Transform (Copy/Paste tab): position 0, rotation 0, scale 1
				if (CtrlHeld())
				{
					ResetTransform(button);
				}
				else if (fkSelected)
				{
					List<BoneInfo> list = fkManagerService.getActiveBoneInfos();
					List<ICommand> list2 = new List<ICommand>();
					if (list.Count > 0 && gesture.Begin(list, fkManagerService.AllBones, fkManagerService.Owner, FkDragMode.Local, 0, 1f, ShiftHeld()))
					{
						gesture.Reset(-1);
						ICommand command = gesture.Finish();
						if (command != null)
						{
							list2.Add(command);
						}
					}
					ICommand command2 = ResetPartsCommand(-3);
					if (command2 != null)
					{
						list2.Add(command2);
					}
					if (list2.Count > 0)
					{
						NodeGesture.Push((list2.Count == 1) ? list2[0] : new CombinedCommand(list2));
					}
				}
				else if (rotIk)
				{
					ResetFk(-1, false);
				}
				else if (ikSelected.Count == 0)
				{
					ResetObjectRotation();
				}
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 0 && ((Selectable)button).interactable)
			{
				pressColor(button);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate
		{
			liftColor(button);
		}));
		return button;
	}

	private void ResetObjectRotation()
	{
		List<EqualsInfo> list = new List<EqualsInfo>();
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			ChangeAmount changeAmount = global::Studio.Studio.GetChangeAmount(item.objectInfo.dicKey);
			if (changeAmount != null && changeAmount.rot != Vector3.zero)
			{
				EqualsInfo equalsInfo = new EqualsInfo();
				equalsInfo.dicKey = item.objectInfo.dicKey;
				equalsInfo.oldValue = changeAmount.rot;
				equalsInfo.newValue = Vector3.zero;
				list.Add(equalsInfo);
			}
		}
		if (list.Count > 0)
		{
			RotationEqualsCommand val = new RotationEqualsCommand(list.ToArray());
			val.Do();
			NodeGesture.Push((ICommand)(object)val);
		}
	}

	private Button initCameraButton(Button button)
	{
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if (!Busy && ((Selectable)button).interactable)
			{
				pressColor(button);
				moveObjectService.MoveObjectsToCamera(AllSelected, (int)((PointerEventData)data).button == 1);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate
		{
			liftColor(button);
		}));
		return button;
	}

	// ---- enabled look ----

	private void SetEnabled(Button button, bool on)
	{
		if ((Object)(object)button == (Object)null || (((Selectable)button).interactable == on && ((Component)button).gameObject.activeSelf))
		{
			return;
		}
		((Selectable)button).interactable = on;
		Text[] componentsInChildren = ((Component)button).GetComponentsInChildren<Text>(true);
		foreach (Text val in componentsInChildren)
		{
			((Graphic)val).color = (on ? TextOn : TextOff);
		}
		if (!extras.TryGetValue(button, out var value))
		{
			return;
		}
		foreach (Graphic item in value)
		{
			if (item is Text)
			{
				continue;
			}
			Color color = item.color;
			if (((Object)item).name == "Rainbow")
			{
				color.a = (on ? 1f : 0.35f);
			}
			else if (((Object)item).name == "Icon")
			{
				// 2.0-b13: icons are tinted like the text
				color = (on ? TextOn : TextOff);
			}
			else
			{
				Color val2 = (on ? TextOn : TextOff);
				color = new Color(val2.r, val2.g, val2.b, color.a);
			}
			item.color = color;
		}
	}

	private void pressColor(Button button)
	{
		ColorBlock colors = ((Selectable)button).colors;
		HighlightColor = colors.highlightedColor;
		colors.highlightedColor = PressedColor;
		((Selectable)button).colors = colors;
	}

	private void liftColor(Button button)
	{
		ColorBlock colors = ((Selectable)button).colors;
		if (colors.highlightedColor == PressedColor)
		{
			colors.highlightedColor = HighlightColor;
			((Selectable)button).colors = colors;
		}
		if ((Object)(object)EventSystem.current != (Object)null)
		{
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		}
	}

	// ---- building the window ----

	private static void Place(RectTransform rt, int col, int row, int colSpan, int rowSpan)
	{
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.sizeDelta = new Vector2(50f * (float)colSpan, 50f * (float)rowSpan);
		float x = (ColCenter[col] + ColCenter[col + colSpan - 1]) / 2f;
		// hs1.6: one pixel lower than the original grid, for more room under the title bar
		float y = -47.8f - 50f * ((float)row + (float)(rowSpan - 1) / 2f);
		rt.anchoredPosition = new Vector2(x, y);
		((Transform)rt).localRotation = Quaternion.identity;
		((Transform)rt).localScale = Vector3.one;
	}

	private Button Find(string name)
	{
		Transform val = ((Transform)movePanel).Find(name);
		return ((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<Button>() : null;
	}

	private Button Clone(Button template, string name)
	{
		GameObject val = Object.Instantiate<GameObject>(((Component)template).gameObject);
		NoGameTranslation(val);
		((Object)val).name = name;
		// 2.2-b3: Reset XYZ, the template of many buttons, can be off the window
		val.SetActive(true);
		val.transform.SetParent((Transform)movePanel, false);
		EventTrigger[] components = val.GetComponents<EventTrigger>();
		foreach (EventTrigger eventTrigger in components)
		{
			Object.DestroyImmediate((Object)(object)eventTrigger);
		}
		Button component = val.GetComponent<Button>();
		component.onClick = new ButtonClickedEvent();
		return component;
	}

	private static Text MainText(Button b)
	{
		Transform val = ((Component)b).transform.Find("Text");
		return ((Object)(object)val != (Object)null) ? ((Component)val).GetComponent<Text>() : ((Component)b).GetComponentInChildren<Text>(true);
	}

	private static void FitText(Text t)
	{
		if (!((Object)(object)t == (Object)null))
		{
			int num = ((t.fontSize > 0) ? t.fontSize : 14);
			t.resizeTextForBestFit = true;
			t.resizeTextMinSize = 6;
			t.resizeTextMaxSize = num;
		}
	}

	private void SetLabel(Button b, string text)
	{
		Text val = MainText(b);
		if ((Object)(object)val != (Object)null)
		{
			val.text = text;
			FitText(val);
		}
	}

	private void AddExtra(Button b, Graphic g)
	{
		if (!extras.TryGetValue(b, out var value))
		{
			value = new List<Graphic>();
			extras.Add(b, value);
		}
		value.Add(g);
	}

	private static RectTransform NewRect(string name, Transform parent, params Type[] components)
	{
		Type[] array = new Type[components.Length + 1];
		array[0] = typeof(RectTransform);
		Array.Copy(components, 0, array, 1, components.Length);
		GameObject val = new GameObject(name, array);
		val.layer = ((Component)parent).gameObject.layer;
		RectTransform val2 = (RectTransform)val.transform;
		((Transform)val2).SetParent(parent, false);
		return val2;
	}

	// 2.0: the game's English patch (UnityEngine.UI.Translation) swaps every text that matches a Japanese entry of
	// its dictionary for English and shrinks it (e.g. 右手 -> "Right hand" in the FK & IK tab). Move Controller's
	// texts are translated by Translation.cs, so they opt out through the patch's Text.Translate switch, which has
	// to be off before the text is set. Without the patch (or in the Unity 6 port) there is no such property and
	// nothing happens.
	private static PropertyInfo gameTranslateProperty;

	private static bool gameTranslateLooked;

	internal static void NoGameTranslation(Text text)
	{
		if ((Object)(object)text == (Object)null)
		{
			return;
		}
		if (!gameTranslateLooked)
		{
			gameTranslateLooked = true;
			try
			{
				PropertyInfo property = typeof(Text).GetProperty("Translate", BindingFlags.Instance | BindingFlags.Public);
				if (property != null && property.PropertyType == typeof(bool) && property.CanWrite)
				{
					gameTranslateProperty = property;
					Debug.Log((object)"[MoveController] the game's UI translation patch leaves Move Controller's texts alone");
				}
			}
			catch (Exception)
			{
			}
		}
		if (gameTranslateProperty == null)
		{
			return;
		}
		try
		{
			gameTranslateProperty.SetValue(text, false, null);
		}
		catch (Exception)
		{
		}
	}

	internal static void NoGameTranslation(GameObject root)
	{
		if ((Object)(object)root == (Object)null)
		{
			return;
		}
		Text[] componentsInChildren = root.GetComponentsInChildren<Text>(true);
		foreach (Text text in componentsInChildren)
		{
			NoGameTranslation(text);
		}
	}

	private Text NewText(string name, Transform parent, string text, int size, TextAnchor align)
	{
		RectTransform val = NewRect(name, parent, typeof(CanvasRenderer), typeof(Text));
		Text component = ((Component)val).GetComponent<Text>();
		NoGameTranslation(component);
		component.font = font;
		component.fontSize = size;
		component.alignment = align;
		((Graphic)component).color = TextOn;
		component.text = text;
		component.horizontalOverflow = (HorizontalWrapMode)0;
		component.verticalOverflow = (VerticalWrapMode)1;
		((Graphic)component).raycastTarget = false;
		FitText(component);
		return component;
	}

	private Image NewImage(string name, Transform parent, Sprite sprite, Color color)
	{
		RectTransform val = NewRect(name, parent, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)val).GetComponent<Image>();
		component.sprite = sprite;
		((Graphic)component).color = color;
		((Graphic)component).raycastTarget = false;
		return component;
	}

	private static void SetRect(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
	{
		rt.anchorMin = anchor;
		rt.anchorMax = anchor;
		rt.pivot = new Vector2(0.5f, 0.5f);
		rt.anchoredPosition = pos;
		rt.sizeDelta = size;
	}

	// A thin colour strip along the bottom of a box: it works on several axes (the colours of those axes).
	private void AddRainbow(Button b, Sprite sprite)
	{
		Image val = NewImage("Rainbow", ((Component)b).transform, sprite, Color.white);
		RectTransform rectTransform = ((Graphic)val).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 0f);
		rectTransform.anchorMax = new Vector2(1f, 0f);
		rectTransform.pivot = new Vector2(0.5f, 0f);
		rectTransform.anchoredPosition = new Vector2(0f, 2.5f);
		rectTransform.sizeDelta = new Vector2(-7f, 3f);
		AddExtra(b, (Graphic)(object)val);
	}

	private Button IconButton(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, float size)
	{
		RectTransform val = NewRect(name, parent, typeof(CanvasRenderer), typeof(Image), typeof(Button));
		SetRect(val, anchor, pos, new Vector2(size, size));
		Image component = ((Component)val).GetComponent<Image>();
		component.sprite = sprite;
		((Graphic)component).color = Color.white;
		((Graphic)component).raycastTarget = true;
		Button component2 = ((Component)val).GetComponent<Button>();
		((Selectable)component2).targetGraphic = (Graphic)(object)component;
		((Selectable)component2).transition = (Selectable.Transition)1;
		ColorBlock colors = ((Selectable)component2).colors;
		colors.normalColor = new Color(0.82f, 0.82f, 0.82f, 1f);
		colors.highlightedColor = Color.white;
		colors.pressedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
		colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		colors.fadeDuration = 0.05f;
		((Selectable)component2).colors = colors;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)component2).navigation = navigation;
		return component2;
	}

	private void SpawnGUI()
	{
		AssetBundle val = AssetBundle.LoadFromMemory(MoveCtrlResources.objmoveresources);
		Texture2D val2 = val.LoadAsset<Texture2D>("Icon-DXT1");
		RectTransform component = ((Component)GameObject.Find("StudioScene").transform.Find("Canvas System Menu/01_Button/Button Center")).GetComponent<RectTransform>();
		Button component2 = Object.Instantiate<GameObject>(((Component)component).gameObject).GetComponent<Button>();
		RectTransform val3 = (RectTransform)((Component)component2).transform;
		((Component)component2).transform.SetParent(((Transform)component).parent, true);
		((Component)component2).transform.localScale = ((Transform)component).localScale;
		val3.anchorMin = component.anchorMin;
		val3.anchorMax = component.anchorMax;
		val3.offsetMin = component.offsetMin;
		val3.offsetMax = component.offsetMax;
		val3.anchoredPosition = component.anchoredPosition + new Vector2(40f, 40f);
		Graphic targetGraphic = ((Selectable)component2).targetGraphic;
		MoveCtrlButtonImage = (Image)(object)((targetGraphic is Image) ? targetGraphic : null);
		MoveCtrlButtonImage.sprite = Sprite.Create(val2, new Rect(0f, 0f, 32f, 32f), new Vector2(16f, 16f));
		((Component)component2).gameObject.SetActive(true);
		component2.onClick = new ButtonClickedEvent();
		((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
		{
			SetVisible(!IsVisible);
		});
		((Graphic)MoveCtrlButtonImage).color = Color.white;
		GUI = Object.Instantiate<GameObject>(val.LoadAsset<GameObject>("MoveCanvas")).GetComponent<Canvas>();
		NoGameTranslation(((Component)GUI).gameObject);
		((Component)GUI).gameObject.SetActive(false);
		val.Unload(false);
		movePanel = (RectTransform)((Component)GUI).transform.Find("MovePanel");
		// 2.0-b13: the window (and its title bar, which stretches with it) ends as far right of the boxes as it
		// starts left of them (2.1); it was 1.8 wider. The left edge and the boxes stay where they are.
		float num0 = 201.6f + GridLeft - movePanel.sizeDelta.x;
		if (Mathf.Abs(num0) > 0.01f && Mathf.Abs(num0) < 10f)
		{
			movePanel.sizeDelta = new Vector2(movePanel.sizeDelta.x + num0, movePanel.sizeDelta.y);
			movePanel.anchoredPosition = new Vector2(movePanel.anchoredPosition.x + movePanel.pivot.x * num0, movePanel.anchoredPosition.y);
		}
		MovableWindow movableWindow = ((Component)movePanel).gameObject.AddComponent<MovableWindow>();
		movableWindow.toDrag = movePanel;
		movableWindow.onPointerUp += delegate
		{
			SavePanelPosition();
		};
		Transform val4 = ((Transform)movePanel).Find("Text");
		Text val5 = (((Object)(object)val4 != (Object)null) ? ((Component)val4).GetComponent<Text>() : null);
		font = (((Object)(object)val5 != (Object)null) ? val5.font : Resources.GetBuiltinResource<Font>("Arial.ttf"));
		if ((Object)(object)val5 != (Object)null)
		{
			// hs1.5: the title text lies over the i button and took its clicks
			((Graphic)val5).raycastTarget = false;
		}
		XZMoveButton = Find("MoveXZ");
		YMoveButton = Find("MoveY");
		XRotButton = Find("RotateX");
		YRotButton = Find("RotateY");
		ZRotButton = Find("RotateZ");
		Move2CamButton = Find("Move2Cam");
		AnimControlButton = Find("AnimControl");
		ResetButton = Find("ResetFk");
		FkXButton = Find("FkX");
		FkYButton = Find("FkY");
		FkZButton = Find("FkZ");
		// hs1.3: the window's own dark gray text colour, for every label and the curved arrows
		Text text0 = MainText(XZMoveButton);
		if ((Object)(object)text0 != (Object)null)
		{
			TextOn = ((Graphic)text0).color;
		}
		// 2.2-b10: every grey text, number and icon on the light panels in the title bar's colour (the title bar's
		// own signs and the pop-ups keep theirs)
		Transform transformTitle = ((Transform)movePanel).Find("Panel");
		Image imageTitle = (((Object)(object)transformTitle != (Object)null) ? ((Component)transformTitle).GetComponent<Image>() : null);
		Color colorOld = TextOn;
		if ((Object)(object)imageTitle != (Object)null)
		{
			TextOn = new Color(((Graphic)imageTitle).color.r, ((Graphic)imageTitle).color.g, ((Graphic)imageTitle).color.b, 1f);
			// the arcs are drawn in full colour too (they were 80 %)
			foreach (Text componentText in ((Component)movePanel).GetComponentsInChildren<Text>(true))
			{
				if (((Graphic)componentText).color == colorOld)
				{
					((Graphic)componentText).color = TextOn;
				}
			}
		}
		// ---- 2.0 layout: 4 columns x 7 rows of boxes, a row of small buttons, a line and two sliders ----
		GrowPanel(PanelHeight - movePanel.sizeDelta.y);
		FreeRotateButton = Clone(ResetButton, "FreeRotate");
		SelectOppButton = Clone(ResetButton, "SelectOpposite");
		AddOppButton = Clone(ResetButton, "AddOpposite");
		CopyCamButton = Clone(ResetButton, "CopyCamera");
		PasteCamButton = Clone(ResetButton, "PasteCamera");
		CounterButton = Clone(ResetButton, "CounterOpposite");
		CopySelButton = Clone(ResetButton, "CopySelection");
		PasteSelButton = Clone(ResetButton, "PasteSelection");
		NodeXZButton = Clone(ResetButton, "NodeMoveXZ");
		OrbitButton = Clone(ResetButton, "Orbit");
		TiltButton = Clone(ResetButton, "CameraTilt");
		FovButton = Clone(ResetButton, "CameraFov");
		LookButton = Clone(ResetButton, "LookWalk");
		ScaleAllButton = Clone(ResetButton, "ScaleXYZ");
		IkXButton = Clone(FkXButton, "IkX");
		IkYButton = Clone(FkYButton, "IkY");
		IkZButton = Clone(FkZButton, "IkZ");
		ScaleXButton = Clone(FkXButton, "ScaleX");
		ScaleYButton = Clone(FkYButton, "ScaleY");
		ScaleZButton = Clone(FkZButton, "ScaleZ");
		// row 0-1: Move to Camera, Reset XYZ, Move XZ (2 x 2), Move Y (1 x 2)
		Box(Move2CamButton, 0, 0, 1, 1);
		Box(ResetButton, 0, 1, 1, 1);
		Box(XZMoveButton, 1, 0, 2, 2);
		Box(YMoveButton, 3, 0, 1, 2);
		// row 2: Orbit, global rotate X Y Z
		Box(OrbitButton, 0, 2, 1, 1);
		Box(XRotButton, 1, 2, 1, 1);
		Box(YRotButton, 2, 2, 1, 1);
		Box(ZRotButton, 3, 2, 1, 1);
		// row 3: Anim, camera tilt, field of view, look around / walk
		Box(AnimControlButton, 0, 3, 1, 1);
		Box(TiltButton, 1, 3, 1, 1);
		Box(FovButton, 2, 3, 1, 1);
		Box(LookButton, 3, 3, 1, 1);
		// row 4: scale (local axes)
		// 2.0-b11: the Scale row comes after the coloured Move and Rotate rows
		Box(ScaleAllButton, 0, 6, 1, 1);
		Box(ScaleXButton, 1, 6, 1, 1);
		Box(ScaleYButton, 2, 6, 1, 1);
		Box(ScaleZButton, 3, 6, 1, 1);
		// row 5: move (IK nodes, item parts; local axes)
		Box(NodeXZButton, 0, 4, 1, 1);
		Box(IkXButton, 1, 4, 1, 1);
		Box(IkYButton, 2, 4, 1, 1);
		Box(IkZButton, 3, 4, 1, 1);
		// row 6: rotate (FK bones, rotatable IK nodes; local axes)
		Box(FreeRotateButton, 0, 5, 1, 1);
		Box(FkXButton, 1, 5, 1, 1);
		Box(FkYButton, 2, 5, 1, 1);
		Box(FkZButton, 3, 5, 1, 1);
		string text = Translation.T("Move");
		SetLabel(XZMoveButton, "↑\n" + text + "\n←           →\nXZ\n↓");
		SetLabel(YMoveButton, "↑\n" + text + "\nY\n↓");
		SetLabel(Move2CamButton, Translation.T("Move to\nCamera"));
		// 2.0-b18: clapperboard icon (Resources\Icons\anim.png) with the speed below it
		MakeIconLabel(AnimControlButton, "anim", Translation.T("Anim") + "\n← →");
		SetLabel(ResetButton, Translation.T("Reset\nXYZ"));
		SetLabel(FreeRotateButton, Translation.T("Free\nRotate"));
		SetLabel(NodeXZButton, Translation.T("Move\nXZ"));
		SetLabel(ScaleAllButton, Translation.T("Scale\nXYZ"));
		MakeOrbitLabel(OrbitButton, Translation.T("Orbit"));
		MakeAxisLabel(XRotButton, "X", UiArt.Arcs);
		MakeAxisLabel(YRotButton, "Y", UiArt.Arcs);
		MakeAxisLabel(ZRotButton, "Z", UiArt.Arcs);
		MakeAxisLabel(FkXButton, "X", UiArt.Arcs);
		MakeAxisLabel(FkYButton, "Y", UiArt.Arcs);
		MakeAxisLabel(FkZButton, "Z", UiArt.Arcs);
		MakeAxisLabel(IkXButton, "←X→", null);
		MakeAxisLabel(IkYButton, "←Y→", null);
		MakeAxisLabel(IkZButton, "←Z→", null);
		// 2.0-b13: bigger corner arrows (Resources\Icons\scalearrows.png when built in)
		Sprite scaleArrows = Icons.Get("scalearrows") ?? UiArt.ScaleArrows;
		MakeAxisLabel(ScaleXButton, "X", scaleArrows);
		MakeAxisLabel(ScaleYButton, "Y", scaleArrows);
		MakeAxisLabel(ScaleZButton, "Z", scaleArrows);
		MakeIconLabel(TiltButton, "tilt", Translation.T("Tilt"));
		MakeIconLabel(FovButton, "fov", Translation.T("FOV"));
		// 2.0-b13: the eye and footprints fill the box (no value line)
		if (!SetIcon(LookButton, "lookwalk", new Vector2(44f, 44f)))
		{
			SetLabel(LookButton, Translation.T("Look\nWalk"));
		}
		AddValueText(LookButton);
		AddRainbow(FreeRotateButton, UiArt.RainbowXYZ);
		AddRainbow(NodeXZButton, UiArt.RainbowXZ);
		AddRainbow(ScaleAllButton, UiArt.RainbowXYZ);
		InitMoveButton(XZMoveButton);
		InputButtonMasks.Add(((Object)XZMoveButton).name, new Vector3(1f, 0f, 1f));
		InitMoveButton(YMoveButton);
		InputButtonMasks.Add(((Object)YMoveButton).name, new Vector3(0f, 1f, 0f));
		InitMoveButton(XRotButton);
		InputButtonMasks.Add(((Object)XRotButton).name, new Vector3(1f, 0f, 0f));
		InitMoveButton(YRotButton);
		InputButtonMasks.Add(((Object)YRotButton).name, new Vector3(0f, -1f, 0f));
		InitMoveButton(ZRotButton);
		InputButtonMasks.Add(((Object)ZRotButton).name, new Vector3(0f, 0f, -1f));
		initCameraButton(Move2CamButton);
		InitAnimationButton(AnimControlButton);
		InitResetButton(ResetButton);
		InitFkButton(FreeRotateButton, -1);
		InitFkButton(FkXButton, 0);
		InitFkButton(FkYButton, 1);
		InitFkButton(FkZButton, 2);
		InitNodeButton(NodeXZButton, -1);
		InitNodeButton(IkXButton, 0);
		InitNodeButton(IkYButton, 1);
		InitNodeButton(IkZButton, 2);
		InitScaleButton(ScaleAllButton, -1);
		InitScaleButton(ScaleXButton, 0);
		InitScaleButton(ScaleYButton, 1);
		InitScaleButton(ScaleZButton, 2);
		Button[] array = new Button[9] { FkXButton, FkYButton, FkZButton, FreeRotateButton, NodeXZButton, IkXButton, IkYButton, IkZButton, AnimControlButton };
		foreach (Button button in array)
		{
			((Selectable)button).interactable = true;
			SetEnabled(button, false);
		}
		((Selectable)ResetButton).interactable = true;
		SetEnabled(ResetButton, false);
		// boxes that work from a later test build: greyed, the wheel still moves the bone selection over them
		// (2.0-b14: none left; the camera boxes work now)
		InitCameraBox(TiltButton, CameraGesture.Mode.Tilt);
		InitCameraBox(FovButton, CameraGesture.Mode.Fov);
		InitCameraBox(LookButton, CameraGesture.Mode.Look);
		foreach (Button cameraButton in new Button[3] { TiltButton, FovButton, LookButton })
		{
			((Selectable)cameraButton).interactable = true;
			SetEnabled(cameraButton, false);
		}
		InitOrbitButton(OrbitButton);
		((Selectable)OrbitButton).interactable = true;
		SetEnabled(OrbitButton, false);
		foreach (Button scaleButton in new Button[4] { ScaleAllButton, ScaleXButton, ScaleYButton, ScaleZButton })
		{
			((Selectable)scaleButton).interactable = true;
			SetEnabled(scaleButton, false);
		}
		foreach (Button laterButton in laterButtons)
		{
			TriggerOf(laterButton).triggers.Add(getScrollTrigger());
			((Selectable)laterButton).interactable = true;
			SetEnabled(laterButton, false);
		}
		// 2.0-b10: value lines and input boxes
		SetupValueBoxes();
		PressedColor = ((Selectable)XZMoveButton).colors.pressedColor;

		Transform val6 = ((Transform)movePanel).Find("Panel");
		Transform parent = (((Object)(object)val6 != (Object)null) ? val6 : ((Transform)movePanel));
		GearButton = IconButton("Settings", parent, UiArt.Gear, new Vector2(0f, 0.5f), new Vector2(11f, 0f), 15f);
		((UnityEvent)GearButton.onClick).AddListener((UnityAction)delegate
		{
			flyoutForceBelow = false;
			SetFlyout(!flyoutOpen);
			RememberFlyout(flyoutOpen);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		// 2.0-b26: right-click = the settings under the window (again: closes them)
		TriggerOf(GearButton).triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 1)
			{
				bool flag = !flyoutOpen || !flyoutBelow;
				flyoutForceBelow = flag;
				SetFlyout(flag);
				RememberFlyout(flyoutOpen);
				EventSystem.current.SetSelectedGameObject((GameObject)null);
			}
		}));
		// 2.0: wrench = tools menu
		ToolsButton = IconButton("Tools", parent, Icons.Get("wrench") ?? UiArt.Wrench, new Vector2(0f, 0.5f), new Vector2(29f, 0f), 15f);
		// 2.0-b29: left-click = the tools menu on the left of the window, right-click = on the right (again on the
		// same side: closes it; there is no room on that side: the other side)
		((UnityEvent)ToolsButton.onClick).AddListener((UnityAction)delegate
		{
			OpenTools(true);
		});
		TriggerOf(ToolsButton).triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 1)
			{
				OpenTools(false);
			}
			else if ((int)((PointerEventData)data).button == 2)
			{
				// 2.1: back to where it opens by default
				ResetToolsPlace();
			}
		}));
		// hs1.4: i and x as light gray rounded tiles, the sign in the title bar's colour
		Image image0 = (((Object)(object)val6 != (Object)null) ? ((Component)val6).GetComponent<Image>() : null);
		Color glyph = (((Object)(object)image0 != (Object)null) ? ((Graphic)image0).color : new Color(0.257f, 0.257f, 0.257f, 1f));
		glyph.a = 1f;
		CloseButton = TileButton("Close", parent, UiArt.Cross, new Vector2(-10.5f, 0f), glyph);
		((UnityEvent)CloseButton.onClick).AddListener((UnityAction)delegate
		{
			SetVisible(false);
		});
		InfoButton = TileButton("Info", parent, UiArt.InfoGlyph, new Vector2(-28.5f, 0f), glyph);
		// 2.2-b3: pencil = edit layout (Crp.cs)
		BuildPencil(parent);
		// 2.1: left-click = pick a button to have it explained (HelpPick.cs), right-click = the info window
		((UnityEvent)InfoButton.onClick).AddListener((UnityAction)delegate
		{
			// 2.2: Alt+click keeps picking, one button after another
			StartHelp(AltHeld());
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		TriggerOf(InfoButton).triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 1)
			{
				SetInfo(!infoOpen);
				EventSystem.current.SetSelectedGameObject((GameObject)null);
			}
		}));
		speedSlider = ((Component)((Transform)movePanel).Find("FactorSlider")).GetComponent<Slider>();
		sizeSlider = ((Component)((Transform)movePanel).Find("FKSizeSlider")).GetComponent<Slider>();
		speedDefault = speedSlider.value;
		sizeDefault = sizeSlider.value;
		sizeChosen = PlayerPrefsHas(SizeKey);
		((UnityEvent<float>)(object)speedSlider.onValueChanged).AddListener((UnityAction<float>)delegate(float x)
		{
			moveObjectService.updateSpeedFactors(x);
		});
		((UnityEvent<float>)(object)sizeSlider.onValueChanged).AddListener((UnityAction<float>)OnSizeSlider);
		Image image1 = ((Component)movePanel).GetComponent<Image>();
		if ((Object)(object)image1 != (Object)null)
		{
			Color color1 = ((Graphic)image1).color;
			color1.a = PanelAlpha;
			((Graphic)image1).color = color1;
		}
		BuildFlyout();
		BuildBottomRow();
		BuildTools();
		// 2.2-b3: C R P in Reset XYZ's place (before the colours, so it is cloned grey and tinted like Reset XYZ)
		BuildCrp();
		// 2.2-b7: Copy / Paste / Reset xform, Add to T/L (start in the hidden buttons tray)
		BuildXformButtons();
		BuildInfo();
		BuildToast();
		BuildOrbitMenu();
		// 2.2-b10
		BuildLookMenu();
		BuildMarker();
		// colours last, so the boxes cloned from Reset XYZ stay gray
		Tint(ResetButton, new Color(1f, 0.85f, 0.45f, 1f));
		Tint(CrpButton, new Color(1f, 0.85f, 0.45f, 1f));
		Tint(ResetXfButton, new Color(1f, 0.85f, 0.45f, 1f));
		Tint(AddTlButton, new Color(0.62f, 0.86f, 0.8f, 1f));
		Tint(Move2CamButton, new Color(0.7f, 0.83f, 0.97f, 1f));
		// 2.1: explanations (i button) and the horizontal layout
		BuildHelp();
		InitLayout();
		EventTrigger eventTrigger = ((Component)GUI).gameObject.AddComponent<EventTrigger>();
		eventTrigger.triggers.Add(getScrollTrigger());
		// 2.0: the window sticks to the screen edges while it is dragged
		movableWindow.onDrag += delegate
		{
			SnapPanel();
		};
		LoadPanelPosition();
	}

	// ---- hs1.5: Select / Add Opposite, Copy / Paste Selection ----

	// 2.0-b23: a box with only a label, its centre at x / y units from the top left corner of parent.
	private void PlaceButton(Button b, Transform parent, float x, float top, float width, float height, string label, UnityAction onClick)
	{
		RectTransform rectTransform = (RectTransform)((Component)b).transform;
		((Transform)rectTransform).SetParent(parent, false);
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(width, height);
		rectTransform.anchoredPosition = new Vector2(x, 0f - top);
		((Transform)rectTransform).localRotation = Quaternion.identity;
		((Transform)rectTransform).localScale = Vector3.one;
		SetLabel(b, label);
		Text text = MainText(b);
		if ((Object)(object)text != (Object)null)
		{
			RectTransform rectTransform2 = ((Graphic)text).rectTransform;
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = new Vector2(3f, 0f);
			rectTransform2.offsetMax = new Vector2(-3f, 0f);
			text.alignment = (TextAnchor)4;
		}
		// the Reset box may carry more texts or graphics (axis letters, arrows): only the label stays
		foreach (Transform item in ((Component)b).transform)
		{
			if ((Object)(object)item != (Object)(object)(((Object)(object)text != (Object)null) ? ((Component)text).transform : null))
			{
				((Component)item).gameObject.SetActive(false);
			}
		}
		((UnityEvent)b.onClick).AddListener((UnityAction)delegate
		{
			if (!Busy)
			{
				onClick.Invoke();
			}
		});
		((UnityEvent)b.onClick).AddListener((UnityAction)delegate
		{
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
	}

	private static string BoneName(BoneInfo b)
	{
		return (b != null && (Object)(object)b.guideObject != (Object)null && (Object)(object)b.guideObject.transformTarget != (Object)null) ? ((Object)b.guideObject.transformTarget).name : null;
	}

	private static bool Usable(BoneInfo b)
	{
		return b != null && b.active && (Object)(object)b.guideObject != (Object)null;
	}

	private static BoneInfo FindBone(List<BoneInfo> list, string name)
	{
		if (list == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		foreach (BoneInfo item in list)
		{
			string a = BoneName(item);
			if (a != null && a.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				return item;
			}
		}
		return null;
	}

	private GuideObject FindIkByName(OCIChar chara, string name)
	{
		if (chara == null || chara.listIKTarget == null || string.IsNullOrEmpty(name))
		{
			return null;
		}
		foreach (IKInfo item in chara.listIKTarget)
		{
			if (item == null || (Object)(object)item.guideObject == (Object)null || !((Component)item.guideObject).gameObject.activeInHierarchy)
			{
				continue;
			}
			string text = (((Object)(object)item.boneObject != (Object)null) ? ((Object)item.boneObject).name : (((Object)(object)item.guideObject.transformTarget != (Object)null) ? ((Object)item.guideObject.transformTarget).name : null));
			if (text != null && text.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				return item.guideObject;
			}
		}
		return null;
	}

	// Makes these IK nodes the selection: the first is the game's selected node, the rest Shift+click extras.
	private void SetIkSelection(List<GuideObject> list)
	{
		if (list.Count == 0)
		{
			return;
		}
		ClearIkExtras();
		Singleton<GuideObjectManager>.Instance.selectObject = list[0];
		for (int i = 1; i < list.Count; i++)
		{
			if (!ikExtras.Contains(list[i]))
			{
				ikExtras.Add(list[i]);
				list[i].isActive = true;
			}
		}
	}

	// Select Opposite (add = false): each selected bone / IK node is swapped for its left/right partner; nodes
	// without a partner stay. Add Opposite (add = true): the partners are added.
	private void OppositeSelection(bool add)
	{
		if (fkSelected)
		{
			List<BoneInfo> orderedBoneInfos = fkManagerService.getOrderedBoneInfos();
			List<GuideObject> list = new List<GuideObject>();
			if (add)
			{
				foreach (BoneInfo item in orderedBoneInfos)
				{
					AddOnce(list, item.guideObject);
				}
			}
			foreach (BoneInfo item2 in orderedBoneInfos)
			{
				BoneInfo boneInfo = FindBone(fkManagerService.AllBones, Hs1Settings.MirrorName(BoneName(item2)));
				if (Usable(boneInfo))
				{
					AddOnce(list, boneInfo.guideObject);
				}
				else if (!add)
				{
					AddOnce(list, item2.guideObject);
				}
			}
			fkManagerService.SelectGuides(fkManagerService.Owner, list);
		}
		else if (ikSelected.Count > 0)
		{
			List<GuideObject> list2 = new List<GuideObject>();
			List<GuideObject> list3 = new List<GuideObject>(ikSelected);
			if (add)
			{
				foreach (GuideObject item3 in list3)
				{
					AddOnce(list2, item3);
				}
			}
			foreach (GuideObject item4 in list3)
			{
				OCIChar value;
				ikChar.TryGetValue(item4, out value);
				GuideObject guideObject = FindIkByName(value, Hs1Settings.MirrorName(IkName(item4)));
				if ((Object)(object)guideObject != (Object)null)
				{
					AddOnce(list2, guideObject);
				}
				else if (!add)
				{
					AddOnce(list2, item4);
				}
			}
			SetIkSelection(list2);
		}
	}

	private static void AddOnce(List<GuideObject> list, GuideObject g)
	{
		if ((Object)(object)g != (Object)null && !list.Contains(g))
		{
			list.Add(g);
		}
	}

	// Copy Selection: remembers the selected FK bones (or IK nodes) by name, in selection order.
	private void CopySelection()
	{
		// 2.0-b23: into the picked clipboard slot
		List<string> clipNames = new List<string>();
		bool clipIk = false;
		if (fkSelected)
		{
			foreach (BoneInfo orderedBoneInfo in fkManagerService.getOrderedBoneInfos())
			{
				string text = BoneName(orderedBoneInfo);
				if (text != null)
				{
					clipNames.Add(text);
				}
			}
		}
		else if (ikSelected.Count > 0)
		{
			clipIk = true;
			foreach (GuideObject item in ikSelected)
			{
				string text2 = IkName(item);
				if (text2 != null)
				{
					clipNames.Add(text2);
				}
			}
		}
		Debug.Log((object)("[MoveController] copied selection: " + string.Join(", ", clipNames.ToArray())));
		if (clipNames.Count == 0)
		{
			return;
		}
		ClipSlot slot = Slot;
		slot.Clear();
		slot.kind = 'B';
		slot.ik = clipIk;
		slot.names.AddRange(clipNames);
		ObjectCtrlInfo owner = (clipIk ? ((ikChar.TryGetValue(ikSelected[0], out var value)) ? value : null) : fkManagerService.Owner);
		slot.source = NameOf(owner);
		Copied(CopySelButton);
	}

	// Paste Selection: selects the copied bones (or IK nodes) on the character / item selected in the workspace
	// (or the one being posed). Bones the target doesn't have, or whose FK group is off, are left out.
	private void PasteSelection()
	{
		// 2.0-b23: from the picked clipboard slot
		ClipSlot slot = Slot;
		if (slot.kind != 'B' || slot.names.Count == 0)
		{
			return;
		}
		List<string> clipNames = slot.names;
		bool clipIk = slot.ik;
		ObjectCtrlInfo objectCtrlInfo = null;
		foreach (ObjectCtrlInfo item in AllSelected)
		{
			if (item is OCIChar || (!clipIk && item is OCIItem))
			{
				objectCtrlInfo = item;
				break;
			}
		}
		if (objectCtrlInfo == null && fkSelected)
		{
			objectCtrlInfo = fkManagerService.Owner;
		}
		if (objectCtrlInfo == null && ikSelected.Count > 0)
		{
			OCIChar value;
			ikChar.TryGetValue(ikSelected[0], out value);
			objectCtrlInfo = value;
		}
		if (objectCtrlInfo == null)
		{
			return;
		}
		if (clipIk)
		{
			OCIChar oCIChar = objectCtrlInfo as OCIChar;
			List<GuideObject> list = new List<GuideObject>();
			foreach (string clipName in clipNames)
			{
				GuideObject guideObject = FindIkByName(oCIChar, clipName) ?? FindIkByName(oCIChar, OtherSex(clipName));
				AddOnce(list, guideObject);
			}
			SetIkSelection(list);
			return;
		}
		ObjectCtrlInfo owner;
		List<BoneInfo> bonesIfExist = FkManagerService.getBonesIfExist(objectCtrlInfo.guideObject, out owner);
		if (bonesIfExist == null)
		{
			Debug.Log((object)"[MoveController] paste: FK is off for the selected character/item");
			return;
		}
		List<GuideObject> list2 = new List<GuideObject>();
		foreach (string clipName2 in clipNames)
		{
			BoneInfo boneInfo = FindBone(bonesIfExist, clipName2) ?? FindBone(bonesIfExist, OtherSex(clipName2));
			if (Usable(boneInfo))
			{
				AddOnce(list2, boneInfo.guideObject);
			}
		}
		fkManagerService.SelectGuides(owner, list2);
	}

	// cf_J_... <-> cm_J_... (female / male bone names)
	private static string OtherSex(string name)
	{
		if (name == null || name.Length < 3)
		{
			return name;
		}
		if (name.StartsWith("cf_"))
		{
			return "cm_" + name.Substring(3);
		}
		if (name.StartsWith("cm_"))
		{
			return "cf_" + name.Substring(3);
		}
		return name;
	}

	// ---- 2.0: small buttons, a line and the sliders at the bottom of the window ----

	// 2.0-b3: the small buttons are a sixth of the box grid wide (three = two boxes) and as tall, so the gaps
	// between them match the gaps between the boxes; Counter opposite stays in the middle.
	private const float GridLeft = 2.1f;

	private const float SmallSize = (201.6f - GridLeft) / 6f;

	private const float IconRowY = 372.8f + SmallSize / 2f;

	private const float PanelHeight = 372.8f + SmallSize + 49f;

	private static float SmallX(int cell)
	{
		return GridLeft + SmallSize * ((float)cell + 0.5f);
	}

	private Color counterNormal;

	private Color counterHighlight;

	private bool counterShown;

	private bool counterInit;

	private void BuildBottomRow()
	{
		PlaceSmall(CopyCamButton, SmallX(0), "copycam", Translation.T("Copy\nCam"), CopyCamera);
		PlaceSmall(PasteCamButton, SmallX(1), "pastecam", Translation.T("Paste\nCam"), PasteCamera);
		// 2.1: two cells wide (fills the gap between Paste Camera and Select Opposite), with the user's apple icon
		PlaceSmall(CounterButton, (GridLeft + 201.6f) / 2f, "counter", Translation.T("Counter"), ToggleCounter, 2);
		PlaceSmall(SelectOppButton, SmallX(4), "selectopp", Translation.T("Select\nOpp."), delegate
		{
			// 2.2: Ctrl+click = mirror opposite limb (MirrorLimb.cs)
			if (CtrlHeld())
			{
				MirrorOppositeLimb(SelectOppButton);
				return;
			}
			OppositeSelection(false);
			// 2.0-b21: pop-up message
			ShowToast(Translation.T("Opposite side selected"), SelectOppButton);
		});
		// 2.2: Ctrl+click = mirror opposite limb, as on Select Opposite; right-click takes the opposite side out of
		// the selection (Ctrl+click before 2.2)
		PlaceSmall(AddOppButton, SmallX(5), "addopp", Translation.T("Add\nOpp."), delegate
		{
			if (CtrlHeld())
			{
				MirrorOppositeLimb(AddOppButton);
			}
			else
			{
				OppositeSelection(true);
				ShowToast(Translation.T("Opposite side added"), AddOppButton);
			}
		});
		TriggerOf(AddOppButton).triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 1 && ((Selectable)AddOppButton).interactable)
			{
				RemoveOpposites();
				ShowToast(Translation.T("Opposite side removed"), AddOppButton);
			}
		}));
		counterNormal = ((Selectable)CounterButton).colors.normalColor;
		counterHighlight = ((Selectable)CounterButton).colors.highlightedColor;
		Image image = NewImage("Line", (Transform)movePanel, null, new Color(0.15f, 0.15f, 0.17f, 0.35f));
		bottomLine = image;
		RectTransform rectTransform = ((Graphic)image).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		float num = 372.8f + SmallSize;
		rectTransform.anchoredPosition = new Vector2(0f, 0f - (num + 1f));
		rectTransform.sizeDelta = new Vector2(-12f, 1f);
		// 2.0-b29: 2 units higher (further from the bottom edge)
		speedRow = SliderRow(movePanel, speedSlider, Translation.T("Speed"), num + 2.5f, () => speedDefault, "speed");
		sizeRow = SliderRow(movePanel, sizeSlider, Translation.T("Size"), num + 24.5f, () => sizeDefault, "size");
		BuildMainGizmoButtons();
	}

	// A small button of the bottom row: its icon (Resources\Icons\<icon>.png) or, without one, a short text.
	// 2.1: cells = how many small cells wide it is.
	private void PlaceSmall(Button b, float x, string icon, string label, UnityAction onClick, int cells = 1)
	{
		RectTransform rectTransform = (RectTransform)((Component)b).transform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(SmallSize * (float)cells, SmallSize);
		rectTransform.anchoredPosition = new Vector2(x, 0f - IconRowY);
		((Transform)rectTransform).localRotation = Quaternion.identity;
		((Transform)rectTransform).localScale = Vector3.one;
		Text text = MainText(b);
		foreach (Transform item in ((Component)b).transform)
		{
			if ((Object)(object)item != (Object)(object)(((Object)(object)text != (Object)null) ? ((Component)text).transform : null))
			{
				((Component)item).gameObject.SetActive(false);
			}
		}
		if (!SetIcon(b, icon, (cells > 1) ? new Vector2(SmallSize * (float)cells - 10f, SmallSize - 5f) : new Vector2(SmallSize - 6f, SmallSize - 7f)) && (Object)(object)text != (Object)null)
		{
			text.text = label;
			RectTransform rectTransform2 = ((Graphic)text).rectTransform;
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = new Vector2(1f, 1f);
			rectTransform2.offsetMax = new Vector2(-1f, -1f);
			text.alignment = (TextAnchor)4;
			text.lineSpacing = 0.85f;
			FitText(text);
			text.resizeTextMaxSize = 11;
		}
		((UnityEvent)b.onClick).AddListener((UnityAction)delegate
		{
			if (!Busy)
			{
				onClick.Invoke();
			}
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
	}

	// Puts the icon picture on a button and hides its text; false when there is no such icon.
	private bool SetIcon(Button b, string icon, Vector2 size, float dy = 0f)
	{
		Sprite sprite = Icons.Get(icon);
		if ((Object)(object)sprite == (Object)null)
		{
			return false;
		}
		Text text = MainText(b);
		if ((Object)(object)text != (Object)null)
		{
			((Component)text).gameObject.SetActive(false);
		}
		Image image = NewImage("Icon", ((Component)b).transform, sprite, ((Selectable)b).interactable ? TextOn : TextOff);
		image.preserveAspect = true;
		SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, dy), size);
		AddExtra(b, (Graphic)(object)image);
		return true;
	}

	private static bool CtrlHeld()
	{
		return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
	}

	// ---- 2.0: camera copy / paste ----

	private void CopyCamera()
	{
		try
		{
			global::Studio.CameraControl cameraCtrl = Singleton<global::Studio.Studio>.Instance.cameraCtrl;
			camClip = new global::Studio.CameraControl.CameraData(cameraCtrl.Export());
			ShowToast(Translation.T("Camera copied"), CopyCamButton);
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] copy camera: " + ex.Message));
		}
	}

	private void PasteCamera()
	{
		if (camClip == null)
		{
			return;
		}
		try
		{
			Singleton<global::Studio.Studio>.Instance.cameraCtrl.Import(new global::Studio.CameraControl.CameraData(camClip));
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] paste camera: " + ex.Message));
		}
	}

	// ---- 2.0: Counter opposite switch (was a checkbox) ----

	private void ToggleCounter()
	{
		// 2.1: Ctrl+click = HSPE's Swap Pose (mirror left / right) on the selected characters
		if (CtrlHeld())
		{
			MirrorPose();
			return;
		}
		Hs1Settings.Mirror = !Hs1Settings.Mirror;
		Hs1Settings.Save("counterOpposite", Hs1Settings.Mirror);
		UpdateMirrorBox();
		ShowToast(Translation.T(Hs1Settings.Mirror ? "Counterrotate/Countermove ON" : "Counterrotate/Countermove OFF"), CounterButton);
	}

	// 2.1: each selected character (or the one being posed) gets HSPE's Swap Pose, one undo step each (HSPE's own).
	private void MirrorPose()
	{
		List<OCIChar> list = CharTargets();
		if (list.Count == 0)
		{
			ShowToast(Translation.T("Select a character to mirror its pose"), CounterButton);
			return;
		}
		if (!HspeBridge.Available)
		{
			ShowToast(Translation.T("Mirroring the pose needs HSPE"), CounterButton);
			return;
		}
		int num = 0;
		foreach (OCIChar item in list)
		{
			if (HspeBridge.SwapPose(item))
			{
				num++;
			}
		}
		ShowToast((num > 0) ? Translation.T("Pose mirrored") : Translation.T("Mirroring the pose needs HSPE"), CounterButton);
	}

	// ---- 2.0: Ctrl+click on Add Opposite: the opposite side leaves the selection ----
	// The side kept is the side of the first selected bone (or IK node) that has a left/right partner. A bone on
	// the other side is taken out when its partner is selected; bones without a partner stay.
	private static char Side(string name)
	{
		if (name == null || Hs1Settings.MirrorName(name) == null)
		{
			return ' ';
		}
		return char.ToUpperInvariant(name[name.Length - 1]);
	}

	private void RemoveOpposites()
	{
		if (fkSelected)
		{
			List<BoneInfo> orderedBoneInfos = fkManagerService.getOrderedBoneInfos();
			List<string> list = new List<string>();
			char c = ' ';
			foreach (BoneInfo item in orderedBoneInfos)
			{
				string text = BoneName(item);
				list.Add((text ?? "").ToLowerInvariant());
				if (c == ' ')
				{
					c = Side(text);
				}
			}
			if (c == ' ')
			{
				return;
			}
			List<GuideObject> list2 = new List<GuideObject>();
			foreach (BoneInfo item2 in orderedBoneInfos)
			{
				string text2 = BoneName(item2);
				char c2 = Side(text2);
				if (c2 != ' ' && c2 != c && list.Contains(Hs1Settings.MirrorName(text2).ToLowerInvariant()))
				{
					continue;
				}
				AddOnce(list2, item2.guideObject);
			}
			if (list2.Count < orderedBoneInfos.Count)
			{
				fkManagerService.SelectGuides(fkManagerService.Owner, list2);
			}
		}
		else if (ikSelected.Count > 0)
		{
			List<GuideObject> list3 = new List<GuideObject>(ikSelected);
			List<string> list4 = new List<string>();
			char c3 = ' ';
			foreach (GuideObject item3 in list3)
			{
				string text3 = IkName(item3);
				list4.Add((text3 ?? "").ToLowerInvariant());
				if (c3 == ' ')
				{
					c3 = Side(text3);
				}
			}
			if (c3 == ' ')
			{
				return;
			}
			List<GuideObject> list5 = new List<GuideObject>();
			foreach (GuideObject item4 in list3)
			{
				string text4 = IkName(item4);
				char c4 = Side(text4);
				if (c4 != ' ' && c4 != c3 && list4.Contains(Hs1Settings.MirrorName(text4).ToLowerInvariant()))
				{
					continue;
				}
				AddOnce(list5, item4);
			}
			if (list5.Count < list3.Count)
			{
				SetIkSelection(list5);
			}
		}
	}

	// The number of bones (or IK nodes) the boxes work on; empty when no node is selected.
	private void UpdateCount()
	{
		if ((Object)(object)countText == (Object)null)
		{
			return;
		}
		int num = (fkSelected ? fkManagerService.SelectedCount() : ikSelected.Count);
		if (num != shownCount)
		{
			shownCount = num;
			countText.text = ((num > 0) ? num.ToString() : "");
		}
	}

	// A light gray rounded tile with a sign in it (title bar i and x). Lights up under the mouse.
	private Button TileButton(string name, Transform parent, Sprite sign, Vector2 pos, Color signColor)
	{
		Button button = IconButton(name, parent, UiArt.Tile, new Vector2(1f, 0.5f), pos, 15f);
		ColorBlock colors = ((Selectable)button).colors;
		colors.normalColor = new Color(0.78f, 0.78f, 0.78f, 1f);
		colors.highlightedColor = Color.white;
		colors.pressedColor = new Color(0.55f, 0.55f, 0.55f, 1f);
		((Selectable)button).colors = colors;
		Image image = NewImage("Sign", ((Component)button).transform, sign, signColor);
		SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f));
		return button;
	}

	// ---- info window ----

	// hs1.6: as tall as the main window, the text left-aligned in a scroll area with a thin scroll bar.
	private void BuildInfo()
	{
		Image component = ((Component)movePanel).GetComponent<Image>();
		RectTransform val = NewRect("InfoFlyout", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
		info = val;
		Image component2 = ((Component)val).GetComponent<Image>();
		if ((Object)(object)component != (Object)null)
		{
			component2.sprite = component.sprite;
			component2.type = component.type;
			((Graphic)component2).color = ((Graphic)component).color;
		}
		else
		{
			((Graphic)component2).color = new Color(0.713f, 0.713f, 0.713f, PanelAlpha);
		}
		((Graphic)component2).raycastTarget = true;
		RectTransform val2 = NewRect("Viewport", (Transform)val, typeof(RectMask2D));
		val2.anchorMin = Vector2.zero;
		val2.anchorMax = Vector2.one;
		val2.pivot = new Vector2(0f, 1f);
		val2.offsetMin = new Vector2(8f, 6f);
		val2.offsetMax = new Vector2(-16f, -7f);
		infoText = NewText("InfoText", (Transform)val2, "", 14, (TextAnchor)0);
		infoText.resizeTextForBestFit = false;
		infoText.supportRichText = false;
		infoText.horizontalOverflow = (HorizontalWrapMode)0;
		infoText.verticalOverflow = (VerticalWrapMode)1;
		((Graphic)infoText).raycastTarget = false;
		RectTransform rectTransform = ((Graphic)infoText).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = new Vector2(0f, 100f);
		// scroll bar: a light track with a handle in the title bar's colour
		RectTransform val3 = NewRect("Scrollbar", (Transform)val, typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
		val3.anchorMin = new Vector2(1f, 0f);
		val3.anchorMax = new Vector2(1f, 1f);
		val3.pivot = new Vector2(1f, 0.5f);
		val3.offsetMin = new Vector2(-12f, 7f);
		val3.offsetMax = new Vector2(-5f, -8f);
		Image component3 = ((Component)val3).GetComponent<Image>();
		((Graphic)component3).color = new Color(1f, 1f, 1f, 0.35f);
		RectTransform val4 = NewRect("Sliding Area", (Transform)val3);
		val4.anchorMin = Vector2.zero;
		val4.anchorMax = Vector2.one;
		val4.offsetMin = Vector2.zero;
		val4.offsetMax = Vector2.zero;
		RectTransform val5 = NewRect("Handle", (Transform)val4, typeof(CanvasRenderer), typeof(Image));
		val5.offsetMin = Vector2.zero;
		val5.offsetMax = Vector2.zero;
		Image component4 = ((Component)val5).GetComponent<Image>();
		((Graphic)component4).color = new Color(0.257f, 0.257f, 0.287f, 0.85f);
		Scrollbar component5 = ((Component)val3).GetComponent<Scrollbar>();
		component5.handleRect = val5;
		((Selectable)component5).targetGraphic = (Graphic)(object)component4;
		component5.direction = (Scrollbar.Direction)2;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)component5).navigation = navigation;
		infoScroll = ((Component)val).GetComponent<ScrollRect>();
		infoScroll.content = rectTransform;
		infoScroll.viewport = val2;
		infoScroll.horizontal = false;
		infoScroll.vertical = true;
		infoScroll.movementType = (ScrollRect.MovementType)2;
		infoScroll.inertia = false;
		infoScroll.scrollSensitivity = 20f;
		infoScroll.verticalScrollbar = component5;
		infoScroll.verticalScrollbarVisibility = (ScrollRect.ScrollbarVisibility)1;
		// 2.1: dragged anywhere (the wheel and the scroll bar still scroll it); back in its place when it closes
		InitInfoDrag();
		SetInfo(false);
	}

	private void SetInfo(bool open)
	{
		infoOpen = open;
		infoMoved = false;
		if ((Object)(object)info != (Object)null)
		{
			((Component)info).gameObject.SetActive(open);
			if (open)
			{
				FillInfo();
				PlaceInfo();
			}
		}
		if ((Object)(object)InfoButton != (Object)null)
		{
			ColorBlock colors = ((Selectable)InfoButton).colors;
			colors.normalColor = (open ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f));
			((Selectable)InfoButton).colors = colors;
		}
	}

	private static string Key(string keys, string action)
	{
		return "<" + keys + "+" + Translation.T(action) + ">";
	}

	private static string Format(string english, object value)
	{
		try
		{
			return string.Format(Translation.T(english), value);
		}
		catch (Exception)
		{
			return string.Format(english, value);
		}
	}

	// The info text, from the current settings (speed multipliers, counter key, window key, controls style).
	// It is measured once each time the window opens (or the controls style changes).
	private void FillInfo()
	{
		if ((Object)(object)infoText == (Object)null)
		{
			return;
		}
		infoLegacy = Hs1Settings.LegacyControls;
		infoSingleClick = Hs1Settings.SingleClickType;
		List<string> list = new List<string>();
		if (!infoLegacy)
		{
			list.Add(Key("Ctrl", "Drag") + "\n" + Format("reduces speed (x{0})", Hs1Settings.SlowSpeed));
			list.Add(Key("Shift", "Drag") + "\n" + Format("increases speed (x{0})", Hs1Settings.FastSpeed));
			list.Add(Key("Alt", "Drag") + "\n" + Translation.T("Move XZ: move along the screen plane") + "\n" + Translation.T("Free Rotate: roll in the screen plane"));
		}
		else
		{
			list.Add(Key("Shift", "Right drag") + "\n" + Translation.T("FK boxes and Free Rotate: roll"));
		}
		string mirrorKeyLabel = Hs1Settings.MirrorKeyLabel;
		if (mirrorKeyLabel != "")
		{
			list.Add(Key(mirrorKeyLabel, "Drag") + "\n" + Translation.T("turns Counter opposite on/off for that drag"));
		}
		list.Add("<" + Translation.T("Middle-click") + ">\n" + Translation.T("released inside a box: resets that axis (Free Rotate and Reset XYZ: all axes)"));
		// 2.0
		list.Add("<" + Translation.T("Right drag") + ">\n" + Translation.T("Rotate X / Y / Z (gray boxes): all selected turn around the first one"));
		// 2.2
		list.Add("<" + Translation.T("Right drag") + ">\n" + Translation.T("Move Y: turns the selected characters / items around the Y axis; Move XZ: around the world X axis (Alt+right-drag: Z axis)"));
		// 2.2-b10
		list.Add(Key("Space", "Drag") + "\n" + Translation.T("Move XZ: along the X axis only (right-drag: the Z axis only)"));
		list.Add(Key("Ctrl", "Drag") + "\n" + Translation.T("Rotate X / Y / Z (gray boxes): all selected turn around the crosshair"));
		list.Add(Key("Alt", "Drag") + "\n" + Translation.T("Rotate X / Y / Z (gray boxes): Orbit around the first one (or the pinned pivot) on that axis"));
		list.Add("<" + Translation.T("Right-click") + ">\n" + Translation.T("on Add Opposite: takes the opposite side out of the selection"));
		// 2.1
		list.Add(Key("Ctrl", "Click") + "\n" + Translation.T("on Reset XYZ: Reset Transform (position 0, rotation 0 and scale 1 for everything selected)"));
		// 2.2-b5
		list.Add("<" + Translation.T("Click") + ">\n" + Translation.T("on the pencil: edit mode. Drag the buttons to rearrange them; a button takes the size of the area it is dropped in (small buttons: between two cells = double width); into the tray hides it. Pencil, Esc or Enter: done. Right-click: the hidden buttons tray"));
		// 2.2-b3
		list.Add("<" + Translation.T("Click") + ">\n" + Translation.T("on C R P: left-click copies the transform of the driving bone or node (or the first object), right-click pastes it onto everything selected, middle-click resets the transform"));
		list.Add(Key("Ctrl", "Click") + "\n" + Translation.T("on Counter: mirrors the pose of the selected characters (left and right swapped, like HSPE's Swap Pose; needs HSPE)"));
		// 2.2
		list.Add(Key("Ctrl", "Click") + "\n" + Translation.T("on Select Opposite or Add Opposite: mirror opposite limb. The driving bone's limb is copied, mirrored, onto the other side: a hand or finger bone = the hand with its fingers (and its hand pattern); a shoulder or arm bone = shoulder, arm, elbow and wrist; a leg bone = leg, knee, ankle, foot and toes"));
		list.Add("<" + Translation.T("Left drag") + ">\n" + Translation.T("Scale boxes: the objects parented to the selected ones scale along (right-drag: only the selected)"));
		list.Add("<Alt+" + Translation.T("Middle-click") + ">\n" + Translation.T("Scale boxes: resets only the selected objects, not the ones parented to them"));
		list.Add("<" + Translation.T("Orbit") + ">\n" + Translation.T("left-drag: the selected objects travel around the pivot and turn along; right-drag: they keep facing the same way"));
		list.Add("<Ctrl+" + Translation.T("Click") + " / " + Translation.T("Middle-click") + ">\n" + Translation.T("on Orbit: pins the selected bone, node or object as the pivot (again: releases it); without a pin the first selected object is the pivot"));
		list.Add("<" + Translation.T("Double-click") + ">\n" + Translation.T("on Orbit (left or right): menu: Local = the pivot's axes, Global = the world's, Crosshair = around the camera's focus point (X and Z follow the camera, level with the ground); X / Y / Z"));
		// 2.2: "Click" while Single-click to type a number is on
		list.Add("<" + Translation.T(infoSingleClick ? "Click" : "Double-click") + ">\n" + Translation.T("on a box with a value: type a value for all selected (Enter or a click outside: apply, Esc: cancel, Tab: next line)"));
		list.Add(Translation.T("Gaze point selected: the coloured Move row moves it on the world's axes"));
		list.Add("<" + Translation.T("Wrench") + ">\n" + Translation.T("left-click: the tools menu on the left of the window, right-click: on the right (horizontal window: above / below); the same click again closes it. Drag it by its empty space; close to the window it docks. Each click remembers its own place; middle-click: back to the default places"));
		list.Add("<" + Translation.T("Right-click") + ">\n" + Translation.T("on the gear: opens the settings under the window (again: closes them)"));
		// 2.1
		list.Insert(0, "<i>\n" + Translation.T("left-click, then click a button: explains that button (Esc, Enter or a click elsewhere: cancel); right-click: this window (drag it anywhere; it opens in its usual place again)"));
		// 2.2
		list.Insert(1, Key("Alt", "Click") + "\n" + Translation.T("on i: explains one button after another until Esc, Enter or a click elsewhere"));
		// 2.0-b25: FK & IK tab
		list.Add("<" + Translation.T("FK & IK") + ">\n" + Translation.T("left box: part on / off; right box: its nodes shown / hidden. Hands: < > or a click on the number (type it) pick a hand pattern; with the FK hand off it shows at once, with the FK hand on the arrow puts it into the FK hand. Animation Ref.: the animation's pose into FK (IK part: the IK handles onto it). IK Mirror / FK Mirror: the pose on screen into the IK handles / into FK. FK & IK: both on at once. Works on all selected characters."));
		// 2.0-b23: Copy/Paste tab
		list.Add("<" + Translation.T("Clipboard slots") + ">\n" + Translation.T("click: picks the slot that the copy and paste buttons use (yellow frame); right-click: picks a filled slot and pastes it at once; middle-click: empties it. B = bones / IK nodes, C = character, O = object, G = global. Copy takes everything; paste sets only the checked parts, on everything selected, as one undo step."));
		list.Add("<" + Translation.T("Character") + ">\n" + Translation.T("Pose = animation, FK / IK, DragDoll on / off, hands, expression, look; State = the outfit worn, clothes, accessories, eyes, mouth, tears, blush, fluids; Position = position and rotation; Dynamics = HSPE's dynamic bones (hair, clothes); Breasts = HSPE's breast dynamics; Blendshapes = HSPE's blend shapes (face, body, clothes). Pose onto the other sex: IK as is, FK matched by bone name, the animation through Animation Retarget when it is installed (else not copied)."));
		list.Add("<" + Translation.T("Global Alignment") + ">\n" + Translation.T("Copy Global takes the world position and rotation of the driving bone, the first IK node, the gaze point or the first object; Paste Global puts the selected ones there (FK bones: rotation only)."));
		list.Add("<" + Translation.T("Reset Transform") + ">\n" + Translation.T("like HSUS: everything selected (objects, bones, IK nodes) goes back to position 0, rotation 0 and scale 1, where it has them"));
		// 2.0-b19: finger spread
		list.Add("<" + Translation.T("Finger spread") + ">\n" + Translation.T("Counter opposite on, two or more fingers of a hand selected: FK X / Y / Z spread them (thumb and little finger turn opposite ways, the fingers between them less; selected fingers of the other hand do the same)"));
		// 2.0-b18: Anim box
		list.Add("<" + Translation.T("Anim") + ">\n" + Translation.T("left-drag: play the animation back and forth; right-drag: animation speed (all selected characters, 0 to 3); middle-click: restart the animation; double-click: type a speed"));
		// 2.0-b14: camera boxes
		list.Add("<" + Translation.T("Tilt") + " / " + Translation.T("FOV") + ">\n" + Translation.T("drag: rolls the camera / widens (right) or narrows (left) the view; middle-click: level again / the game's default view angle"));
		list.Add("<" + Translation.T("Look / Walk") + ">\n" + Translation.T("left-drag: look around from where the camera stands; right-drag: walk (up / down = forward / back, left / right = sideways); Alt+right-drag: fly where the camera looks. The focus point stays where it is (F still centres the selected object), or comes along with \"Move crosshair\" in the box's menu (double-click)."));
		list.Add("<" + Translation.T("Middle-click") + ">\n" + Translation.T("on Look / Walk: turns the camera, where it stands, to face its focus point again"));
		list.Add("<" + Translation.T("Click") + ">\n" + Translation.T("near another selected node: makes it the driving node (yellow ring)"));
		list.Add(Key("Shift", "Click") + "\n" + Translation.T("on a node: adds it to the selection or takes it out"));
		list.Add("<" + Translation.T("Scroll") + ">\n" + Translation.T("over the window: moves the selected bones along their chains"));
		list.Add(Key("Shift", "Scroll") + "\n" + Translation.T("over the window: grows or shrinks each chain"));
		string windowShortcut = Hs1Settings.WindowShortcut;
		if (!string.IsNullOrEmpty(windowShortcut) && !windowShortcut.Trim().Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("<" + windowShortcut.Trim() + ">\n" + Translation.T("opens and closes this window"));
		}
		// hs1.8: plugin name and version at the top
		list.Insert(0, MoveCtrlPlugin.PLUGIN_NAME + " " + MoveCtrlPlugin.PLUGIN_VERSION);
		infoText.text = string.Join("\n\n", list.ToArray());
		// the window is as tall as the vertical main window (2.1: PlaceInfo sets its size); the text scrolls inside it
		float num = InfoWidth - 24f;
		TextGenerationSettings generationSettings = infoText.GetGenerationSettings(new Vector2(num, 0f));
		float num2 = infoText.cachedTextGeneratorForLayout.GetPreferredHeight(infoText.text, generationSettings) / infoText.pixelsPerUnit;
		((Graphic)infoText).rectTransform.sizeDelta = new Vector2(0f, Mathf.Ceil(num2) + 4f);
		if ((Object)(object)infoScroll != (Object)null)
		{
			infoScroll.verticalNormalizedPosition = 1f;
		}
	}

	// Grows the window downwards; everything in it keeps its place from the top edge.
	private void GrowPanel(float dh)
	{
		for (int i = 0; i < ((Transform)movePanel).childCount; i++)
		{
			RectTransform val = ((Transform)movePanel).GetChild(i) as RectTransform;
			if ((Object)(object)val != (Object)null && (Object)(object)val != (Object)(object)flyout && (Object)(object)val != (Object)(object)info && (Object)(object)val != (Object)(object)tools && val.anchorMin.y == val.anchorMax.y && val.anchorMin.y < 1f)
			{
				val.anchoredPosition = val.anchoredPosition + new Vector2(0f, (1f - val.anchorMin.y) * dh);
			}
		}
		movePanel.sizeDelta = movePanel.sizeDelta + new Vector2(0f, dh);
		movePanel.anchoredPosition = movePanel.anchoredPosition - new Vector2(0f, (1f - movePanel.pivot.y) * dh);
	}

	// Ticked = mirror on for the next drag: the saved setting, turned round while the mirror key is held. During a drag it
	// shows the setting that drag uses.
	// 2.0: the Counter opposite switch looks pressed while it is on (or turned on for this drag by the key).
	private void UpdateMirrorBox()
	{
		if ((Object)(object)CounterButton == (Object)null)
		{
			return;
		}
		bool flag = ((gesture.Active || nodeGesture.Active) ? dragMirror : ((ActiveButtonName != "") ? Hs1Settings.Mirror : Hs1Settings.MirrorNow()));
		if (!counterInit || flag != counterShown)
		{
			counterInit = true;
			counterShown = flag;
			ColorBlock colors = ((Selectable)CounterButton).colors;
			colors.normalColor = (flag ? new Color(0.5f, 0.5f, 0.53f, 1f) : counterNormal);
			colors.highlightedColor = (flag ? new Color(0.6f, 0.6f, 0.63f, 1f) : counterHighlight);
			((Selectable)CounterButton).colors = colors;
		}
	}

	// ---- settings flyout ----

	private void BuildFlyout()
	{
		Image component = ((Component)movePanel).GetComponent<Image>();
		RectTransform val = NewRect("SettingsFlyout", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		flyout = val;
		Image component2 = ((Component)val).GetComponent<Image>();
		if ((Object)(object)component != (Object)null)
		{
			component2.sprite = component.sprite;
			component2.type = component.type;
			((Graphic)component2).color = ((Graphic)component).color;
		}
		else
		{
			((Graphic)component2).color = new Color(0.713f, 0.713f, 0.713f, PanelAlpha);
		}
		((Graphic)component2).raycastTarget = true;
		// 2.2-b8: an "Options" heading (the window is dragged by its empty space), one line per option, evenly
		// spaced; the options that depend on the one above them are indented
		Text text = NewText("Heading", (Transform)val, Translation.T("Options"), 15, (TextAnchor)4);
		text.fontStyle = (FontStyle)1;
		((Graphic)text).raycastTarget = false;
		RectTransform rectTransform = ((Graphic)text).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, -4f);
		rectTransform.sizeDelta = new Vector2(0f, 20f);
		// 2.2-b9: an X at the top right, as on the tools menu
		flyoutCloseButton = IconButton("CloseOptions", (Transform)val, UiArt.Cross, new Vector2(0f, 1f), new Vector2(VerticalWidth - 14f, -14f), 15f);
		SmallIconColours(flyoutCloseButton);
		Tint(flyoutCloseButton, GizmoOff);
		((UnityEvent)flyoutCloseButton.onClick).AddListener((UnityAction)delegate
		{
			SetFlyout(false);
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		float num = 26f;
		legacyRow = CheckBox(val, Translation.T("Legacy controls style"), num, Hs1Settings.LegacyControls, delegate(bool v)
		{
			Hs1Settings.LegacyControls = v;
			Hs1Settings.Save("legacyControlsStyle", v);
		}, 0f);
		num += legacyRow.height + 1f;
		hingeRow = CheckBox(val, Translation.T("Joint hinge"), num, Hs1Settings.HingeLock, delegate(bool v)
		{
			Hs1Settings.HingeLock = v;
			Hs1Settings.Save("jointHinge", v);
			UpdateCheckEnabled();
		}, 0f);
		num += hingeRow.height + 1f;
		limitsRow = CheckBox(val, Translation.T("Joint rotation limits"), num, Hs1Settings.JointLimits, delegate(bool v)
		{
			Hs1Settings.JointLimits = v;
			Hs1Settings.Save("jointRotationLimits", v);
		}, 16f);
		num += limitsRow.height + 1f;
		// 2.2-b10: Move crosshair on look/walk moved to the Look / Walk box's menu (double-click)
		driverCircleRow = CheckBox(val, Translation.T("Driving node circle"), num, Hs1Settings.DriverCircle, delegate(bool v)
		{
			Hs1Settings.DriverCircle = v;
			Hs1Settings.Save("drivingNodeCircle", v);
		}, 0f);
		num += driverCircleRow.height + 1f;
		singleClickRow = CheckBox(val, Translation.T("Single-click to type"), num, Hs1Settings.SingleClickType, delegate(bool v)
		{
			Hs1Settings.SingleClickType = v;
			Hs1Settings.Save("singleClickToType", v);
		}, 0f);
		num += singleClickRow.height + 1f;
		horizontalRow = CheckBox(val, Translation.T("Horizontal window"), num, Hs1Settings.Horizontal, delegate(bool v)
		{
			Hs1Settings.Horizontal = v;
			Hs1Settings.Save("horizontalWindow", v);
			UpdateCheckEnabled();
			SetHorizontal(v);
		}, 0f);
		num += horizontalRow.height + 1f;
		// 2.2-b10: Compact window, for both layouts
		compactRow = CheckBox(val, Translation.T("Compact window"), num, Hs1Settings.Compact, delegate(bool v)
		{
			SetCompact(v);
		}, 0f);
		num += compactRow.height + 1f + 4f;
		flyoutHeight = num;
		UpdateCheckEnabled();
		SetFlyout(false);
	}

	// 2.2-b8: indent >= 0: a settings row (narrower margins, one line; indent = how far an option that depends on
	// the one above it is moved in); -1: the tools menu's rows as before
	private CheckRow CheckBox(RectTransform parent, string text, float top, bool value, Action<bool> changed, float indent = -1f)
	{
		bool flag = indent >= 0f;
		float num = (flag ? (10f + indent) : 9f);
		CheckRow row = new CheckRow();
		// 2.2-b9: settings rows can have several lines (a "\n" in the label); the box stays level with the first
		int num2 = (flag ? text.Split('\n').Length : 1);
		row.height = 21f + 16f * (float)(num2 - 1);
		Vector2 anchor = (flag ? new Vector2(0f, 1f) : new Vector2(0f, 0.5f));
		Vector2 pos = (flag ? new Vector2(num, -10.5f) : new Vector2(num, 0f));
		RectTransform val = NewRect("Check", (Transform)parent, typeof(CanvasRenderer), typeof(Image), typeof(Button));
		val.anchorMin = new Vector2(0f, 1f);
		val.anchorMax = new Vector2(1f, 1f);
		val.pivot = new Vector2(0.5f, 1f);
		val.anchoredPosition = new Vector2(0f, 0f - top);
		val.sizeDelta = new Vector2(flag ? (-6f) : (-14f), row.height);
		Image component = ((Component)val).GetComponent<Image>();
		((Graphic)component).color = new Color(1f, 1f, 1f, 0f);
		((Graphic)component).raycastTarget = true;
		row.button = ((Component)val).GetComponent<Button>();
		((Selectable)row.button).transition = (Selectable.Transition)0;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)row.button).navigation = navigation;
		row.box = NewImage("Box", (Transform)val, UiArt.Box, Color.white);
		SetRect(((Graphic)row.box).rectTransform, anchor, pos, new Vector2(16f, 16f));
		row.tick = NewImage("Tick", (Transform)val, UiArt.Tick, TextOn);
		SetRect(((Graphic)row.tick).rectTransform, anchor, pos, new Vector2(14f, 14f));
		row.label = NewText("Label", (Transform)val, text, 14, (TextAnchor)(flag ? 0 : 3));
		RectTransform rectTransform = ((Graphic)row.label).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 0f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.offsetMin = new Vector2(flag ? (23f + indent) : 24f, 0f);
		rectTransform.offsetMax = new Vector2(0f, flag ? (-2.5f) : 0f);
		// lines as written: a label a little longer than the row may reach into the margin
		if (flag)
		{
			row.label.horizontalOverflow = (HorizontalWrapMode)1;
			row.label.resizeTextForBestFit = false;
		}
		row.value = value;
		((Behaviour)row.tick).enabled = value;
		((UnityEvent)row.button.onClick).AddListener((UnityAction)delegate
		{
			if (row.enabled)
			{
				row.value = !row.value;
				((Behaviour)row.tick).enabled = row.value;
				changed(row.value);
			}
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		return row;
	}

	// Joint rotation limits only works while Joint hinge is on.
	private void UpdateCheckEnabled()
	{
		EnableRow(limitsRow, Hs1Settings.HingeLock);

	}

	private void EnableRow(CheckRow row, bool on)
	{
		if (row != null)
		{
			row.enabled = on;
			((Selectable)row.button).interactable = on;
			((Graphic)row.label).color = (on ? TextOn : TextOff);
			((Graphic)row.box).color = (on ? Color.white : new Color(1f, 1f, 1f, 0.45f));
			((Graphic)row.tick).color = new Color(TextOn.r, TextOn.g, TextOn.b, on ? 1f : 0.45f);
		}
	}

	private static void MakeHorizontal(Slider s)
	{
		s.direction = (Slider.Direction)0;
		Transform transform = ((Component)s).transform;
		RectTransform val = (RectTransform)transform.Find("Background");
		if ((Object)(object)val != (Object)null)
		{
			val.anchorMin = new Vector2(0f, 0.25f);
			val.anchorMax = new Vector2(1f, 0.75f);
			val.anchoredPosition = Vector2.zero;
			val.sizeDelta = Vector2.zero;
		}
		RectTransform val2 = (RectTransform)transform.Find("Fill Area");
		if ((Object)(object)val2 != (Object)null)
		{
			val2.anchorMin = new Vector2(0f, 0.25f);
			val2.anchorMax = new Vector2(1f, 0.75f);
			val2.anchoredPosition = new Vector2(-5f, 0f);
			val2.sizeDelta = new Vector2(-20f, 0f);
			RectTransform val3 = (RectTransform)((Transform)val2).Find("Fill");
			if ((Object)(object)val3 != (Object)null)
			{
				val3.sizeDelta = new Vector2(10f, 0f);
				// 2.2-b7: back from the compact window's upright slider
				CrossAxis(val3, false);
			}
		}
		RectTransform val4 = (RectTransform)transform.Find("Handle Slide Area");
		if ((Object)(object)val4 != (Object)null)
		{
			val4.anchorMin = Vector2.zero;
			val4.anchorMax = Vector2.one;
			val4.anchoredPosition = Vector2.zero;
			val4.sizeDelta = new Vector2(-20f, 0f);
			RectTransform val5 = (RectTransform)((Transform)val4).Find("Handle");
			if ((Object)(object)val5 != (Object)null)
			{
				val5.sizeDelta = new Vector2(20f, 0f);
				CrossAxis(val5, false);
			}
		}
	}

	// 2.0: with an icon (Resources\Icons\<icon>.png) the label is a picture and the slider is longer.
	// 2.1: returns its parts (icon or label, slider, reset button), which the horizontal layout moves.
	private RectTransform[] SliderRow(RectTransform parent, Slider slider, string label, float top, Func<float> defaultValue, string icon = null)
	{
		RectTransform rectTransform0;
		Sprite sprite = ((icon != null) ? Icons.Get(icon) : null);
		float num = (((Object)(object)sprite != (Object)null) ? 34f : 56f);
		if ((Object)(object)sprite != (Object)null)
		{
			// 2.0-b13: icons are white shapes, shown in the window's text colour
			Image image = NewImage("SliderIcon", (Transform)parent, sprite, TextOn);
			image.preserveAspect = true;
			SetRect(((Graphic)image).rectTransform, new Vector2(0f, 1f), new Vector2(17f, 0f - top - 11f), new Vector2(20f, 20f));
			rectTransform0 = ((Graphic)image).rectTransform;
		}
		else
		{
			Text val = NewText("SliderLabel", (Transform)parent, label, 14, (TextAnchor)5);
			RectTransform rectTransform = ((Graphic)val).rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(0f, 1f);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.anchoredPosition = new Vector2(4f, 0f - top);
			rectTransform.sizeDelta = new Vector2(46f, 22f);
			rectTransform0 = rectTransform;
		}
		RectTransform val2 = (RectTransform)((Component)slider).transform;
		((Transform)val2).SetParent((Transform)parent, false);
		((Transform)val2).localRotation = Quaternion.identity;
		((Transform)val2).localScale = Vector3.one;
		val2.anchorMin = new Vector2(0f, 1f);
		val2.anchorMax = new Vector2(1f, 1f);
		val2.pivot = new Vector2(0f, 1f);
		val2.anchoredPosition = new Vector2(num, 0f - top - 1f);
		val2.sizeDelta = new Vector2(0f - num - 34f, 20f);
		MakeHorizontal(slider);
		Button button = IconButton("ResetSlider", (Transform)parent, Icons.Get("reset") ?? UiArt.Reset, new Vector2(1f, 1f), new Vector2(-17f, 0f - top - 11f), 17f);
		ColorBlock colors = ((Selectable)button).colors;
		colors.normalColor = TextOn;
		colors.highlightedColor = new Color(0.12f, 0.12f, 0.14f, 1f);
		colors.pressedColor = new Color(0.55f, 0.55f, 0.58f, 1f);
		((Selectable)button).colors = colors;
		((UnityEvent)button.onClick).AddListener((UnityAction)delegate
		{
			slider.value = defaultValue();
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		// 2.2-b3: middle-click on the slider resets it too (the compact window has no reset buttons)
		EventTrigger sliderTrigger = ((Component)slider).gameObject.GetComponent<EventTrigger>() ?? ((Component)slider).gameObject.AddComponent<EventTrigger>();
		if (sliderTrigger.triggers == null)
		{
			sliderTrigger.triggers = new List<EventTrigger.Entry>();
		}
		sliderTrigger.triggers.Add(NewEntry(EventTriggerType.PointerDown, delegate(BaseEventData data)
		{
			if ((int)((PointerEventData)data).button == 2)
			{
				slider.value = defaultValue();
			}
		}));
		return new RectTransform[3] { rectTransform0, val2, (RectTransform)((Component)button).transform };
	}

	private void SetFlyout(bool open)
	{
		// 2.2-b6: opens in its usual place again
		if (open)
		{
			flyoutMoved = false;
		}
		flyoutOpen = open;
		if ((Object)(object)flyout != (Object)null)
		{
			((Component)flyout).gameObject.SetActive(open);
			if (open)
			{
				PlaceFlyout();
			}
		}
		if ((Object)(object)GearButton != (Object)null)
		{
			ColorBlock colors = ((Selectable)GearButton).colors;
			colors.normalColor = (open ? Color.white : new Color(0.82f, 0.82f, 0.82f, 1f));
			((Selectable)GearButton).colors = colors;
		}
	}

	// Above the window (next to the gear) when it fits on the screen, otherwise below it.
	private void PlaceFlyout()
	{
		if ((Object)(object)flyout == (Object)null)
		{
			return;
		}
		// 2.2-b6: dragged somewhere by the user
		if (PlaceMovedFlyout())
		{
			return;
		}
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		float num = flyoutHeight * ((Transform)movePanel).lossyScale.y;
		bool flag = (flyoutForceBelow ? (array[0].y - num - 4f >= 0f || array[1].y + num + 4f > (float)Screen.height) : (array[1].y + num + 4f > (float)Screen.height && array[0].y - num - 4f >= 0f));
		// 2.1: as wide as the vertical window in both layouts, level with the window's left edge
		flyoutBelow = flag;
		PutBeside(flyout, FlyoutX(array), flag ? (0f - movePanel.rect.height - 3f) : (flyoutHeight + 3f), VerticalWidth, flyoutHeight);
	}

	// ---- 2.0: box helpers ----

	private static void Box(Button b, int col, int row, int colSpan, int rowSpan)
	{
		Place((RectTransform)((Component)b).transform, col, row, colSpan, rowSpan);
	}

	private static void Tint(Button b, Color c)
	{
		Graphic targetGraphic = ((Selectable)b).targetGraphic;
		if ((Object)(object)targetGraphic != (Object)null)
		{
			targetGraphic.color = c;
		}
	}

	// The axis letter (or arrows text) in the upper part of a box, with a picture around it (turning arcs for
	// rotate, four arrows for scale); the lower part keeps a line for the box's value.
	private void MakeAxisLabel(Button b, string axis, Sprite deco)
	{
		Text val = MainText(b);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		val.text = axis;
		SetRect(((Graphic)val).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 7f), new Vector2(46f, 20f));
		FitText(val);
		if ((Object)(object)deco != (Object)null)
		{
			Color color = ((Graphic)val).color;
			Image image = NewImage("Arcs", ((Component)b).transform, deco, new Color(color.r, color.g, color.b, color.a));
			// 2.0-b13: the scale arrows reach into the corners of the box
			bool flag = (Object)(object)deco != (Object)(object)UiArt.Arcs;
			image.preserveAspect = flag;
			SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, flag ? 6f : 7f), flag ? new Vector2(46f, 31f) : new Vector2(38f, 21f));
			AddExtra(b, (Graphic)(object)image);
		}
		AddValueText(b);
	}

	// "Orbit" on top, a dot between turning arcs below.
	private void MakeOrbitLabel(Button b, string label)
	{
		Text val = MainText(b);
		if ((Object)(object)val == (Object)null)
		{
			return;
		}
		val.text = label;
		SetRect(((Graphic)val).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 9f), new Vector2(46f, 18f));
		FitText(val);
		Text text = NewText("Dot", ((Component)b).transform, "•", val.fontSize, (TextAnchor)4);
		((Graphic)text).color = ((Graphic)val).color;
		SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -9f), new Vector2(20f, 18f));
		Color color = ((Graphic)val).color;
		Image image = NewImage("Arcs", ((Component)b).transform, UiArt.Arcs, new Color(color.r, color.g, color.b, color.a));
		SetRect(((Graphic)image).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -9f), new Vector2(36f, 20f));
		AddExtra(b, (Graphic)(object)image);
		// 2.0-b7: the pinned pivot's name shows here (the dot and arcs are hidden then)
		AddValueText(b);
	}

	// The icon (Resources\Icons\<icon>.png) in the upper part, or the text label when there is no icon.
	private void MakeIconLabel(Button b, string icon, string label)
	{
		if (!SetIcon(b, icon, new Vector2(40f, 26f), 6f))
		{
			SetLabel(b, label);
		}
		AddValueText(b);
	}

	private void AddValueText(Button b)
	{
		Text text = NewText("Value", ((Component)b).transform, "", 12, (TextAnchor)4);
		SetRect(((Graphic)text).rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(48f, 14f));
		text.resizeTextMaxSize = 12;
		valueTexts[b] = text;
	}

	// ---- 2.0: tools menu (wrench), beside the window like the info window ----

	private void BuildTools()
	{
		Image component = ((Component)movePanel).GetComponent<Image>();
		RectTransform val = NewRect("ToolsFlyout", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		tools = val;
		Image component2 = ((Component)val).GetComponent<Image>();
		if ((Object)(object)component != (Object)null)
		{
			component2.sprite = component.sprite;
			component2.type = component.type;
			((Graphic)component2).color = ((Graphic)component).color;
		}
		else
		{
			((Graphic)component2).color = new Color(0.713f, 0.713f, 0.713f, PanelAlpha);
		}
		((Graphic)component2).raycastTarget = true;
		// 2.0-b25: two tabs, Copy/Paste and FK & IK
		BuildTabs(val);
		Image image = NewImage("TabLine", (Transform)val, null, new Color(0.15f, 0.15f, 0.17f, 0.35f));
		RectTransform rectTransform = ((Graphic)image).rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = new Vector2(0f, -26.5f);
		rectTransform.sizeDelta = new Vector2(-12f, 1f);
		// 2.0-b23: clipboard slots, Bones, Character, Object, Global Alignment, Reset Transform
		BuildClipboard(clipPage);
		BuildFkIk(fkPage);
		// 2.2-b3: handle buttons and close X at the bottom, on both tabs
		BuildToolsBottomRow(val);
		// 2.1: dragged by its empty space, docks to the window
		InitToolsDrag();
		// 2.1: the settings are drawn over the tools menu (the info window, pop-ups and input boxes come later still)
		((Transform)flyout).SetAsLastSibling();
		SetTools(false);
	}

	private void SetTools(bool open)
	{
		toolsOpen = open;
		if ((Object)(object)tools != (Object)null)
		{
			((Component)tools).gameObject.SetActive(open);
			if (open)
			{
				PlaceTools();
			}
		}
		if ((Object)(object)ToolsButton != (Object)null)
		{
			ColorBlock colors = ((Selectable)ToolsButton).colors;
			colors.normalColor = (open ? Color.white : new Color(0.82f, 0.82f, 0.82f, 1f));
			((Selectable)ToolsButton).colors = colors;
		}
		if (infoOpen && (Object)(object)info != (Object)null)
		{
			PlaceInfo();
		}
	}

	// ---- 2.0: pop-up message over a button, for 1.35 seconds ----

	private void BuildToast()
	{
		toast = NewRect("Toast", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)toast).GetComponent<Image>();
		component.sprite = UiArt.RoundBox;
		component.type = (Image.Type)1;
		((Graphic)component).color = new Color(0.16f, 0.16f, 0.18f, 0.92f);
		((Graphic)component).raycastTarget = false;
		toastText = NewText("Text", (Transform)toast, "", 13, (TextAnchor)4);
		toastText.resizeTextForBestFit = false;
		((Graphic)toastText).color = Color.white;
		RectTransform rectTransform = ((Graphic)toastText).rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		((Component)toast).gameObject.SetActive(false);
	}

	private void ShowToast(string message, Button near, float seconds = 1.35f)
	{
		if ((Object)(object)toast == (Object)null || (Object)(object)toastText == (Object)null)
		{
			return;
		}
		// 2.2-b8: back from the help layer (StartHelp puts its hint over the blue outlines)
		if ((Object)(object)((Transform)toast).parent != (Object)(object)movePanel)
		{
			((Transform)toast).SetParent((Transform)movePanel, false);
		}
		toastText.text = message;
		((Component)toast).gameObject.SetActive(true);
		((Transform)toast).SetAsLastSibling();
		float num = Mathf.Ceil(toastText.preferredWidth) + 18f;
		float width = movePanel.rect.width;
		Vector2 anchoredPosition = new Vector2(width / 2f, horizontal ? 3f : (0f - IconRowY + 17f));
		float num2 = 0f;
		float num3 = width;
		if ((Object)(object)near != (Object)null)
		{
			RectTransform rectTransform = (RectTransform)((Component)near).transform;
			if ((Object)(object)((Transform)rectTransform).parent == (Object)(object)movePanel)
			{
				anchoredPosition = rectTransform.anchoredPosition + new Vector2(0f, rectTransform.sizeDelta.y / 2f + 3f);
			}
			else
			{
				// 2.0-b23: a box in the tools menu: over its top edge, kept inside the tools menu
				Rect rect = movePanel.rect;
				Vector3[] array = new Vector3[4];
				rectTransform.GetWorldCorners(array);
				Vector3 val = ((Transform)movePanel).InverseTransformPoint((array[1] + array[2]) / 2f);
				anchoredPosition = new Vector2(val.x - rect.xMin, val.y - rect.yMax + 3f);
				RectTransform rectTransform2 = ((Transform)rectTransform).parent as RectTransform;
				if ((Object)(object)rectTransform2 != (Object)null)
				{
					rectTransform2.GetWorldCorners(array);
					num2 = ((Transform)movePanel).InverseTransformPoint(array[0]).x - rect.xMin;
					num3 = ((Transform)movePanel).InverseTransformPoint(array[2]).x - rect.xMin;
				}
			}
		}
		anchoredPosition.x = Mathf.Clamp(anchoredPosition.x, num2 + num / 2f + 2f, Mathf.Max(num2 + num / 2f + 2f, num3 - num / 2f - 2f));
		toast.anchorMin = new Vector2(0f, 1f);
		toast.anchorMax = new Vector2(0f, 1f);
		toast.pivot = new Vector2(0.5f, 0f);
		toast.anchoredPosition = anchoredPosition;
		// 2.1: one more line, 16 units taller
		float num4 = 22f + 16f * (float)(message.Split('\n').Length - 1);
		toast.sizeDelta = new Vector2(num, num4);
		toastUntil = Time.unscaledTime + seconds;
		// 2.1: at the top of the screen (a button in the title bar or the horizontal window's upper row): under the button
		Vector3[] array2 = new Vector3[4];
		toast.GetWorldCorners(array2);
		if (array2[1].y > (float)Screen.height)
		{
			RectTransform rectTransform3 = (((Object)(object)near != (Object)null) ? ((RectTransform)((Component)near).transform) : movePanel);
			toast.anchoredPosition = anchoredPosition - new Vector2(0f, rectTransform3.rect.height + num4 + 6f);
		}
	}

	private void UpdateToast()
	{
		if ((Object)(object)toast != (Object)null && ((Component)toast).gameObject.activeSelf && Time.unscaledTime >= toastUntil)
		{
			HideToast();
		}
	}

	private void HideToast()
	{
		if ((Object)(object)toast != (Object)null)
		{
			((Component)toast).gameObject.SetActive(false);
			if ((Object)(object)((Transform)toast).parent != (Object)(object)movePanel)
			{
				((Transform)toast).SetParent((Transform)movePanel, false);
			}
		}
	}

	// ---- 2.0: the window sticks to the screen edges while dragged ----

	private void SnapPanel()
	{
		if ((Object)(object)movePanel == (Object)null)
		{
			return;
		}
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		float num = 0f;
		float num2 = 0f;
		if (Mathf.Abs(array[0].x) <= SnapPixels)
		{
			num = 0f - array[0].x;
		}
		else if (Mathf.Abs((float)Screen.width - array[2].x) <= SnapPixels)
		{
			num = (float)Screen.width - array[2].x;
		}
		if (Mathf.Abs(array[0].y) <= SnapPixels)
		{
			num2 = 0f - array[0].y;
		}
		else if (Mathf.Abs((float)Screen.height - array[1].y) <= SnapPixels)
		{
			num2 = (float)Screen.height - array[1].y;
		}
		if (num != 0f || num2 != 0f)
		{
			((Transform)movePanel).position = ((Transform)movePanel).position + new Vector3(num, num2, 0f);
		}
	}

	// ---- 2.0: node size: one size for every character's and item's FK spheres, tied to the game's slider ----
	// The game's FK size slider (Kinematics, FK) only resizes the selected character and keeps its value when
	// another one is selected. Move Controller's slider sets the same value on all of them, moves the game's
	// slider along, follows the game's slider, and puts the size on each character or item when it is selected.

	private static bool PlayerPrefsHas(string key)
	{
		try
		{
			return PlayerPrefs.HasKey(key);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void OnSizeSlider(float v)
	{
		if (sizeLinking)
		{
			return;
		}
		sizeChosen = true;
		ApplyFkSizeAll(v);
		if (!sizeSync && (Object)(object)gameSizeSlider != (Object)null)
		{
			sizeSync = true;
			try
			{
				gameSizeSlider.value = v;
			}
			catch (Exception)
			{
			}
			finally
			{
				sizeSync = false;
			}
		}
		try
		{
			PlayerPrefs.SetFloat(SizeKey, v);
		}
		catch (Exception)
		{
		}
	}

	private void OnGameSizeSlider(float v)
	{
		if (sizeSync || sizeLinking || (Object)(object)sizeSlider == (Object)null)
		{
			return;
		}
		sizeSync = true;
		try
		{
			sizeSlider.value = v;
		}
		finally
		{
			sizeSync = false;
		}
	}

	private static void ApplyFkSizeAll(float v)
	{
		if (!Singleton<global::Studio.Studio>.IsInstance())
		{
			return;
		}
		foreach (ObjectCtrlInfo value in Singleton<global::Studio.Studio>.Instance.dicObjectCtrl.Values)
		{
			ApplyFkSize(value, v);
		}
	}

	private static void ApplyFkSize(ObjectCtrlInfo o, float v)
	{
		List<BoneInfo> list = null;
		OCIChar val = o as OCIChar;
		if (val != null)
		{
			list = val.listBones;
		}
		else
		{
			OCIItem val2 = o as OCIItem;
			if (val2 != null)
			{
				list = val2.listBones;
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (BoneInfo item in list)
		{
			if (item != null && (Object)(object)item.guideObject != (Object)null)
			{
				item.guideObject.scaleRate = v;
			}
		}
	}

	private void UpdateSizeLink()
	{
		if ((Object)(object)gameSizeSlider == (Object)null && !sizeLinkGaveUp && Time.unscaledTime >= sizeLinkNext)
		{
			sizeLinkNext = Time.unscaledTime + 1f;
			LinkGameSize();
		}
		ObjectCtrlInfo objectCtrlInfo = ((AllSelected.Count > 0) ? AllSelected[0] : null);
		if (objectCtrlInfo != lastSized)
		{
			lastSized = objectCtrlInfo;
			if (objectCtrlInfo != null && sizeChosen && (Object)(object)sizeSlider != (Object)null)
			{
				ApplyFkSize(objectCtrlInfo, sizeSlider.value);
			}
		}
	}

	// Finds the game's FK size slider (MPCharCtrl.fkInfo.sliderSize; both not public) and takes its range.
	private void LinkGameSize()
	{
		try
		{
			FieldInfo field = typeof(MPCharCtrl).GetField("fkInfo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field == null)
			{
				sizeLinkGaveUp = true;
				Debug.LogWarning((object)"[MoveController] the game's FK size slider was not found; the node size slider works on its own");
				return;
			}
			MPCharCtrl[] array = Resources.FindObjectsOfTypeAll<MPCharCtrl>();
			foreach (MPCharCtrl obj in array)
			{
				object value = field.GetValue(obj);
				if (value == null)
				{
					continue;
				}
				FieldInfo field2 = value.GetType().GetField("sliderSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				Slider slider = ((field2 != null) ? (field2.GetValue(value) as Slider) : null);
				if ((Object)(object)slider != (Object)null)
				{
					gameSizeSlider = slider;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			sizeLinkGaveUp = true;
			Debug.LogWarning((object)("[MoveController] node size link failed: " + ex.Message));
			return;
		}
		if ((Object)(object)gameSizeSlider == (Object)null)
		{
			sizeLinkTries++;
			if (sizeLinkTries >= 30)
			{
				sizeLinkGaveUp = true;
			}
			return;
		}
		float value2 = gameSizeSlider.value;
		sizeLinking = true;
		try
		{
			sizeSlider.minValue = gameSizeSlider.minValue;
			sizeSlider.maxValue = gameSizeSlider.maxValue;
			sizeDefault = value2;
			sizeSlider.value = (sizeChosen ? PlayerPrefs.GetFloat(SizeKey, value2) : value2);
		}
		finally
		{
			sizeLinking = false;
		}
		((UnityEvent<float>)(object)gameSizeSlider.onValueChanged).AddListener((UnityAction<float>)OnGameSizeSlider);
		if (sizeChosen)
		{
			OnSizeSlider(sizeSlider.value);
		}
		Debug.Log((object)("[MoveController] node size slider linked to the game's FK size slider (" + gameSizeSlider.minValue + " to " + gameSizeSlider.maxValue + ")"));
	}

	// ---- 2.0-b7: Orbit ----
	//  Left-drag: the selected characters / items travel around the pivot and turn along (one rigid group);
	//  right-drag: they travel but keep facing the same way. Pivot: the pinned node, or the first selected
	//  object (which stays). Ctrl+click: pin the selected bone / item node / IK node / object as the pivot, or
	//  release the pin. Double-click: axis menu (X / Y / Z, Local = the pivot's axes, Global = the world's).
	private Button InitOrbitButton(Button button)
	{
		orbitAxis = Mathf.Clamp(PlayerPrefsInt(OrbitAxisKey, 1), 0, 2);
		orbitLocal = PlayerPrefsInt(OrbitLocalKey, 0) == 1;
		orbitMode = Mathf.Clamp(PlayerPrefsInt(OrbitModeKey, orbitLocal ? 0 : 1), 0, 2);
		EventTrigger eventTrigger = TriggerOf(button);
		eventTrigger.triggers.Add(getScrollTrigger());
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.InitializePotentialDrag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			orbitPending = false;
			if (((Selectable)button).interactable && !Busy && (int)pointerEventData.button != 2 && !CtrlHeld() && CanOrbit())
			{
				pointerEventData.useDragThreshold = false;
				// the drag starts when the mouse moves, so a click / double-click never locks the cursor
				orbitPending = true;
				orbitPendingInput = pointerEventData.button;
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.Drag, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if (orbitPending && pointerEventData.button == orbitPendingInput && !Busy)
			{
				orbitPending = false;
				if (orbitGesture.Begin(AllSelected, orbitPin, (int)pointerEventData.button == 0, orbitAxis, orbitMode == 0, orbitMode == 2, CrosshairPos(), CrosshairAxis(orbitAxis)))
				{
					gestureButton = button;
					gestureInput = pointerEventData.button;
					LockCursor();
					pressColor(button);
				}
			}
			if (orbitGesture.Active && (Object)(object)gestureButton == (Object)(object)button && pointerEventData.button == gestureInput)
			{
				orbitGesture.Update(ScaledMouse(), moveObjectService.RotationSpeed);
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerUp, delegate(BaseEventData data)
		{
			orbitPending = false;
			if (orbitGesture.Active && (Object)(object)gestureButton == (Object)(object)button && ((PointerEventData)data).button == gestureInput)
			{
				FinishGesture();
			}
		}));
		eventTrigger.triggers.Add(NewEntry(EventTriggerType.PointerClick, delegate(BaseEventData data)
		{
			PointerEventData pointerEventData = (PointerEventData)data;
			if ((int)pointerEventData.button == 2 || Busy)
			{
				return;
			}
			if ((int)pointerEventData.button == 0 && CtrlHeld())
			{
				TogglePin();
			}
			else if (pointerEventData.clickCount >= 2)
			{
				// 2.0-b8: right-double-click too
				SetOrbitMenu(!((Component)orbitMenu).gameObject.activeSelf);
			}
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		}));
		// 2.0-b8: middle-click pins / releases the pivot as well
		AddMiddleClick(eventTrigger, button, TogglePin);
		return button;
	}

	private static int PlayerPrefsInt(string key, int def)
	{
		try
		{
			return PlayerPrefs.GetInt(key, def);
		}
		catch (Exception)
		{
			return def;
		}
	}

	private bool CanOrbit()
	{
		return objectsOnly && AllSelected.Count >= ((orbitPin != null || orbitMode == 2) ? 1 : 2);
	}

	// 2.0-b9: Crosshair axes follow the camera but stay level with the ground: X = the camera's right (objects
	// come closer and go further as they orbit), Z = the camera's forward (they draw a circle in the view),
	// Y = straight up.
	private static Vector3 CrosshairAxis(int axisIndex)
	{
		if (axisIndex == 1)
		{
			return Vector3.up;
		}
		Camera main = Camera.main;
		if ((Object)(object)main == (Object)null)
		{
			return (axisIndex == 0) ? Vector3.right : Vector3.forward;
		}
		Transform transform = ((Component)main).transform;
		Vector3 val = transform.right;
		val.y = 0f;
		if (val.sqrMagnitude < 1E-06f)
		{
			// rolled on its side: take the level part of the camera's up instead
			val = Vector3.Cross(transform.up, Vector3.up);
		}
		val.Normalize();
		if (axisIndex == 0)
		{
			return val;
		}
		// level forward, square to the level right (works when looking straight down too)
		return Vector3.Cross(val, Vector3.up).normalized;
	}

	// The camera's focus point (the crosshair).
	private static Vector3 CrosshairPos()
	{
		try
		{
			return Singleton<global::Studio.Studio>.Instance.cameraCtrl.targetPos;
		}
		catch (Exception)
		{
			return Vector3.zero;
		}
	}

	// Ctrl+click on Orbit: pins the selected bone (the driving one) / IK node / first selected object as the
	// pivot; with a pivot pinned it is released.
	private void TogglePin()
	{
		if (orbitPin != null)
		{
			orbitPin = null;
			UpdateOrbitLabel();
			ShowToast(Translation.T("Orbit pivot released"), OrbitButton);
			return;
		}
		Transform transform = null;
		if (fkSelected && fkManagerService.ActiveBone != null && (Object)(object)fkManagerService.ActiveBone.guideObject != (Object)null)
		{
			transform = fkManagerService.ActiveBone.guideObject.transformTarget;
		}
		else if (ikSelected.Count > 0 && (Object)(object)ikSelected[0] != (Object)null)
		{
			transform = ikSelected[0].transformTarget;
		}
		else if (AllSelected.Count > 0 && (Object)(object)AllSelected[0].guideObject != (Object)null)
		{
			transform = AllSelected[0].guideObject.transformTarget;
		}
		if ((Object)(object)transform == (Object)null)
		{
			return;
		}
		orbitPin = transform;
		orbitPinName = ShortName(((Object)transform).name);
		UpdateOrbitLabel();
		ShowToast(Translation.T("Orbit pivot:") + " " + orbitPinName, OrbitButton);
		Debug.Log((object)("[MoveController] orbit pivot pinned: " + ((Object)transform).name));
	}

	private static string ShortName(string name)
	{
		if (name == null)
		{
			return "";
		}
		if (name.StartsWith("cf_J_") || name.StartsWith("cm_J_"))
		{
			name = name.Substring(5);
		}
		return (name.Length > 12) ? name.Substring(0, 12) : name;
	}

	// With a pin: its name under "Orbit" (in place of the dot and arcs).
	private void UpdateOrbitLabel()
	{
		if ((Object)(object)OrbitButton == (Object)null)
		{
			return;
		}
		bool flag = orbitPin != null;
		orbitPinShown = flag;
		Transform transform = ((Component)OrbitButton).transform;
		Transform val = transform.Find("Dot");
		Transform val2 = transform.Find("Arcs");
		if ((Object)(object)val != (Object)null)
		{
			((Component)val).gameObject.SetActive(!flag);
		}
		if ((Object)(object)val2 != (Object)null)
		{
			((Component)val2).gameObject.SetActive(!flag);
		}
		Text value;
		if (valueTexts.TryGetValue(OrbitButton, out value))
		{
			value.text = (flag ? orbitPinName : "");
		}
	}

	// The axis menu (2.0-b8 layout): Local / Global, Crosshair, a line, X / Y / Z, then the tick (take over) and
	// the X (drop the changes), beside the Orbit box.
	private void BuildOrbitMenu()
	{
		orbitMenu = NewRect("OrbitMenu", (Transform)movePanel, typeof(CanvasRenderer), typeof(Image));
		Image component = ((Component)orbitMenu).GetComponent<Image>();
		component.sprite = UiArt.RoundBox;
		component.type = (Image.Type)1;
		((Graphic)component).color = new Color(0.22f, 0.22f, 0.24f, 0.95f);
		((Graphic)component).raycastTarget = true;
		orbitMenu.anchorMin = new Vector2(0f, 1f);
		orbitMenu.anchorMax = new Vector2(0f, 1f);
		orbitMenu.pivot = new Vector2(0f, 0.5f);
		orbitMenu.sizeDelta = new Vector2(134f, 96f);
		RectTransform rectTransform = (RectTransform)((Component)OrbitButton).transform;
		orbitMenu.anchoredPosition = new Vector2(4f, rectTransform.anchoredPosition.y);
		// option: x, top, width
		float[,] array = new float[6, 3]
		{
			{ 6f, 11f, 62f },
			{ 68f, 11f, 62f },
			{ 6f, 31f, 120f },
			{ 6f, 56f, 40f },
			{ 47f, 56f, 40f },
			{ 88f, 56f, 40f }
		};
		for (int i = 0; i < 6; i++)
		{
			int index = i;
			RectTransform rectTransform2 = MenuButton(new Vector2(array[i, 0], array[i, 1]), new Vector2(array[i, 2], 20f), delegate
			{
				if (index < 3)
				{
					menuMode = index;
				}
				else
				{
					menuAxis = index - 3;
				}
				RefreshOrbitMenu();
			});
			Text text = NewText("Text", (Transform)rectTransform2, "", 14, (TextAnchor)3);
			text.resizeTextForBestFit = false;
			((Graphic)text).color = new Color(0.92f, 0.92f, 0.92f, 1f);
			RectTransform rectTransform3 = ((Graphic)text).rectTransform;
			rectTransform3.anchorMin = Vector2.zero;
			rectTransform3.anchorMax = Vector2.one;
			rectTransform3.offsetMin = Vector2.zero;
			rectTransform3.offsetMax = Vector2.zero;
			orbitMenuTexts.Add(text);
		}
		Image image = NewImage("Line", (Transform)orbitMenu, null, new Color(1f, 1f, 1f, 0.25f));
		RectTransform rectTransform4 = ((Graphic)image).rectTransform;
		rectTransform4.anchorMin = new Vector2(0f, 1f);
		rectTransform4.anchorMax = new Vector2(1f, 1f);
		rectTransform4.pivot = new Vector2(0.5f, 0.5f);
		rectTransform4.anchoredPosition = new Vector2(0f, -44f);
		rectTransform4.sizeDelta = new Vector2(-12f, 1f);
		RectTransform rectTransform5 = MenuButton(new Vector2(22f, 77f), new Vector2(30f, 20f), delegate
		{
			CloseOrbitMenu(true);
		});
		Image image2 = NewImage("Tick", (Transform)rectTransform5, UiArt.Tick, new Color(0.92f, 0.92f, 0.92f, 1f));
		SetRect(((Graphic)image2).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
		RectTransform rectTransform6 = MenuButton(new Vector2(82f, 77f), new Vector2(30f, 20f), delegate
		{
			CloseOrbitMenu(false);
		});
		Image image3 = NewImage("Cross", (Transform)rectTransform6, UiArt.Cross, new Color(0.92f, 0.92f, 0.92f, 1f));
		SetRect(((Graphic)image3).rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f));
		((Component)orbitMenu).gameObject.SetActive(false);
	}

	// A clickable area in the menu (top-left corner at pos, measured from the menu's top-left).
	private RectTransform MenuButton(Vector2 pos, Vector2 size, Action onClick, RectTransform menu = null)
	{
		RectTransform rectTransform = NewRect("Option", (Transform)(menu ?? orbitMenu), typeof(CanvasRenderer), typeof(Image), typeof(Button));
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 0.5f);
		rectTransform.anchoredPosition = new Vector2(pos.x, 0f - pos.y);
		rectTransform.sizeDelta = size;
		Image component = ((Component)rectTransform).GetComponent<Image>();
		((Graphic)component).color = new Color(1f, 1f, 1f, 0f);
		Button component2 = ((Component)rectTransform).GetComponent<Button>();
		((Selectable)component2).transition = (Selectable.Transition)0;
		Navigation navigation = default(Navigation);
		navigation.mode = (Navigation.Mode)0;
		((Selectable)component2).navigation = navigation;
		((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
		{
			onClick();
			EventSystem.current.SetSelectedGameObject((GameObject)null);
		});
		return rectTransform;
	}

	private void RefreshOrbitMenu()
	{
		string[] array = new string[6]
		{
			Translation.T("Local"),
			Translation.T("Global"),
			Translation.T("Crosshair"),
			"X",
			"Y",
			"Z"
		};
		for (int i = 0; i < orbitMenuTexts.Count && i < 6; i++)
		{
			bool flag = ((i < 3) ? (menuMode == i) : (menuAxis == i - 3));
			orbitMenuTexts[i].text = (flag ? "● " : "○ ") + array[i];
		}
	}

	private void SetOrbitMenu(bool open)
	{
		if ((Object)(object)orbitMenu == (Object)null)
		{
			return;
		}
		if (open)
		{
			SetLookMenu(false);
		}
		if (!open)
		{
			CloseOrbitMenu(true);
			return;
		}
		menuMode = orbitMode;
		menuAxis = orbitAxis;
		((Component)orbitMenu).gameObject.SetActive(true);
		((Transform)orbitMenu).SetAsLastSibling();
		RefreshOrbitMenu();
	}

	// accept = take over the menu's choice (tick, Enter, a click outside); false = drop it (X, Esc).
	private void CloseOrbitMenu(bool accept)
	{
		if ((Object)(object)orbitMenu == (Object)null || !((Component)orbitMenu).gameObject.activeSelf)
		{
			return;
		}
		((Component)orbitMenu).gameObject.SetActive(false);
		if (!accept)
		{
			return;
		}
		orbitMode = menuMode;
		orbitAxis = menuAxis;
		orbitLocal = orbitMode == 0;
		try
		{
			PlayerPrefs.SetInt(OrbitModeKey, orbitMode);
			PlayerPrefs.SetInt(OrbitAxisKey, orbitAxis);
			PlayerPrefs.SetInt(OrbitLocalKey, orbitLocal ? 1 : 0);
			PlayerPrefs.Save();
		}
		catch (Exception)
		{
		}
	}

	// A click outside the menu and the Orbit box, or Enter, takes the choice over; Esc drops it.
	private void UpdateOrbitMenuClose()
	{
		if ((Object)(object)orbitMenu == (Object)null || !((Component)orbitMenu).gameObject.activeSelf)
		{
			return;
		}
		if (!IsVisible)
		{
			CloseOrbitMenu(false);
		}
		else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
		{
			CloseOrbitMenu(true);
		}
		else if (Input.GetKeyDown(KeyCode.Escape))
		{
			inputGuardUntil = Time.frameCount + 10;
			CloseOrbitMenu(false);
		}
		else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
		{
			Vector2 screen = (Vector2)Input.mousePosition;
			if (!Contains(orbitMenu, screen) && !Contains((RectTransform)((Component)OrbitButton).transform, screen))
			{
				CloseOrbitMenu(true);
			}
		}
	}

	// ---- 2.0-b7: driving node marker ----
	// With two or more bones (or IK nodes) selected, a ring on the screen marks the driving one: the game's
	// selected node, whose rings the game turns. A plain click near another selected node's centre makes it the
	// driving node (the selection stays).

	private void BuildMarker()
	{
		marker = NewRect("DriverMarker", ((Component)GUI).transform);
		marker.anchorMin = new Vector2(0.5f, 0.5f);
		marker.anchorMax = new Vector2(0.5f, 0.5f);
		marker.pivot = new Vector2(0.5f, 0.5f);
		marker.sizeDelta = new Vector2(64f, 64f);
		// 2.0-b8: one thin ring that stretches with the marker (its size follows the node's distance)
		Image image = NewImage("Ring", (Transform)marker, UiArt.Ring, new Color(1f, 0.85f, 0.15f, 1f));
		RectTransform rectTransform = ((Graphic)image).rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		((Transform)marker).SetAsFirstSibling();
		((Component)marker).gameObject.SetActive(false);
		// placed after everything has moved this frame (camera and bones move in LateUpdate), right before the
		// windows are drawn, so it doesn't trail
		Canvas.willRenderCanvases += OnWillRenderCanvases;
	}

	private GuideObject Driver()
	{
		if (fkSelected)
		{
			if (fkManagerService.SelectedCount() >= 2 && fkManagerService.ActiveBone != null)
			{
				return fkManagerService.ActiveBone.guideObject;
			}
			return null;
		}
		return (ikSelected.Count >= 2) ? ikSelected[0] : null;
	}

	// 2.0-b20: the frame the ring was last placed from willRenderCanvases, and whether an error was logged
	private int markerFrame = -10;

	private bool markerErrorLogged;

	private bool markerShownLogged;

	private readonly HashSet<string> markerWhyLogged = new HashSet<string>();

	private void MarkerWhy(string why)
	{
		if (markerWhyLogged.Count < 8 && markerWhyLogged.Add(why))
		{
			Debug.Log((object)("[MoveController] driving node ring hidden: " + why + " (Unity " + Application.unityVersion + ")"));
		}
	}

	private void OnWillRenderCanvases()
	{
		if ((Object)(object)this == (Object)null)
		{
			return;
		}
		markerFrame = Time.frameCount;
		SafeUpdateMarker();
		// 2.0-b29: Animation Ref. for characters following the Animation Retargeter
		try
		{
			RunRenderCopies();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] Animation Ref.: " + ex.Message));
		}
	}

	// 2.0-b20: when willRenderCanvases has not run for a few frames (seen under Unity 6 / StudioNeoModern?), the
	// ring is placed from LateUpdate instead.
	private void MarkerFallback()
	{
		if (Time.frameCount - markerFrame > 2)
		{
			SafeUpdateMarker();
		}
	}

	private void SafeUpdateMarker()
	{
		try
		{
			UpdateMarker();
		}
		catch (Exception ex)
		{
			if (!markerErrorLogged)
			{
				markerErrorLogged = true;
				Debug.LogWarning((object)("[MoveController] driving node ring: " + ex));
			}
		}
	}

	// The camera Studio draws the scene with (Camera.main can be another camera in modded / newer builds).
	private static Camera SceneCamera()
	{
		try
		{
			if (Singleton<global::Studio.Studio>.IsInstance() && (Object)(object)Singleton<global::Studio.Studio>.Instance.cameraCtrl != (Object)null)
			{
				Camera mainCmaera = Singleton<global::Studio.Studio>.Instance.cameraCtrl.mainCmaera;
				if ((Object)(object)mainCmaera != (Object)null && ((Behaviour)mainCmaera).isActiveAndEnabled)
				{
					return mainCmaera;
				}
			}
		}
		catch (Exception)
		{
		}
		return Camera.main;
	}

	// World radius of the ring: three quarters of NodesConstraints' circles (0.01), so the two don't overlap.
	private const float MarkerRadius = 0.0075f;

	private void UpdateMarker()
	{
		if ((Object)(object)marker == (Object)null)
		{
			if (IsVisible && (Object)(object)Driver() != (Object)null)
			{
				MarkerWhy("the ring was not built");
			}
			return;
		}
		// 2.2-b10: Options > Driving node circle off hides it
		GuideObject guideObject = ((IsVisible && Hs1Settings.DriverCircle) ? Driver() : null);
		Camera main = SceneCamera();
		bool flag = (Object)(object)guideObject != (Object)null && (Object)(object)guideObject.transformTarget != (Object)null && (Object)(object)main != (Object)null && GuideShown(guideObject);
		// 2.0-b21: why the ring stays hidden while there is a driving node (Unity 6 / StudioNeoModern), once each
		if (!flag && (Object)(object)guideObject != (Object)null)
		{
			if ((Object)(object)main == (Object)null)
			{
				MarkerWhy("no scene camera");
			}
			else if ((Object)(object)guideObject.transformTarget == (Object)null)
			{
				MarkerWhy("node has no target");
			}
			else
			{
				bool axis = true;
				try
				{
					axis = !Singleton<global::Studio.Studio>.IsInstance() || Singleton<global::Studio.Studio>.Instance.workInfo == null || Singleton<global::Studio.Studio>.Instance.workInfo.visibleAxis;
				}
				catch (Exception)
				{
				}
				MarkerWhy("node counted as hidden (active " + ((Component)guideObject).gameObject.activeInHierarchy + ", visible " + guideObject.visible + ", axis button " + axis + ")");
			}
		}
		Vector3 val = Vector3.zero;
		if (flag)
		{
			val = main.WorldToScreenPoint(guideObject.transformTarget.position);
			flag = val.z > 0f;
			if (!flag)
			{
				MarkerWhy("node behind the camera " + ((Object)main).name + " (z " + val.z + ")");
			}
		}
		Vector2 val2 = Vector2.zero;
		if (flag)
		{
			Camera val3 = (((int)GUI.renderMode == 0) ? null : GUI.worldCamera);
			flag = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)((Component)GUI).transform, new Vector2(val.x, val.y), val3, out val2);
			if (!flag)
			{
				MarkerWhy("screen point not on the window canvas (" + GUI.renderMode + ", camera " + (((Object)(object)val3 != (Object)null) ? ((Object)val3).name : "none") + ")");
			}
		}
		if (((Component)marker).gameObject.activeSelf != flag)
		{
			((Component)marker).gameObject.SetActive(flag);
		}
		if (flag)
		{
			((Transform)marker).localPosition = new Vector3(val2.x, val2.y, 0f);
			Vector3 val4 = main.WorldToScreenPoint(guideObject.transformTarget.position + ((Component)main).transform.right * MarkerRadius);
			float num = new Vector2(val4.x - val.x, val4.y - val.y).magnitude * 2f;
			float num2 = ((GUI.scaleFactor > 0.01f) ? GUI.scaleFactor : 1f);
			num = Mathf.Clamp(num, 14f, 80f) / num2;
			// scaled rather than resized: a resize would redraw the ring a frame late
			((Transform)marker).localScale = new Vector3(num / 64f, num / 64f, 1f);
			if (!markerShownLogged)
			{
				markerShownLogged = true;
				Debug.Log((object)("[MoveController] driving node ring shown (Unity " + Application.unityVersion + ", camera " + ((Object)main).name + ", canvas " + GUI.renderMode + ", hook " + ((Time.frameCount - markerFrame <= 2) ? "willRenderCanvases" : "LateUpdate") + ")"));
			}
		}
	}

	// 2.0-b15: the ring hides with its node: FK / IK turned off for that part (the node's object is switched off),
	// the node hidden, or all nodes hidden with the game's axis button.
	private static bool GuideShown(GuideObject g)
	{
		if (!((Component)g).gameObject.activeInHierarchy || !g.visible)
		{
			return false;
		}
		try
		{
			if (Singleton<global::Studio.Studio>.IsInstance() && Singleton<global::Studio.Studio>.Instance.workInfo != null && !Singleton<global::Studio.Studio>.Instance.workInfo.visibleAxis && NodesNotDrawn(g))
			{
				return false;
			}
		}
		catch (Exception)
		{
		}
		return true;
	}

	// 2.0-b22: the axis button switches off the camera that draws the nodes (CameraControl.subCamera); the setting
	// alone is not enough: StudioNeoModern (Unity 6) leaves it off while the nodes are drawn another way. So the
	// nodes count as hidden only when that camera is off and the scene camera does not draw their layer either.
	private static readonly Dictionary<GuideObject, int> guideLayers = new Dictionary<GuideObject, int>();

	private static bool NodesNotDrawn(GuideObject g)
	{
		CameraControl cameraCtrl = Singleton<global::Studio.Studio>.Instance.cameraCtrl;
		Camera val = (((Object)(object)cameraCtrl != (Object)null) ? cameraCtrl.subCamera : null);
		if ((Object)(object)val != (Object)null && ((Behaviour)val).isActiveAndEnabled)
		{
			return false;
		}
		int value;
		if (!guideLayers.TryGetValue(g, out value))
		{
			Renderer componentInChildren = ((Component)g).GetComponentInChildren<Renderer>(true);
			value = (((Object)(object)componentInChildren != (Object)null) ? ((Component)componentInChildren).gameObject.layer : ((Component)g).gameObject.layer);
			if (guideLayers.Count > 2000)
			{
				guideLayers.Clear();
			}
			guideLayers[g] = value;
		}
		Camera val2 = SceneCamera();
		if ((Object)(object)val2 != (Object)null && (val2.cullingMask & (1 << value)) != 0)
		{
			return false;
		}
		return true;
	}

	// Is the mouse over any other on-screen window (the game's or another plugin's)?
	private static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

	private static bool OverOtherUI()
	{
		EventSystem current = EventSystem.current;
		if ((Object)(object)current == (Object)null)
		{
			return false;
		}
		PointerEventData pointerEventData = new PointerEventData(current);
		pointerEventData.position = (Vector2)Input.mousePosition;
		uiHits.Clear();
		current.RaycastAll(pointerEventData, uiHits);
		foreach (RaycastResult uiHit in uiHits)
		{
			if (uiHit.module is GraphicRaycaster)
			{
				return true;
			}
		}
		return false;
	}

	// 2.0-b8: a click on another selected node's sphere (from Hs1Patches): it becomes the driving node and the
	// selection stays. False when the node is not part of a multiple selection (the game handles the click).
	internal bool OnSelectedNodeClick(GuideObject guide)
	{
		MarkNodeClick();
		if (Busy || (Object)(object)guide == (Object)null)
		{
			return false;
		}
		GuideObject guideObject = Driver();
		if ((Object)(object)guideObject == (Object)null)
		{
			return false;
		}
		bool flag = (fkSelected ? fkManagerService.InSetGuide(guide) : ikSelected.Contains(guide));
		if (!flag)
		{
			return false;
		}
		if ((Object)(object)guide != (Object)(object)guideObject)
		{
			OnHandlePress(guide);
			Debug.Log((object)("[MoveController] driving node: " + NodeName(guide)));
		}
		return true;
	}

	private void SwitchDriverNear(Vector2 screen)
	{
		Camera main = SceneCamera();
		if ((Object)(object)main == (Object)null || Busy)
		{
			return;
		}
		GuideObject guideObject = Driver();
		if ((Object)(object)guideObject == (Object)null)
		{
			return;
		}
		List<GuideObject> list = new List<GuideObject>();
		if (fkSelected)
		{
			foreach (BoneInfo activeBoneInfo in fkManagerService.getActiveBoneInfos())
			{
				list.Add(activeBoneInfo.guideObject);
			}
		}
		else
		{
			list.AddRange(ikSelected);
		}
		float num = Mathf.Max(16f, 28f * (float)Screen.height / 1080f);
		GuideObject guideObject2 = null;
		foreach (GuideObject item in list)
		{
			if ((Object)(object)item == (Object)null || (Object)(object)item.transformTarget == (Object)null)
			{
				continue;
			}
			Vector3 val = main.WorldToScreenPoint(item.transformTarget.position);
			if (!(val.z <= 0f))
			{
				float magnitude = (new Vector2(val.x, val.y) - screen).magnitude;
				if (magnitude < num)
				{
					num = magnitude;
					guideObject2 = item;
				}
			}
		}
		if ((Object)(object)guideObject2 == (Object)null || (Object)(object)guideObject2 == (Object)(object)guideObject)
		{
			return;
		}
		OnHandlePress(guideObject2);
		Debug.Log((object)("[MoveController] driving node: " + NodeName(guideObject2)));
	}

	// ---- window position (remembered between sessions) ----

	// 2.0-b31: the window's place is kept as where its top-left corner is on the screen (a fraction of the screen's
	// width and height), in UserData\modprefs.ini ([MoveController] windowLeft / windowTop), and the window is put
	// back there whenever its size on the screen changes: when NeoUIManager (or anything else) rescales the UI,
	// also while the game is starting, or when the screen size changes. It is then kept fully on the screen
	// (never sent back to its default place). Older builds' windowX / windowY (or PlayerPrefs) are read once.
	private bool hasScreenPlace;

	private Vector2 screenPlace;

	private Vector3 placedScale;

	private Vector2 placedScreen;

	private int placeFrame = -1;

	private static string InvText(float f)
	{
		return f.ToString("R", CultureInfo.InvariantCulture);
	}

	private static bool TryPref(string key, out float value)
	{
		value = 0f;
		try
		{
			// 2.2-b8: window.ini (UiStore)
			return UiStore.Has(key) && float.TryParse(UiStore.Get(key), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
		}
		catch (Exception)
		{
			return false;
		}
	}

	// The top-left corner on the screen, in pixels.
	private Vector2 PanelTopLeft()
	{
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		return new Vector2(array[1].x, array[1].y);
	}

	private void SavePanelPosition()
	{
		if ((Object)(object)movePanel == (Object)null || Screen.width <= 0 || Screen.height <= 0)
		{
			return;
		}
		Vector2 val = PanelTopLeft();
		screenPlace = new Vector2(val.x / (float)Screen.width, val.y / (float)Screen.height);
		hasScreenPlace = true;
		try
		{
			// 2.1: the horizontal window has its own place
			UiStore.Set(LayoutKey("windowLeft"), InvText(screenPlace.x));
			UiStore.Set(LayoutKey("windowTop"), InvText(screenPlace.y));
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] could not save the window position: " + ex.Message));
		}
	}

	private void LoadPanelPosition()
	{
		// 2.1: the horizontal window starts where the vertical one was until it is moved itself
		if (horizontal && TryPref(LayoutKey("windowLeft"), out var value0) && TryPref(LayoutKey("windowTop"), out var value00))
		{
			screenPlace = new Vector2(value0, value00);
			hasScreenPlace = true;
			return;
		}
		if (TryPref("windowLeft", out var value) && TryPref("windowTop", out var value2))
		{
			screenPlace = new Vector2(value, value2);
			hasScreenPlace = true;
			return;
		}
		// older builds: the place in the window's own units (taken over once the UI has its size)
		try
		{
			if (TryPref("windowX", out var value3) && TryPref("windowY", out var value4))
			{
				movePanel.anchoredPosition = new Vector2(value3, value4);
			}
			else if (PlayerPrefs.HasKey(PosKeyX) && PlayerPrefs.HasKey(PosKeyY))
			{
				movePanel.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(PosKeyX), PlayerPrefs.GetFloat(PosKeyY));
			}
		}
		catch (Exception)
		{
		}
	}

	// When the window is shown: placed a few frames later (and again whenever its size on the screen changes).
	private void ClampPanel()
	{
		placeFrame = Time.frameCount + 3;
	}

	// From LateUpdate.
	private void UpdatePlacement()
	{
		if ((Object)(object)movePanel == (Object)null || !((Component)movePanel).gameObject.activeInHierarchy || grab)
		{
			return;
		}
		Vector3 lossyScale = ((Transform)movePanel).lossyScale;
		Vector2 val = new Vector2((float)Screen.width, (float)Screen.height);
		bool flag = lossyScale != placedScale || val != placedScreen;
		if (flag)
		{
			// wait until the size has stopped changing for a few frames
			placedScale = lossyScale;
			placedScreen = val;
			placeFrame = Time.frameCount + 3;
			return;
		}
		if (placeFrame >= 0 && Time.frameCount >= placeFrame)
		{
			placeFrame = -1;
			PlacePanel();
		}
	}

	private void PlacePanel()
	{
		if (Screen.width <= 0 || Screen.height <= 0)
		{
			return;
		}
		FitToScreen();
		if (hasScreenPlace)
		{
			Vector2 val = PanelTopLeft();
			Vector2 val2 = new Vector2(screenPlace.x * (float)Screen.width, screenPlace.y * (float)Screen.height);
			((Transform)movePanel).position = ((Transform)movePanel).position + new Vector3(val2.x - val.x, val2.y - val.y, 0f);
		}
		// fully on the screen (the top-left corner first, when the window is larger than the screen)
		Vector3[] array = new Vector3[4];
		movePanel.GetWorldCorners(array);
		float num = 0f;
		float num2 = 0f;
		if (array[2].x > (float)Screen.width)
		{
			num = (float)Screen.width - array[2].x;
		}
		if (array[0].x + num < 0f)
		{
			num = 0f - array[0].x;
		}
		if (array[0].y < 0f)
		{
			num2 = 0f - array[0].y;
		}
		if (array[1].y + num2 > (float)Screen.height)
		{
			num2 = (float)Screen.height - array[1].y;
		}
		if (num != 0f || num2 != 0f)
		{
			((Transform)movePanel).position = ((Transform)movePanel).position + new Vector3(num, num2, 0f);
		}
		if (!hasScreenPlace)
		{
			// older builds' place, now that the UI has its size
			SavePanelPosition();
		}
	}
}
