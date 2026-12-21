using System;
using UnityEngine;

namespace HSObjMove;

// HS1 fix build: small pictures made in code for the new window parts (gear, close, checkboxes, reset arrow,
// rotation arcs, rainbow strip). Each is made once. Icons are white masks; Image.color gives them their colour.
internal static class UiArt
{
	private static Sprite gear;

	private static Sprite close;

	private static Sprite box;

	private static Sprite tick;

	private static Sprite reset;

	private static Sprite arcs;

	private static Sprite rainbowXYZ;

	private static Sprite tile;

	private static Sprite cross;

	private static Sprite infoGlyph;

	// hs1.4: rounded square tile behind the title bar i and x; the x and i signs on it
	internal static Sprite Tile => tile ?? (tile = Mask(32, 32, InTile));

	internal static Sprite Cross => cross ?? (cross = Mask(64, 64, InCross));

	internal static Sprite InfoGlyph => infoGlyph ?? (infoGlyph = Mask(64, 64, InInfo));

	private static bool InTile(float x, float y)
	{
		float num = Mathf.Max(Mathf.Abs(x - 16f) - 9f, 0f);
		float num2 = Mathf.Max(Mathf.Abs(y - 16f) - 9f, 0f);
		return num * num + num2 * num2 <= 49f;
	}

	private static bool InCross(float x, float y)
	{
		return Seg(x, y, 14f, 14f, 50f, 50f) <= 5.5f || Seg(x, y, 14f, 50f, 50f, 14f) <= 5.5f;
	}

	private static bool InInfo(float x, float y)
	{
		float num = x - 32f;
		float num2 = y - 51f;
		if (num * num + num2 * num2 <= 42.25f)
		{
			return true;
		}
		if (Mathf.Abs(x - 33f) <= 5f && y >= 10f && y <= 40f)
		{
			return true;
		}
		if (x >= 23f && x <= 33f && y >= 35f && y <= 40f)
		{
			return true;
		}
		return x >= 22f && x <= 44f && y >= 8f && y <= 13f;
	}

	private static Sprite rainbowXZ;

	// 2.0: wrench (tools menu), four outward arrows around the axis letter (scale boxes), a solid
	// rounded box with soft corners that can be stretched (pop-up messages).
	private static Sprite wrench;

	private static Sprite scaleArrows;

	private static Sprite roundBox;

	private static Sprite roundFrame;

	internal static Sprite Wrench => wrench ?? (wrench = Mask(64, 64, InWrench));

	// 2.2: pencil (title bar, edit layout) and a mouse with three buttons (C R P box)
	private static Sprite pencil;

	internal static Sprite Pencil => pencil ?? (pencil = Mask(64, 64, InPencil));

	// 2.2-b5: padlock for the fixed parts in edit mode
	private static Sprite lockIcon;

	internal static Sprite Lock => lockIcon ?? (lockIcon = Mask(64, 64, InLock));

	private static bool InLock(float x, float y)
	{
		if (x >= 14f && x <= 50f && y >= 6f && y <= 34f)
		{
			return true;
		}
		float num = x - 32f;
		float num2 = y - 38f;
		float num3 = Mathf.Sqrt(num * num + num2 * num2);
		if (y >= 34f && num3 <= 14f && num3 >= 8f)
		{
			return true;
		}
		return y >= 30f && y <= 38f && (Mathf.Abs(x - 21f) <= 3f || Mathf.Abs(x - 43f) <= 3f);
	}

	private static Sprite mouse;

	internal static Sprite Mouse => mouse ?? (mouse = Mask(64, 64, InMouse));

	// Diagonal pencil, tip at the bottom left; a thin cut marks the ferrule near the top end.
	private static bool InPencil(float x, float y)
	{
		float num = (x + y) / 2f;
		float num2 = Mathf.Abs(x - y) * 0.70710677f;
		if (num >= 20f && num <= 53f)
		{
			if (num >= 44f && num <= 46.5f)
			{
				return false;
			}
			return num2 <= 7f;
		}
		if (num >= 7f && num < 20f)
		{
			return num2 <= 7f * (num - 7f) / 13f;
		}
		return false;
	}

