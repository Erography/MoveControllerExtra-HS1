// Move Controller Extra 2.1 by EroGraphy. License: MIT (see LICENSE). Copyright (c) 2026 EroGraphy.
// Based on Move Controller by Mikke, ExtraMoveAxis by ManlyMarco and ExtraMoveAxisPlus by Freelancer604. Ideas from
// ExtraMoveAxis Plus, ExtraMoveAxis Pro by asdf (Cerezita's workshop) and VNGE SceneSaveState by Keitaro and CountD360.
// The DLL keeps its old name, MoveController.dll.
using System.Linq;
using IllusionPlugin;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HSObjMove;

// HS1 build fix: names the decompiler left ambiguous or unqualified.
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

public class MoveCtrlPlugin : IEnhancedPlugin, IPlugin
{
	public const string PLUGIN_NAME = "Move Controller Extra";

	// Release 2.2 (test builds 2.2-b1 to 2.2-b11). Before: release 2.1 (test builds 2.1-b1 to 2.1-b3), release 2.0
	// (test builds 2.0-b1 to 2.0-b34) and the HS1 fix builds of Move Controller 1.4.2 (1.4.2-hs1.1 to hs1.9).
	public const string PLUGIN_VERSION = "2.2";

	public static string[] SceneFilter = new string[1] { "Studio" };

	public string Name => PLUGIN_NAME;

	public string Version => PLUGIN_VERSION;

	public string[] Filter => new string[2] { "StudioNEO_32", "StudioNEO_64" };

	public void OnLevelWasLoaded(int level)
	{
		StartMod();
	}

	public static void StartMod()
	{
		string[] sceneFilter = SceneFilter;
		Scene activeScene = SceneManager.GetActiveScene();
		if (sceneFilter.Contains(activeScene.name))
		{
			new GameObject("Move Controller").AddComponent<MoveCtrlWindow>();
		}
	}

	public static void Bootstrap()
	{
		GameObject val = GameObject.Find("Move Controller");
		if ((Object)(object)val != (Object)null)
		{
			Object.DestroyImmediate((Object)(object)val);
		}
		StartMod();
	}

	public void OnApplicationStart()
	{
		Debug.Log((object)("[MoveController] " + PLUGIN_NAME + " " + PLUGIN_VERSION + " loaded"));
	}

	public void OnUpdate()
	{
	}

	public void OnLateUpdate()
	{
	}

	public void OnApplicationQuit()
	{
	}

	public void OnLevelWasInitialized(int level)
	{
	}

	public void OnFixedUpdate()
	{
	}
}
