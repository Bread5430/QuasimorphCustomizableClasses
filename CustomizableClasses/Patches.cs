using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MGSC;
using UnityEngine;
using UnityEngine.UI;

namespace CustomizableClasses;

internal static class CustomClassesButton
{
	private const string ButtonName = "QmcfCustomClassesButton";

	private static readonly FieldInfo OnClickField = AccessTools.Field(typeof(CommonButton), "OnClick");

	internal static void Ensure(Component window, bool visible, CommonButton template)
	{
		if ((UnityEngine.Object)(object)window == (UnityEngine.Object)null)
		{
			return;
		}
		Transform existing = window.transform.Find(ButtonName);
		if (!visible)
		{
			if ((UnityEngine.Object)(object)existing != (UnityEngine.Object)null)
			{
				existing.gameObject.SetActive(false);
			}
			return;
		}
		CommonButton button = (UnityEngine.Object)(object)existing != (UnityEngine.Object)null ? existing.GetComponent<CommonButton>() : null;
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			button = Clone(template, window.transform, ButtonName);
			if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
			{
				return;
			}
			CommonButton captured = template;
			button.OnClick += delegate
			{
				ClassCustomizationScreen.Open(captured);
			};
			Place(button);
		}
		button.gameObject.SetActive(true);
		SetLabel(button, "Custom Classes");
		button.SetInteractable(true);
	}

	internal static CommonButton Clone(CommonButton template, Transform parent, string name)
	{
		if ((UnityEngine.Object)(object)template == (UnityEngine.Object)null || (UnityEngine.Object)(object)parent == (UnityEngine.Object)null)
		{
			return null;
		}
		CommonButton button = UnityEngine.Object.Instantiate<CommonButton>(template, parent, false);
		((UnityEngine.Object)button.gameObject).name = name;
		button.transform.localScale = Vector3.one;
		if (OnClickField != null)
		{
			OnClickField.SetValue(button, null);
		}
		button.gameObject.SetActive(true);
		return button;
	}

	internal static void SetLabel(CommonButton button, string text)
	{
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return;
		}
		button.SetRawCaption(text);
		if ((UnityEngine.Object)(object)button.captionText != (UnityEngine.Object)null)
		{
			((TMPro.TMP_Text)button.captionText).text = text;
		}
	}

	internal static void Fit(CommonButton button, float height)
	{
		LayoutElement element = button.gameObject.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
		element.ignoreLayout = false;
		element.minHeight = height;
		element.preferredHeight = height;
		element.flexibleWidth = 1f;
		if ((UnityEngine.Object)(object)button.captionText != (UnityEngine.Object)null)
		{
			TMPro.TMP_Text caption = button.captionText;
			caption.enableWordWrapping = false;
			caption.overflowMode = TMPro.TextOverflowModes.Ellipsis;
		}
	}

	private static void Place(CommonButton button)
	{
		LayoutElement element = button.gameObject.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
		element.ignoreLayout = true;
		RectTransform rect = button.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(1f, 1f);
		rect.anchorMax = new Vector2(1f, 1f);
		rect.pivot = new Vector2(1f, 1f);
		float height = 18f;
		if ((UnityEngine.Object)(object)button.captionText != (UnityEngine.Object)null && ((TMPro.TMP_Text)button.captionText).fontSize > 1f)
		{
			height = ((TMPro.TMP_Text)button.captionText).fontSize + 8f;
		}
		rect.sizeDelta = new Vector2(Mathf.Max(96f, height * 7f), height);
		rect.anchoredPosition = new Vector2(-6f, -6f);
		button.transform.SetAsLastSibling();
	}
}

[HarmonyPatch(typeof(MagnumProject), "ApplyValueToRecord")]
internal static class ApplyUnboundPatch
{
	private static bool Prefix(string value)
	{
		return value != ClassCatalog.UnboundId;
	}
}

[HarmonyPatch(typeof(MagnumPerkParameterModifyButton), "OnPointerEnter")]
internal static class UnboundTooltipPatch
{
	private static readonly FieldInfo PerkIdField = AccessTools.Field(typeof(MagnumPerkParameterModifyButton), "_perkId");

	private static bool Prefix(MagnumPerkParameterModifyButton __instance)
	{
		return (PerkIdField.GetValue(__instance) as string) != ClassCatalog.UnboundId;
	}
}

