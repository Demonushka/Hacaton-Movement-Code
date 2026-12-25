using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class UiKit
{
	private static TMP_FontAsset fontAsset;

	private static Sprite circle;

	private static Sprite panel;

	public static TMP_FontAsset FontAsset
	{
		get
		{
			if (fontAsset != null)
			{
				return fontAsset;
			}
			Font font = Resources.Load<Font>("Fonts/UiCyrillic");
			if (font == null)
			{
				font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
			if (font == null || Shader.Find("TextMeshPro/Mobile/Distance Field") == null)
			{
				Debug.LogError("Trail UI font failed: need Fonts/UiCyrillic and the TMP distance-field shader.");
				return null;
			}
			fontAsset = TMP_FontAsset.CreateFontAsset(font, 42, 5, GlyphRenderMode.SDFAA, 2048, 2048);
			if (fontAsset == null)
			{
				return null;
			}
			fontAsset.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789—·.,!?:;%«»-–+/ ");
			Texture2D atlasTexture = fontAsset.atlasTexture;
			if (atlasTexture != null)
			{
				atlasTexture.filterMode = FilterMode.Bilinear;
				atlasTexture.anisoLevel = 0;
			}
			Material material = fontAsset.material;
			if (material != null)
			{
				material.SetFloat("_Sharpness", 0.55f);
				material.SetFloat("_PerspectiveFilter", 0f);
				material.SetFloat("_OutlineWidth", 0f);
				material.SetFloat("_OutlineSoftness", 0f);
			}
			return fontAsset;
		}
	}

	public static Sprite Panel
	{
		get
		{
			if (panel != null)
			{
				return panel;
			}
			Texture2D texture2D = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
			Color32[] array = new Color32[16];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new Color32(255, 255, 255, 255);
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			texture2D.filterMode = FilterMode.Bilinear;
			panel = Sprite.Create(texture2D, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
			return panel;
		}
	}

	public static Sprite Circle
	{
		get
		{
			if (circle != null)
			{
				return circle;
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			Color32[] array = new Color32[4096];
			float num = 31.5f;
			Vector2 b = new Vector2(num, num);
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float t = Vector2.Distance(new Vector2(j, i), b) / num;
					byte a = (byte)((1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 1f, t))) * 255f);
					array[i * 64 + j] = new Color32(255, 255, 255, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			circle = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
			return circle;
		}
	}

	public static Image Image(Transform parent, string name, Color color, bool raycast = false)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Image component = gameObject.GetComponent<Image>();
		component.sprite = Panel;
		component.type = UnityEngine.UI.Image.Type.Simple;
		component.color = color;
		component.raycastTarget = raycast;
		return component;
	}

	public static void Stretch(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}
}
