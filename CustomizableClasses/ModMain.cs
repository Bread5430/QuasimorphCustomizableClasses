using System;
using System.Reflection;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace CustomizableClasses;

public static class ModMain
{
	internal const string HarmonyId = "Quasimorph.CustomizableClasses";

	internal const string LogTag = "[QM_CustomizableClasses]";

	private static bool _initialized;

	[Hook(ModHookType.AfterConfigsLoaded)]
	public static void AfterConfigsLoaded(IModContext context)
	{
		if (_initialized)
		{
			return;
		}
		_initialized = true;
		try
		{
			UnboundIcon.ContentPath = context != null ? context.ModContentPath : null;
			new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
			Debug.Log((object)(LogTag + " initialized."));
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(LogTag + " init failed: " + ex));
		}
	}

	[Hook(ModHookType.AfterSaveLoaded)]
	public static void AfterSaveLoaded(IModContext context)
	{
		try
		{
			ClassCatalog.Restore(context != null ? context.State : null);
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(LogTag + " save load failed: " + ex));
		}
	}
}
