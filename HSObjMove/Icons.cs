using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HSObjMove;

using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

// 2.0: button icons from PNG files built into the DLL (Resources\Icons\<name>.png in the project).
// A missing icon returns null and the button shows its text label instead.
internal static class Icons
{
	private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

	internal static Sprite Get(string name)
	{
		Sprite value;
		if (cache.TryGetValue(name, out value))
		{
			return value;
		}
		value = null;
		try
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("HSObjMove.icons." + name + ".png"))
			{
				if (stream != null)
				{
					byte[] array = new byte[stream.Length];
					int num = 0;
					while (num < array.Length)
					{
						int num2 = stream.Read(array, num, array.Length - num);
						if (num2 <= 0)
						{
							break;
						}
						num += num2;
					}
					Texture2D val = new Texture2D(2, 2, TextureFormat.ARGB32, false);
					if (val.LoadImage(array))
					{
						val.filterMode = FilterMode.Bilinear;
						val.wrapMode = TextureWrapMode.Clamp;
						val.hideFlags = HideFlags.HideAndDontSave;
						value = Sprite.Create(val, new Rect(0f, 0f, (float)val.width, (float)val.height), new Vector2(0.5f, 0.5f), 100f);
						value.hideFlags = HideFlags.HideAndDontSave;
					}
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("[MoveController] icon " + name + ": " + ex.Message));
		}
		cache[name] = value;
		return value;
	}
}
