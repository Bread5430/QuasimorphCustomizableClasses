using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CustomizableClasses;

internal enum HotkeyStyle
{
	None,
	Keep,
	LetterC
}

internal static class CustomClassesButton
{
	internal const string LauncherName = "QmcfCustomClassesButton";

	internal const string ActionName = "QmcfButton";

	internal const string BackName = "QmcfBack";

	private static readonly FieldInfo OnClickField = AccessTools.Field(typeof(CommonButton), "OnClick");

	private static readonly FieldInfo HotkeyIdField = AccessTools.Field(typeof(HotkeyButton), "_keyId");

	private static readonly FieldInfo PanelField = AccessTools.Field(typeof(HotkeyButton), "_gameKeyPanel");

	private static readonly FieldInfo PanelKeyField = AccessTools.Field(typeof(GameKeyPanel), "_keyId");

	private static readonly FieldInfo IconsRootField = AccessTools.Field(typeof(GameKeyPanel), "_iconsRoot");

	private static readonly FieldInfo IconsField = AccessTools.Field(typeof(GameKeyPanel), "_hotkeyIcons");

	private static readonly FieldInfo ShowSymbolField = AccessTools.Field(typeof(GameKeyPanel), "_showSymbolBg");

	private static readonly FieldInfo TextContextField = AccessTools.Field(typeof(GameKeyPanel), "_textContext");

	private static readonly FieldInfo TextColorField = AccessTools.Field(typeof(GameKeyPanel), "_textColor");

	private static readonly FieldInfo LabelKeyField = AccessTools.Field(typeof(LocalizableLabel), "_label");

	private static readonly MethodInfo FreePanelsMethod = AccessTools.Method(typeof(GameKeyPanel), "FreePanels");