	// Outline of a mouse body with a line under the buttons and two lines between them (2.2-b4: wider, shorter).
	private static bool InMouse(float x, float y)
	{
		float num = Mathf.Max(Mathf.Abs(x - 32f) - 5f, 0f);
		float num2 = Mathf.Max(Mathf.Abs(y - 32f) - 10f, 0f);
		float num3 = Mathf.Sqrt(num * num + num2 * num2) - 13f;
		if (num3 > 0f)
		{
			return false;
		}
		if (num3 > -3.6f)
		{
			return true;
		}
		if (Mathf.Abs(y - 34f) <= 1.8f)
		{
			return true;
		}
		return y > 34f && (Mathf.Abs(x - 26f) <= 1.8f || Mathf.Abs(x - 38f) <= 1.8f);
	}

	// 2.0-b7: ring for the driving-node marker
	private static Sprite ring;

	private static Sprite dot;

	private static Sprite circle;

	private static Sprite triLeft;

	private static Sprite chevLeft;

	private static Sprite chevRight;

	// 2.0-b25: FK & IK tab: switch circle (ring + dot), apply arrow and step chevrons (y grows upwards)
	internal static Sprite Dot => dot ?? (dot = Mask(32, 32, (float x, float y) => (x - 16f) * (x - 16f) + (y - 16f) * (y - 16f) <= 196f));

	internal static Sprite Circle => circle ?? (circle = Mask(32, 32, (float x, float y) =>
	{
		float num = Mathf.Sqrt((x - 16f) * (x - 16f) + (y - 16f) * (y - 16f));
		return num <= 15f && num >= 12f;
	}));

	internal static Sprite TriLeft => triLeft ?? (triLeft = Mask(32, 32, (float x, float y) => InTri(x, y, new Vector2(5f, 16f), new Vector2(27f, 4f), new Vector2(27f, 28f))));

	internal static Sprite ChevLeft => chevLeft ?? (chevLeft = Mask(32, 32, (float x, float y) => Seg(x, y, 20f, 5f, 11f, 16f) <= 2.6f || Seg(x, y, 11f, 16f, 20f, 27f) <= 2.6f));

	internal static Sprite ChevRight => chevRight ?? (chevRight = Mask(32, 32, (float x, float y) => Seg(x, y, 12f, 5f, 21f, 16f) <= 2.6f || Seg(x, y, 21f, 16f, 12f, 27f) <= 2.6f));

	internal static Sprite Ring => ring ?? (ring = Mask(64, 64, InRing, true));

	private static bool InRing(float x, float y)
	{
		float num = x - 32f;
		float num2 = y - 32f;
		float num3 = num * num + num2 * num2;
		// 2.0-b8: thinner (r 28.5 to 31 of 32)
		return num3 <= 961f && num3 >= 812.25f;
	}

	internal static Sprite ScaleArrows => scaleArrows ?? (scaleArrows = Mask(96, 54, InScaleArrows));

	internal static Sprite RoundBox => roundBox ?? (roundBox = MakeRoundBox());

	// Handle from the bottom left to the head at the top right; the head is a disc with a bite out of it.
	private static bool InWrench(float x, float y)
	{
		float num = x - 43f;
		float num2 = y - 43f;
		float num3 = x - 51f;
		float num4 = y - 51f;
		if (num * num + num2 * num2 <= 169f && num3 * num3 + num4 * num4 > 64f)
		{
			return true;
		}
		return Seg(x, y, 13f, 13f, 38f, 38f) <= 6f;
	}

	// Four short arrows pointing out from the centre gap, along the diagonals.
	private static bool InScaleArrows(float x, float y)
	{
		for (int i = 0; i < 4; i++)
		{
			float num = ((i == 0 || i == 3) ? (-1f) : 1f);
			float num2 = ((i < 2) ? 1f : (-1f));
			Vector2 val = new Vector2(num, num2 * 0.62f).normalized;
			Vector2 val2 = new Vector2(48f, 27f) + val * 17f;
			Vector2 val3 = new Vector2(48f, 27f) + val * 31f;
			if (Seg(x, y, val2.x, val2.y, val3.x - val.x * 4f, val3.y - val.y * 4f) <= 1.9f)
			{
				return true;
			}
			Vector2 val4 = new Vector2(0f - val.y, val.x);
			if (InTri(x, y, val3, val3 - val * 9f + val4 * 5.5f, val3 - val * 9f - val4 * 5.5f))
			{
				return true;
			}
		}
		return false;
	}