[HarmonyPatch]
internal static class UnboundClickPatch
{
	private static readonly FieldInfo ProjectField = AccessTools.Field(typeof(MagnumProjectParameterPanel), "_project");

	private static readonly FieldInfo LayoutField = AccessTools.Field(typeof(MagnumProjectParameterPanel), "_layoutBlock");

	private static readonly FieldInfo OrigField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_origPerkId");

	private static readonly FieldInfo NextField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_nextPerkId");

	private static readonly FieldInfo PerkButtonField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_perkButton");

	private static readonly FieldInfo NextButtonField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_nextPerkButton");

	private static readonly FieldInfo ArrowsField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_arrows");

	private static IEnumerable<MethodBase> TargetMethods()
	{
		MethodBase first = AccessTools.Method(typeof(MagnumProjectPerkParameterPanel), "PerkButtonOnClicked");
		MethodBase second = AccessTools.Method(typeof(MagnumProjectPerkParameterPanel), "NextPerkButtonOnClicked");
		if (first != null)
		{
			yield return first;
		}
		if (second != null)
		{
			yield return second;
		}
	}

	private static bool Prefix(MagnumProjectPerkParameterPanel __instance)
	{
		try
		{
			MagnumProject project = ProjectField.GetValue(__instance) as MagnumProject;
			if (project == null || project.ProjectType != MagnumProjectType.MercenaryClass)
			{
				return true;
			}
			string orig = OrigField.GetValue(__instance) as string;
			string next = NextField.GetValue(__instance) as string;
			if (orig == ClassCatalog.UnboundId || next == ClassCatalog.UnboundId || AtCap(project, __instance))
			{
				return false;
			}
			NextField.SetValue(__instance, ClassCatalog.UnboundId);
			SetActive(ArrowsField.GetValue(__instance), true);
			SetActive(NextButtonField.GetValue(__instance), true);
			MagnumPerkParameterModifyButton nextButton = NextButtonField.GetValue(__instance) as MagnumPerkParameterModifyButton;
			MagnumPerkParameterModifyButton perkButton = PerkButtonField.GetValue(__instance) as MagnumPerkParameterModifyButton;
			UnboundIcon.Apply(nextButton);
			if ((UnityEngine.Object)(object)nextButton != (UnityEngine.Object)null)
			{
				nextButton.MakeActive();
			}
			if ((UnityEngine.Object)(object)perkButton != (UnityEngine.Object)null)
			{
				perkButton.MakeInactive();
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " unbound click failed: " + ex));
		}
		return false;
	}

	private static bool AtCap(MagnumProject project, MagnumProjectPerkParameterPanel panel)
	{
		MagnumProgression progression = UI.Resolve<MagnumProgression>();
		if (progression == null)
		{
			return false;
		}
		int limit = (int)progression.MemoryDefragPerksUpgradeLimit;
		IProjectLayoutBlock layout = LayoutField.GetValue(panel) as IProjectLayoutBlock;
		int pending = layout != null ? layout.PositiveModificationsCount : 0;
		return limit >= 0 && project.ModificationsCount + pending >= limit;
	}

	private static void SetActive(object component, bool active)
	{
		Component behaviour = component as Component;
		if ((UnityEngine.Object)(object)behaviour != (UnityEngine.Object)null)
		{
			behaviour.gameObject.SetActive(active);
		}
	}
}

[HarmonyPatch(typeof(MagnumProjectPerkParameterPanel), "Initialize")]
internal static class UnboundInitializePatch
{
	private static readonly FieldInfo OrigField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_origPerkId");

	private static readonly FieldInfo NextField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_nextPerkId");

	private static readonly FieldInfo PerkButtonField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_perkButton");

	private static readonly FieldInfo NextButtonField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_nextPerkButton");

	private static readonly FieldInfo ArrowsField = AccessTools.Field(typeof(MagnumProjectPerkParameterPanel), "_arrows");