	internal static void Ensure(Component window, bool visible, CommonButton template, CommonButton backTemplate)
	{
		if ((UnityEngine.Object)(object)window == (UnityEngine.Object)null)
		{
			return;
		}
		Transform existing = window.transform.Find(LauncherName);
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
			button = Clone(template, window.transform, LauncherName, HotkeyStyle.LetterC, null);
			if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
			{
				return;
			}
			CommonButton captured = template;
			CommonButton capturedBack = (UnityEngine.Object)(object)backTemplate != (UnityEngine.Object)null ? backTemplate : template;
			button.OnClick += delegate
			{
				ClassCustomizationScreen.Open(captured, capturedBack);
			};
			if ((UnityEngine.Object)(object)button.GetComponent<CustomClassesKey>() == (UnityEngine.Object)null)
			{
				button.gameObject.AddComponent<CustomClassesKey>();
			}
			Place(button);
		}
		else
		{
			ApplyHotkey(button, HotkeyStyle.LetterC, null);
		}
		button.gameObject.SetActive(true);
		SetLabel(button, "Custom Classes");
		button.SetInteractable(true);
	}

	internal static CommonButton Clone(CommonButton template, Transform parent, string name, HotkeyStyle style, string keepKeyId)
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
		button.gameObject.SetActive(false);
		ApplyHotkey(button, style, keepKeyId);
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
		LocalizableLabel label = button.CaptionLabel;
		if ((UnityEngine.Object)(object)label != (UnityEngine.Object)null)
		{
			if (LabelKeyField != null)
			{
				LabelKeyField.SetValue(label, string.Empty);
			}
			label.SetRawText(text);
		}
		if ((UnityEngine.Object)(object)button.captionText != (UnityEngine.Object)null)
		{
			((TMPro.TMP_Text)button.captionText).text = text;
		}
	}

	internal static void Fit(CommonButton button, float height, float width, bool expandWidth)
	{
		LayoutElement element = button.gameObject.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
		element.ignoreLayout = false;
		element.minHeight = height;
		element.preferredHeight = height;
		element.flexibleWidth = expandWidth ? 1f : 0f;
		if (!expandWidth)
		{
			element.minWidth = width;
			element.preferredWidth = width;
		}
		if ((UnityEngine.Object)(object)button.captionText != (UnityEngine.Object)null)
		{
			TMPro.TMP_Text caption = button.captionText;
			caption.enableWordWrapping = false;
			caption.overflowMode = TMPro.TextOverflowModes.Ellipsis;
		}
	}

	internal static void RefreshLetterC(HotkeyButton button)
	{
		ApplyHotkey(button, HotkeyStyle.LetterC, null);
	}

	internal static void HideKey(HotkeyButton button)
	{
		ApplyHotkey(button, HotkeyStyle.None, null);
	}

	private static void ApplyHotkey(CommonButton button, HotkeyStyle style, string keepKeyId)
	{
		HotkeyButton hotkey = button as HotkeyButton;
		if ((UnityEngine.Object)(object)hotkey == (UnityEngine.Object)null || HotkeyIdField == null)
		{
			return;
		}
		GameKeyPanel panel = PanelField != null ? PanelField.GetValue(hotkey) as GameKeyPanel : null;
		if (style == HotkeyStyle.Keep && !string.IsNullOrEmpty(keepKeyId))
		{
			HotkeyIdField.SetValue(hotkey, keepKeyId);
			if (PanelKeyField != null && (UnityEngine.Object)(object)panel != (UnityEngine.Object)null)
			{
				PanelKeyField.SetValue(panel, keepKeyId);
			}
			ClearIcons(panel);
			return;
		}
		HotkeyIdField.SetValue(hotkey, string.Empty);
		if (PanelKeyField != null && (UnityEngine.Object)(object)panel != (UnityEngine.Object)null)
		{
			PanelKeyField.SetValue(panel, string.Empty);
		}
		if (style == HotkeyStyle.LetterC)
		{
			ShowLetterC(panel);
			NudgeCaption(hotkey, 16f);
			return;
		}
		ClearIcons(panel);
		if ((UnityEngine.Object)(object)panel != (UnityEngine.Object)null)
		{
			((Component)panel).gameObject.SetActive(false);
		}
		NudgeCaption(hotkey, 4f);
	}

	private static void ShowLetterC(GameKeyPanel panel)
	{
		if ((UnityEngine.Object)(object)panel == (UnityEngine.Object)null || (UnityEngine.Object)(object)UI.Pools == (UnityEngine.Object)null || (UnityEngine.Object)(object)UI.Pools.KeyIcons == (UnityEngine.Object)null)
		{
			return;
		}
		((Component)panel).gameObject.SetActive(true);
		ClearIcons(panel);
		Transform root = IconsRoot(panel);
		HotkeyIcon icon = UI.Pools.KeyIcons.Take().GetComponent<HotkeyIcon>();
		((Component)icon).transform.SetParent(root, false);
		bool showSymbol = ShowSymbolField != null && (bool)ShowSymbolField.GetValue(panel);
		TextContext context = TextContextField != null ? (TextContext)TextContextField.GetValue(panel) : TextContext.None;
		Color color = TextColorField != null ? (Color)TextColorField.GetValue(panel) : Color.white;
		icon.Configure(showSymbol, context, color);
		icon.Initialize(KeyCode.C);
		List<HotkeyIcon> icons = IconsField != null ? IconsField.GetValue(panel) as List<HotkeyIcon> : null;
		if (icons != null)
		{
			icons.Add(icon);
		}
	}

	private static void ClearIcons(GameKeyPanel panel)
	{
		if ((UnityEngine.Object)(object)panel == (UnityEngine.Object)null)
		{
			return;
		}
		if (FreePanelsMethod != null)
		{
			FreePanelsMethod.Invoke(panel, null);
		}
		Transform root = IconsRoot(panel);
		for (int i = root.childCount - 1; i >= 0; i--)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)root.GetChild(i)).gameObject);
		}
	}

	private static Transform IconsRoot(GameKeyPanel panel)
	{
		Transform root = IconsRootField != null ? IconsRootField.GetValue(panel) as Transform : null;
		return (UnityEngine.Object)(object)root != (UnityEngine.Object)null ? root : ((Component)panel).transform;
	}

	private static void NudgeCaption(HotkeyButton button, float x)
	{
		LocalizableLabel label = button.CaptionLabel;
		if ((UnityEngine.Object)(object)label != (UnityEngine.Object)null && (UnityEngine.Object)(object)label.Text != (UnityEngine.Object)null)
		{
			((TMPro.TMP_Text)label.Text).rectTransform.anchoredPosition = new Vector2(x, 0f);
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

internal sealed class CustomClassesKey : MonoBehaviour
{
	private CommonButton _button;

	private void Awake()
	{
		_button = ((Component)this).GetComponent<CommonButton>();
	}

	private void Update()
	{
		if (!((Behaviour)this).isActiveAndEnabled || (UnityEngine.Object)(object)_button == (UnityEngine.Object)null || !((Component)_button).gameObject.activeInHierarchy)
		{
			return;
		}
		if (UI.IsShowing<ClassCustomizationScreen>() || !Input.GetKeyDown(KeyCode.C))
		{
			return;
		}
		List<MonoBehaviour> views = UI.GetActiveViews();
		if (views == null || views.Count == 0 || !((Component)_button).transform.IsChildOf(((Component)views[0]).transform))
		{
			return;
		}
		EventSystem events = EventSystem.current;
		GameObject selected = (UnityEngine.Object)(object)events != (UnityEngine.Object)null ? events.currentSelectedGameObject : null;
		if ((UnityEngine.Object)(object)selected != (UnityEngine.Object)null && ((UnityEngine.Object)(object)selected.GetComponent<TMP_InputField>() != (UnityEngine.Object)null || (UnityEngine.Object)(object)selected.GetComponent<InputField>() != (UnityEngine.Object)null))
		{
			return;
		}
		_button.EvaluateClick();
	}
}

[HarmonyPatch(typeof(HotkeyButton), "OnInputModeChanged")]
internal static class LauncherHotkeyPatch
{
	private static bool Prefix(HotkeyButton __instance)
	{
		try
		{
			string name = ((UnityEngine.Object)__instance.gameObject).name;
			if (name == CustomClassesButton.LauncherName)
			{
				CustomClassesButton.RefreshLetterC(__instance);
				return false;
			}
			if (name == CustomClassesButton.ActionName || (name == CustomClassesButton.BackName && string.IsNullOrEmpty(__instance.KeyId)))
			{
				CustomClassesButton.HideKey(__instance);
				return false;
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " hotkey refresh failed: " + ex));
		}
		return true;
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
			if (orig == ClassCatalog.UnboundId)
			{
				return false;
			}
			if (next == ClassCatalog.UnboundId)
			{
				NextField.SetValue(__instance, orig);
				SetActive(ArrowsField.GetValue(__instance), false);
				SetActive(NextButtonField.GetValue(__instance), false);
				MagnumPerkParameterModifyButton currentButton = PerkButtonField.GetValue(__instance) as MagnumPerkParameterModifyButton;
				if ((UnityEngine.Object)(object)currentButton != (UnityEngine.Object)null)
				{
					currentButton.Initialize(orig);
				}
				return false;
			}
			if (AtCap(project, __instance))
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
			CustomClassesButton.Ensure(__instance, projectType == MagnumProjectType.MercenaryClass, BackButtonField.GetValue(__instance) as CommonButton, BackButtonField.GetValue(__instance) as CommonButton);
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

	private static readonly FieldInfo BackButtonField = AccessTools.Field(typeof(SelectClassScreen), "_backButton");

	private static void Postfix(SelectClassScreen __instance)
	{
		try
		{
			CustomClassesButton.Ensure(__instance, true, SelectButtonField.GetValue(__instance) as CommonButton, BackButtonField.GetValue(__instance) as CommonButton);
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