	// 32 x 32 white rounded square with an 11 pixel border, so Image type Sliced keeps the corners round.
	private static Sprite MakeRoundBox()
	{
		Color32[] array = new Color32[1024];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float num = Mathf.Max(Mathf.Abs((float)j + 0.5f - 16f) - 6f, 0f);
				float num2 = Mathf.Max(Mathf.Abs((float)i + 0.5f - 16f) - 6f, 0f);
				float num3 = Mathf.Sqrt(num * num + num2 * num2) - 9f;
				array[i * 32 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(Mathf.Clamp01(0.5f - num3) * 255f));
			}
		}
		Texture2D val = new Texture2D(32, 32, TextureFormat.ARGB32, false);
		val.SetPixels32(array);
		val.filterMode = FilterMode.Bilinear;
		val.wrapMode = TextureWrapMode.Clamp;
		val.hideFlags = HideFlags.HideAndDontSave;
		val.Apply();
		Sprite obj = Sprite.Create(val, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(11f, 11f, 11f, 11f));
		obj.hideFlags = HideFlags.HideAndDontSave;
		return obj;
	}

	// 2.0-b24: the outline of a rounded square (2 units wide, corner radius 6), sliced: the picked clipboard slot.
	internal static Sprite RoundFrame => roundFrame ?? (roundFrame = MakeRoundFrame(6f, 2f));

	// 2.1: thinner, with the boxes' corners: the buttons that can be explained (i button)
	private static Sprite thinFrame;

	internal static Sprite ThinFrame => thinFrame ?? (thinFrame = MakeRoundFrame(4.5f, 1.4f));

	private static Sprite MakeRoundFrame(float radius, float stroke)
	{
		const int size = 24;
		Color32[] array = new Color32[size * size];
		float half = (float)size / 2f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float ax = Mathf.Abs((float)j + 0.5f - half) - (half - radius);
				float ay = Mathf.Abs((float)i + 0.5f - half) - (half - radius);
				float d = new Vector2(Mathf.Max(ax, 0f), Mathf.Max(ay, 0f)).magnitude + Mathf.Min(Mathf.Max(ax, ay), 0f) - radius;
				float alpha = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + stroke);
				array[i * size + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(alpha * 255f));
			}
		}
		Texture2D val = new Texture2D(size, size, TextureFormat.ARGB32, false);
		val.SetPixels32(array);
		val.filterMode = FilterMode.Bilinear;
		val.wrapMode = TextureWrapMode.Clamp;
		val.hideFlags = HideFlags.HideAndDontSave;
		val.Apply();
		Sprite obj = Sprite.Create(val, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(9f, 9f, 9f, 9f));
		obj.hideFlags = HideFlags.HideAndDontSave;
		return obj;
	}

	internal static Sprite Gear => gear ?? (gear = Mask(64, 64, InGear));

	internal static Sprite Close => close ?? (close = Mask(64, 64, InClose));

	internal static Sprite Tick => tick ?? (tick = Mask(32, 32, InTick));

	internal static Sprite Reset => reset ?? (reset = Mask(64, 64, InReset));

	internal static Sprite Arcs => arcs ?? (arcs = Mask(96, 54, InArcs));

	internal static Sprite Box => box ?? (box = MakeBox());

	// Free Rotate strip: rainbow without yellow (Bands); Move XZ strip red -> blue (X, Z).
	internal static Sprite RainbowXYZ => rainbowXYZ ?? (rainbowXYZ = MakeRainbow(false));

	internal static Sprite RainbowXZ => rainbowXZ ?? (rainbowXZ = MakeRainbow(true));

	private static Sprite ToSprite(Texture2D t)
	{
		t.filterMode = FilterMode.Bilinear;
		t.wrapMode = TextureWrapMode.Clamp;
		t.hideFlags = HideFlags.HideAndDontSave;
		t.Apply();
		Sprite obj = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
		obj.hideFlags = HideFlags.HideAndDontSave;
		return obj;
	}

	// A white picture from a shape test (point inside?), y counted from the bottom, 3x3 samples per pixel.
	private static Sprite Mask(int w, int h, Func<float, float, bool> inside, bool mipmaps = false)
	{
		Color32[] array = new Color32[w * h];
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				int num = 0;
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						if (inside((float)j + ((float)l + 0.5f) / 3f, (float)i + ((float)k + 0.5f) / 3f))
						{
							num++;
						}
					}
				}
				array[i * w + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(num * 255 / 9));
			}
		}
		// mipmaps keep a picture smooth when it is drawn much smaller (the driving node ring)
		Texture2D val = new Texture2D(w, h, TextureFormat.ARGB32, mipmaps);
		val.SetPixels32(array);
		Sprite result = ToSprite(val);
		if (mipmaps)
		{
			val.filterMode = FilterMode.Trilinear;
		}
		return result;
	}

	private static float Seg(float px, float py, float ax, float ay, float bx, float by)
	{
		float num = bx - ax;
		float num2 = by - ay;
		float num3 = Mathf.Clamp01(((px - ax) * num + (py - ay) * num2) / (num * num + num2 * num2));
		float num4 = px - (ax + num3 * num);
		float num5 = py - (ay + num3 * num2);
		return Mathf.Sqrt(num4 * num4 + num5 * num5);
	}

	private static bool InTri(float px, float py, Vector2 a, Vector2 b, Vector2 c)
	{
		float num = (b.x - a.x) * (py - a.y) - (b.y - a.y) * (px - a.x);
		float num2 = (c.x - b.x) * (py - b.y) - (c.y - b.y) * (px - b.x);
		float num3 = (a.x - c.x) * (py - c.y) - (a.y - c.y) * (px - c.x);
		return (num >= 0f && num2 >= 0f && num3 >= 0f) || (num <= 0f && num2 <= 0f && num3 <= 0f);
	}

	// Angle in degrees, 0..360, counter-clockwise from +x.
	private static float Ang(float dx, float dy)
	{
		float num = Mathf.Atan2(dy, dx) * 57.29578f;
		return (num < 0f) ? (num + 360f) : num;
	}

	private static bool InGear(float x, float y)
	{
		float num = x - 32f;
		float num2 = y - 32f;
		float num3 = Mathf.Sqrt(num * num + num2 * num2);
		if (num3 < 10f)
		{
			return false;
		}
		if (num3 <= 21f)
		{
			return true;
		}
		if (num3 > 29f)
		{
			return false;
		}
		float num4 = Mathf.Repeat(Ang(num, num2) + 22.5f, 45f) - 22.5f;
		return Mathf.Abs(num4) <= 10.5f - (num3 - 21f) * 0.45f;
	}

	private static bool InClose(float x, float y)
	{
		float num = Mathf.Abs(x - 32f);
		float num2 = Mathf.Abs(y - 32f);
		float num3 = Mathf.Max(num, num2);
		if (num3 <= 28f && num3 >= 23f)
		{
			return true;
		}
		if (num3 > 23f)
		{
			return false;
		}
		return Seg(x, y, 20f, 20f, 44f, 44f) <= 3f || Seg(x, y, 20f, 44f, 44f, 20f) <= 3f;
	}

	private static bool InTick(float x, float y)
	{
		return Seg(x, y, 7f, 16.5f, 13.5f, 9.5f) <= 2.4f || Seg(x, y, 13.5f, 9.5f, 25.5f, 23.5f) <= 2.4f;
	}

	// An open circle arrow turning counter-clockwise (reset).
	private static bool InReset(float x, float y)
	{
		float num = x - 32f;
		float num2 = y - 32f;
		float num3 = Mathf.Sqrt(num * num + num2 * num2);
		float num4 = Ang(num, num2);
		if (num3 >= 15f && num3 <= 21f && (num4 > 115f || num4 < 55f))
		{
			return true;
		}
		float num5 = 55f * ((float)Math.PI / 180f);
		Vector2 val = new Vector2(Mathf.Cos(num5), Mathf.Sin(num5));
		Vector2 val2 = new Vector2(0f - val.y, val.x);
		Vector2 val3 = new Vector2(32f, 32f) + val * 18f;
		return InTri(x, y, val3 + val * 9f, val3 - val * 9f, val3 + val2 * 11f);
	}

	// Two arcs with arrow heads around a centre gap (for the axis letter of rotate boxes): "( X )".
	// Both turn counter-clockwise, so the left one points down and the right one points up.
	private static bool InArcs(float x, float y)
	{
		return Arc(x, y, 36f, 27f, 20f, 125f, 235f) || Arc(x, y, 60f, 27f, 20f, -55f, 55f);
	}

	private static bool Arc(float x, float y, float cx, float cy, float r, float a0, float a1)
	{
		float num = x - cx;
		float num2 = y - cy;
		float num3 = Mathf.Sqrt(num * num + num2 * num2);
		float num4 = Mathf.Atan2(num2, num) * 57.29578f;
		while (num4 < a0 - 180f)
		{
			num4 += 360f;
		}
		while (num4 >= a0 + 180f)
		{
			num4 -= 360f;
		}
		if (Mathf.Abs(num3 - r) <= 1.9f && num4 >= a0 && num4 <= a1 - 10f)
		{
			return true;
		}
		float num5 = (a1 - 10f) * ((float)Math.PI / 180f);
		Vector2 val = new Vector2(Mathf.Cos(num5), Mathf.Sin(num5));
		Vector2 val2 = new Vector2(0f - val.y, val.x);
		Vector2 val3 = new Vector2(cx, cy) + val * r;
		return InTri(x, y, val3 + val * 6f, val3 - val * 6f, val3 + val2 * 10f);
	}

	// Checkbox square: light gray with a darker rim (the tick is a separate picture on top).
	private static Sprite MakeBox()
	{
		Color32[] array = new Color32[1024];
		Color val = new Color(0.62f, 0.62f, 0.64f, 1f);
		Color val2 = new Color(0.36f, 0.36f, 0.38f, 1f);
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float num = (float)j + 0.5f;
				float num2 = (float)i + 0.5f;
				float num3 = Mathf.Abs(num - 16f) - 9f;
				float num4 = Mathf.Abs(num2 - 16f) - 9f;
				float num5 = Mathf.Max(num3, 0f);
				float num6 = Mathf.Max(num4, 0f);
				float num7 = Mathf.Sqrt(num5 * num5 + num6 * num6) + Mathf.Min(Mathf.Max(num3, num4), 0f) - 6f;
				float num8 = Mathf.Clamp01(0.5f - num7);
				Color val3 = Color.Lerp(val, val2, Mathf.Clamp01(3f + num7));
				array[i * 32 + j] = new Color32((byte)(val3.r * 255f), (byte)(val3.g * 255f), (byte)(val3.b * 255f), (byte)(num8 * 255f));
			}
		}
		Texture2D val4 = new Texture2D(32, 32, TextureFormat.ARGB32, false);
		val4.SetPixels32(array);
		return ToSprite(val4);
	}

	// hs1.5 (option A): the rainbow without yellow: red to orange-red, a quick blend to green, then green,
	// cyan, blue. No yellow band, no purple.
	private static Color Bands(float t)
	{
		if (t < 0.25f)
		{
			return Hsv(t / 0.25f * (25f / 360f), 0.55f, 1f);
		}
		if (t < 0.35f)
		{
			return Color.Lerp(Hsv(25f / 360f, 0.55f, 1f), Hsv(110f / 360f, 0.55f, 1f), (t - 0.25f) / 0.1f);
		}
		return Hsv((110f + (t - 0.35f) / 0.65f * 130f) / 360f, 0.55f, 1f);
	}

	private static Sprite MakeRainbow(bool xzOnly)
	{
		Texture2D val = new Texture2D(64, 1, TextureFormat.ARGB32, false);
		Color a = Hsv(0f, 0.55f, 1f);
		Color b = Hsv(2f / 3f, 0.55f, 1f);
		for (int i = 0; i < 64; i++)
		{
			float num = (float)i / 63f;
			val.SetPixel(i, 0, xzOnly ? Color.Lerp(a, b, num) : Bands(num));
		}
		return ToSprite(val);
	}

	private static Color Hsv(float h, float s, float v)
	{
		h = Mathf.Repeat(h, 1f) * 6f;
		int num = (int)h;
		float num2 = h - (float)num;
		float num3 = v * (1f - s);
		float num4 = v * (1f - s * num2);
		float num5 = v * (1f - s * (1f - num2));
		switch (num)
		{
		case 0:
			return new Color(v, num5, num3);
		case 1:
			return new Color(num4, v, num3);
		case 2:
			return new Color(num3, v, num5);
		case 3:
			return new Color(num3, num4, v);
		case 4:
			return new Color(num5, num3, v);
		default:
			return new Color(v, num3, num4);
		}
	}
}