	private static void Postfix(MagnumProjectPerkParameterPanel __instance, MagnumProject project)
	{
		try
		{
			if (project == null || project.ProjectType != MagnumProjectType.MercenaryClass || __instance.ProjectParameter == null)
			{
				return;
			}
			string applied;
			if (project.AppliedModifications == null || !project.AppliedModifications.TryGetValue(__instance.ProjectParameter.Id, out applied) || applied != ClassCatalog.UnboundId)
			{
				return;
			}
			OrigField.SetValue(__instance, ClassCatalog.UnboundId);
			NextField.SetValue(__instance, ClassCatalog.UnboundId);
			UnboundIcon.Apply(PerkButtonField.GetValue(__instance) as MagnumPerkParameterModifyButton);
			SetInactive(NextButtonField.GetValue(__instance));
			SetInactive(ArrowsField.GetValue(__instance));
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " unbound display failed: " + ex));
		}
	}

	private static void SetInactive(object component)
	{
		Component behaviour = component as Component;
		if ((UnityEngine.Object)(object)behaviour != (UnityEngine.Object)null)
		{
			behaviour.gameObject.SetActive(false);
		}
	}
}

[HarmonyPatch(typeof(MagnumSelectProjectWindow), "Configure")]
internal static class HideCustomClassProjectsPatch
{
	private static readonly FieldInfo PanelsField = AccessTools.Field(typeof(MagnumSelectProjectWindow), "_panels");

	private static readonly FieldInfo PoolField = AccessTools.Field(typeof(MagnumSelectProjectWindow), "_templateProjectPanelsPool");

	private static readonly FieldInfo EmptyField = AccessTools.Field(typeof(MagnumSelectProjectWindow), "_noProjectsAvailablePanel");

	private static void Postfix(MagnumSelectProjectWindow __instance, MagnumProjectType projectType)
	{
		if (projectType != MagnumProjectType.MercenaryClass)
		{
			return;
		}
		try
		{
			List<MagnumProjectTemplatePanel> panels = PanelsField.GetValue(__instance) as List<MagnumProjectTemplatePanel>;
			Pool pool = PoolField.GetValue(__instance) as Pool;
			if (panels == null)
			{
				return;
			}
			for (int i = panels.Count - 1; i >= 0; i--)
			{
				MagnumProjectTemplatePanel panel = panels[i];
				if ((UnityEngine.Object)(object)panel == (UnityEngine.Object)null || !ClassCatalog.IsCustomClass(panel.DevelopId))
				{
					continue;
				}
				panel.Clicked = null;
				panels.RemoveAt(i);
				if ((UnityEngine.Object)(object)pool != (UnityEngine.Object)null)
				{
					pool.Put(panel.gameObject, true);
				}
				else
				{
					panel.gameObject.SetActive(false);
				}
			}
			GameObject empty = EmptyField.GetValue(__instance) as GameObject;
			if ((UnityEngine.Object)(object)empty != (UnityEngine.Object)null)
			{
				empty.SetActive(panels.Count == 0);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " class project filter failed: " + ex));
		}
	}
}

[HarmonyPatch(typeof(MagnumProjectsWindow), "Configure")]
internal static class ProjectsWindowButtonPatch
{
	private static readonly FieldInfo BackButtonField = AccessTools.Field(typeof(MagnumProjectsWindow), "_backButton");

	private static void Postfix(MagnumProjectsWindow __instance, MagnumProjectType projectType)
	{
		try
		{
			CustomClassesButton.Ensure(__instance, projectType == MagnumProjectType.MercenaryClass, BackButtonField.GetValue(__instance) as CommonButton);
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " projects button failed: " + ex));
		}
	}
}

[HarmonyPatch(typeof(SelectClassScreen), "OnEnable")]
internal static class SelectClassButtonPatch
{
	private static readonly FieldInfo SelectButtonField = AccessTools.Field(typeof(SelectClassScreen), "_selectClassButton");

	private static void Postfix(SelectClassScreen __instance)
	{
		try
		{
			CustomClassesButton.Ensure(__instance, true, SelectButtonField.GetValue(__instance) as CommonButton);
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " class select button failed: " + ex));
		}
	}
}

[HarmonyPatch(typeof(UI), "ReleaseViews")]
internal static class ScreenLifetimePatch
{
	private static readonly FieldInfo ViewsField = AccessTools.Field(typeof(UI), "_instantiatedViews");

	private static void Prefix(UI __instance)
	{
		try
		{
			Dictionary<Type, object> views = ViewsField.GetValue(__instance) as Dictionary<Type, object>;
			if (views != null && views.ContainsKey(typeof(ClassCustomizationScreen)))
			{
				views.Remove(typeof(ClassCustomizationScreen));
				ClassCustomizationScreen.Invalidate();
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " screen release failed: " + ex));
		}
	}
}
