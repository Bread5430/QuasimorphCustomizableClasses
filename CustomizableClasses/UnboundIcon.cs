using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using MGSC;
using UnityEngine;
using UnityEngine.UI;

namespace CustomizableClasses;

internal static class UnboundIcon
{
	private static readonly FieldInfo IconField = AccessTools.Field(typeof(MagnumPerkParameterModifyButton), "_icon");

	private static readonly FieldInfo PerkIdField = AccessTools.Field(typeof(MagnumPerkParameterModifyButton), "_perkId");

	private static Sprite _sprite;

	internal static string ContentPath { get; set; }

	internal static void Apply(MagnumPerkParameterModifyButton button)
	{
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return;
		}
		PerkIdField.SetValue(button, ClassCatalog.UnboundId);
		Image icon = IconField.GetValue(button) as Image;
		if ((UnityEngine.Object)(object)icon == (UnityEngine.Object)null)
		{
			return;
		}
		Sprite sprite = GetSprite();
		if ((UnityEngine.Object)(object)sprite != (UnityEngine.Object)null)
		{
			icon.sprite = sprite;
		}
		Color color = ((Graphic)icon).color;
		color.a = 1f;
		((Graphic)icon).color = color;
	}

	internal static Sprite GetSprite()
	{
		if ((UnityEngine.Object)(object)_sprite != (UnityEngine.Object)null)
		{
			return _sprite;
		}
		_sprite = LoadFromDisk() ?? BuildProcedural();
		return _sprite;
	}

	private static Sprite LoadFromDisk()
	{
		string path = FindFile();
		if (path == null)
		{
			return null;
		}
		try
		{
			Texture2D texture = new Texture2D(2, 2, (TextureFormat)4, false);
			if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path)))
			{
				return null;
			}
			((UnityEngine.Object)texture).name = "qmcf_unbound";
			Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, (float)((Texture)texture).width, (float)((Texture)texture).height), new Vector2(0.5f, 0.5f), 100f);
			((UnityEngine.Object)sprite).name = "qmcf_unbound";
			Debug.Log((object)(ModMain.LogTag + " unbound icon loaded from " + path));
			return sprite;
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)(ModMain.LogTag + " unbound icon load failed: " + ex.Message));
			return null;
		}
	}

	private static string FindFile()
	{
		string[] roots = new string[3]
		{
			ContentPath,
			Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
			Directory.GetCurrentDirectory()
		};
		foreach (string root in roots)
		{
			if (string.IsNullOrEmpty(root))
			{
				continue;
			}
			string path = Path.Combine(root, "unbound_icon.png");
			if (File.Exists(path))
			{
				return path;
			}
		}
		return null;
	}

	private static Sprite BuildProcedural()
	{
		int size = 32;
		Texture2D texture = new Texture2D(size, size, (TextureFormat)4, false);
		Color[] pixels = new Color[size * size];
		Color fill = new Color(0.05f, 0.08f, 0.09f, 1f);
		Color mark = new Color(0.95f, 0.78f, 0.28f, 1f);
		for (int y = 0; y < size; y++)
		{
			for (int x = 0; x < size; x++)
			{
				bool border = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
				bool slash = Math.Abs(x - (size - 1 - y)) <= 1;
				pixels[y * size + x] = border || slash ? mark : fill;
			}
		}
		texture.SetPixels(pixels);
		texture.Apply();
		((UnityEngine.Object)texture).name = "qmcf_unbound";
		Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
		((UnityEngine.Object)sprite).name = "qmcf_unbound";
		return sprite;
	}
}
