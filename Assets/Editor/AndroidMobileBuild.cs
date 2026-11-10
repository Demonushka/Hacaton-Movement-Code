using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidMobileBuild
{
	const string IconPath = "Assets/Icons/AppIcon.png";
	const string ForegroundPath = "Assets/Icons/AppIconForeground.png";
	const string BackgroundPath = "Assets/Icons/AppIconBackground.png";
	public const string ApkPath = @"C:\Users\danii\Hacaton\Builds\Android\TriTropy-mobile.apk";

	public static void Build()
	{
		ApplyAppIcon();
		string[] scenes = { "Assets/Scenes/Main.unity" };
		Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
		BuildPlayerOptions options = new BuildPlayerOptions
		{
			scenes = scenes,
			locationPathName = ApkPath,
			target = BuildTarget.Android,
			options = BuildOptions.None
		};
		BuildReport report = BuildPipeline.BuildPlayer(options);
		BuildSummary summary = report.summary;
		if (summary.result != BuildResult.Succeeded)
		{
			throw new Exception("Android build failed: " + summary.result + " errors=" + summary.totalErrors);
		}
		EditorApplication.Exit(0);
	}

	public static void ApplyAppIcon()
	{
		Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
		Texture2D foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);
		Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
		if (icon == null)
		{
			throw new Exception("App icon missing: " + IconPath);
		}
		if (foreground == null)
		{
			foreground = icon;
		}
		if (background == null)
		{
			background = icon;
		}

		PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
		PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { icon }, IconKind.Application);
		PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { icon }, IconKind.Application);

		PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
		for (int k = 0; k < kinds.Length; k++)
		{
			PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds[k]);
			for (int i = 0; i < slots.Length; i++)
			{
				if (slots[i].maxLayerCount >= 2)
				{
					slots[i].SetTextures(new[] { background, foreground });
				}
				else
				{
					slots[i].SetTexture(icon);
				}
			}
			PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kinds[k], slots);
		}
		AssetDatabase.SaveAssets();
		Debug.Log("Три тропы: иконка приложения назначена.");
	}
}
