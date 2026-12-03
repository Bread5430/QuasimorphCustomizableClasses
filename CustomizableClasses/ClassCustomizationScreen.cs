using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CustomizableClasses;

internal sealed class ClassCustomizationScreen : MonoBehaviour
{
	private enum Page
	{
		List,
		Edit,
		Pick,
		Name
	}

	private static readonly FieldInfo ViewsField = AccessTools.Field(typeof(UI), "_instantiatedViews");

	private static ClassCustomizationScreen _screen;

	private static float _fontSize = 8f;

	private static TMP_FontAsset _font;

	private CommonButton _template;

	private CommonButton _backTemplate;

	private RectTransform _window;

	private Page _page;

	private string _baseId;

	private string _classId;

	private bool _readOnly;

	private string[] _draft = new string[0];

	private bool[] _unbound = new bool[0];

	private int _pickSlot = -1;

	private string _status = string.Empty;

	internal static void Open(CommonButton template, CommonButton backTemplate)
	{
		if ((UnityEngine.Object)(object)template != (UnityEngine.Object)null && (UnityEngine.Object)(object)template.captionText != (UnityEngine.Object)null)
		{
			_font = ((TMP_Text)template.captionText).font;
			if (((TMP_Text)template.captionText).fontSize > 1f)
			{
				_fontSize = ((TMP_Text)template.captionText).fontSize;
			}
		}
		if ((UnityEngine.Object)(object)_screen == (UnityEngine.Object)null)
		{
			_screen = Create();
			if ((UnityEngine.Object)(object)_screen == (UnityEngine.Object)null)
			{
				return;
			}
			Register(_screen);
		}
		_screen._template = template;
		_screen._backTemplate = (UnityEngine.Object)(object)backTemplate != (UnityEngine.Object)null ? backTemplate : template;
		_screen.ShowList();
		if (UI.IsShowing<ClassCustomizationScreen>())
		{
			_screen.Rebuild();
			return;
		}
		UI.Chain<ClassCustomizationScreen>().Show(false);
	}

	internal static void Invalidate()
	{
		if ((UnityEngine.Object)(object)_screen != (UnityEngine.Object)null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)_screen.gameObject);
		}
		_screen = null;
	}

	private static ClassCustomizationScreen Create()
	{
		RectTransform screenRoot = UI.ScreenRoot;
		if ((UnityEngine.Object)(object)screenRoot == (UnityEngine.Object)null)
		{
			Debug.LogError((object)(ModMain.LogTag + " UI.ScreenRoot is missing."));
			return null;
		}
		GameObject root = new GameObject("QmcfClassCustomization", new Type[1] { typeof(RectTransform) });
		RectTransform rect = (RectTransform)root.transform;
		rect.SetParent((Transform)(object)screenRoot, false);
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		Image dim = root.AddComponent<Image>();
		((Graphic)dim).color = new Color(0f, 0f, 0f, 0.72f);
		((Graphic)dim).raycastTarget = true;
		ClassCustomizationScreen screen = root.AddComponent<ClassCustomizationScreen>();
		root.SetActive(false);
		return screen;
	}

	private static void Register(ClassCustomizationScreen screen)
	{
		UI instance = SingletonMonoBehaviour<UI>.Instance;
		Dictionary<Type, object> views = instance != null ? ViewsField.GetValue(instance) as Dictionary<Type, object> : null;
		if (views != null)
		{
			views[typeof(ClassCustomizationScreen)] = screen;
		}
	}

	private void OnEnable()
	{
		Rebuild();
	}

	private void ShowList()
	{
		_page = Page.List;
		_status = string.Empty;
		_baseId = null;
		_classId = null;
	}

	private void Rebuild()
	{
		if ((UnityEngine.Object)(object)_window != (UnityEngine.Object)null)
		{
			UnityEngine.Object.Destroy((UnityEngine.Object)(object)((Component)_window).gameObject);
			_window = null;
		}
		try
		{
			switch (_page)
			{
			case Page.Pick:
				BuildPick();
				break;
			case Page.Name:
				BuildName();
				break;
			case Page.Edit:
				BuildEdit();
				break;
			default:
				BuildList();
				break;
			}
		}
		catch (Exception ex)
		{
			Debug.LogError((object)(ModMain.LogTag + " customization UI failed: " + ex));
		}
	}

	private void BuildList()
	{
		BeginWindow("Class Customization", delegate
		{
			ShowList();
			UI.Back(true);
		});
		RectTransform columns = Row(_window, 150f);
		HorizontalLayoutGroup row = columns.gameObject.AddComponent<HorizontalLayoutGroup>();
		row.spacing = 6f;
		row.childControlWidth = true;
		row.childControlHeight = true;
		row.childForceExpandWidth = true;
		row.childForceExpandHeight = true;
		BuildModifiedColumn(columns);
		BuildSavedColumn(columns);
		if (!string.IsNullOrEmpty(_status))
		{
			Label(_window, _status, Warn());
		}
	}

	private void BuildModifiedColumn(RectTransform parent)
	{
		RectTransform column = Column(parent);
		Label(column, "Modified classes", Title());
		RectTransform content = Scroll(column, 140f);
		MagnumProjects projects = Resolve<MagnumProjects>();
		int shown = 0;
		if (projects != null)
		{
			foreach (MagnumProject project in projects.Values)
			{
				if (project == null || project.ProjectType != MagnumProjectType.MercenaryClass || ClassCatalog.IsCustomClass(project.DevelopId))
				{
					continue;
				}
				MercenaryClassRecord record = Data.MercenaryClasses.GetRecord(project.DevelopId, true);
				if (record == null || record.PerkIds == null)
				{
					continue;
				}
				List<int> slots = ClassCatalog.UnboundSlots(project, record.PerkIds.Count);
				if (slots.Count == 0)
				{
					continue;
				}
				string classId = project.DevelopId;
				string caption = ClassName(classId) + "  (" + slots.Count + " unbound)";
				AddNamedRow(content, ClassSprite(record), caption, "Modify", true, delegate
				{
					OpenBase(classId);
				}, null, false, null);
				shown++;
			}
		}
		if (shown == 0)
		{
			Label(content, "No finished unbound classes.", Muted());
		}
	}

	private void BuildSavedColumn(RectTransform parent)
	{
		RectTransform column = Column(parent);
		Label(column, "Custom classes", Title());
		RectTransform content = Scroll(column, 140f);
		Mercenaries mercenaries = Resolve<Mercenaries>();
		List<ClassCatalog.CustomClassInfo> saved = ClassCatalog.ListSaved(Resolve<MagnumProgression>());
		if (saved.Count == 0)
		{
			Label(content, "No custom classes yet.", Muted());
			return;
		}
		foreach (ClassCatalog.CustomClassInfo info in saved)
		{
			bool assigned = ClassCatalog.IsAssigned(mercenaries, info.ClassId);
			string classId = info.ClassId;
			MercenaryClassRecord record = Data.MercenaryClasses.GetRecord(classId, true);
			AddNamedRow(content, ClassSprite(record), string.IsNullOrEmpty(info.Name) ? ClassName(classId) : info.Name, "View", true, delegate
			{
				OpenSaved(classId);
			}, "Delete", !assigned, delegate
			{
				Delete(classId);
			});
		}
	}

	private void BuildEdit()
	{
		string title = _readOnly ? ClassName(_classId) : ClassName(_baseId);
		BeginWindow(title, BackToList);
		for (int i = 0; i < _draft.Length; i++)
		{
			int slot = i;
			bool open = _unbound[i];
			string perkId = _draft[i];
			string perkName = open && string.IsNullOrEmpty(perkId) ? "Unbound" : PerkName(perkId);
			Sprite sprite = open && string.IsNullOrEmpty(perkId) ? UnboundIcon.GetSprite() : PerkSprite(perkId);
			AddNamedRow(_window, sprite, perkName, open ? "Select" : null, open, open ? (Action)delegate
			{
				_pickSlot = slot;
				_page = Page.Pick;
				Rebuild();
			} : null, null, false, null);
		}
		bool ready = ReadyToSave();
		if (!_readOnly)
		{
			AddAction(_window, "Save Class", ready, BeginName);
		}
		if (!string.IsNullOrEmpty(_status))
		{
			Label(_window, _status, Warn());
		}
	}

	private void BuildPick()
	{
		BeginWindow("Choose perk", delegate
		{
			_page = Page.Edit;
			Rebuild();
		});
		RectTransform content = Scroll(_window, 160f);
		List<string> choices = AvailablePerks();
		if (choices.Count == 0)
		{
			Label(content, "No unlocked perks left for this class.", Muted());
			return;
		}
		foreach (string perkId in choices)
		{
			string chosen = perkId;
			AddNamedRow(content, PerkSprite(chosen), PerkName(chosen), "Select", true, delegate
			{
				_draft[_pickSlot] = chosen;
				_page = Page.Edit;
				_status = string.Empty;
				Rebuild();
			}, null, false, null);
		}
	}

	private void BuildName()
	{
		BeginWindow("Save Class", delegate
		{
			_page = Page.Edit;
			Rebuild();
		});
		Label(_window, "Class name", Title());
		InputFieldWrapper wrapper = CloneNameInput(_window);
		TMP_InputField input = (UnityEngine.Object)(object)wrapper == (UnityEngine.Object)null ? Input(_window) : null;
		AddAction(_window, "Confirm", true, delegate
		{
			ConfirmName((UnityEngine.Object)(object)wrapper != (UnityEngine.Object)null ? wrapper.GetText() : input.text);
		});
		if ((UnityEngine.Object)(object)wrapper != (UnityEngine.Object)null)
		{
			wrapper.SetText(string.Empty);
			wrapper.ActivateInputField();
		}
		if (!string.IsNullOrEmpty(_status))
		{
			Label(_window, _status, Warn());
		}
	}

	private void OpenBase(string classId)
	{
		MercenaryClassRecord record = Data.MercenaryClasses.GetRecord(classId, true);
		MagnumProject project = Resolve<MagnumProjects>() != null ? Resolve<MagnumProjects>().Get(classId) : null;
		if (record == null || record.PerkIds == null || project == null)
		{
			_status = "That class is no longer available.";
			Rebuild();
			return;
		}
		_baseId = classId;
		_classId = null;
		_readOnly = false;
		_draft = record.PerkIds.ToArray();
		_unbound = new bool[_draft.Length];
		foreach (int slot in ClassCatalog.UnboundSlots(project, _draft.Length))
		{
			_unbound[slot] = true;
			_draft[slot] = null;
		}
		_page = Page.Edit;
		_status = string.Empty;
		Rebuild();
	}

	private void OpenSaved(string classId)
	{
		MercenaryClassRecord record = Data.MercenaryClasses.GetRecord(classId, true);
		if (record == null || record.PerkIds == null)
		{
			_status = "That custom class is missing.";
			Rebuild();
			return;
		}
		_classId = classId;
		_baseId = null;
		_readOnly = true;
		_draft = record.PerkIds.ToArray();
		_unbound = new bool[_draft.Length];
		_page = Page.Edit;
		_status = string.Empty;
		Rebuild();
	}

	private void Delete(string classId)
	{
		Mercenaries mercenaries = Resolve<Mercenaries>();
		if (ClassCatalog.IsAssigned(mercenaries, classId))
		{
			_status = "Unassign mercenaries from this class first.";
			Rebuild();
			return;
		}
		ClassCatalog.TryDelete(Resolve<MagnumProgression>(), mercenaries, classId);
		RefreshClassSelection();
		_status = string.Empty;
		Rebuild();
	}

	private void BeginName()
	{
		if (!ReadyToSave())
		{
			return;
		}
		_page = Page.Name;
		_status = string.Empty;
		Rebuild();
	}

	private void ConfirmName(string raw)
	{
		string name = (raw ?? string.Empty).Trim();
		if (name.Length == 0)
		{
			_status = "Enter a class name.";
			Rebuild();
			return;
		}
		try
		{
			List<string> perks = new List<string>(_draft);
			ClassCatalog.Create(Resolve<MagnumProgression>(), Resolve<Mercenaries>(), _baseId, perks, name);
			RefreshClassSelection();
			ShowList();
			_status = string.Empty;
			Rebuild();
		}
		catch (Exception ex)
		{
			_status = "Could not save this class.";
			Debug.LogError((object)(ModMain.LogTag + " save class failed: " + ex));
			Rebuild();
		}
	}

	private bool ReadyToSave()
	{
		if (_readOnly || _unbound == null || _draft == null)
		{
			return false;
		}
		bool any = false;
		for (int i = 0; i < _unbound.Length && i < _draft.Length; i++)
		{
			if (!_unbound[i])
			{
				continue;
			}
			any = true;
			if (string.IsNullOrEmpty(_draft[i]))
			{
				return false;
			}
		}
		return any;
	}

	private List<string> AvailablePerks()
	{
		HashSet<string> used = new HashSet<string>();
		for (int i = 0; i < _draft.Length; i++)
		{
			if (!string.IsNullOrEmpty(_draft[i]))
			{
				used.Add(_draft[i]);
			}
		}
		List<string> result = new List<string>();
		Mercenaries mercenaries = Resolve<Mercenaries>();
		if (mercenaries == null || mercenaries.UnlockedClasses == null)
		{
			return result;
		}
		foreach (string classId in mercenaries.UnlockedClasses)
		{
			if (ClassCatalog.IsCustomClass(classId))
			{
				continue;
			}
			MercenaryClassRecord record = Data.MercenaryClasses.GetRecord(classId, true);
			if (record == null || record.PerkIds == null)
			{
				continue;
			}
			foreach (string perkId in record.PerkIds)
			{
				if (string.IsNullOrEmpty(perkId) || used.Contains(perkId) || result.Contains(perkId) || Data.Perks.GetRecord(perkId, true) == null)
				{
					continue;
				}
				result.Add(perkId);
			}
		}
		result.Sort((string a, string b) => string.Compare(PerkName(a), PerkName(b), StringComparison.OrdinalIgnoreCase));
		return result;
	}

	private void BackToList()
	{
		ShowList();
		Rebuild();
	}

	private void BeginWindow(string title, Action back)
	{
		GameObject window = new GameObject("window", new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		_window = (RectTransform)window.transform;
		_window.SetParent(((Component)this).transform, false);
		_window.anchorMin = new Vector2(0.5f, 0.5f);
		_window.anchorMax = new Vector2(0.5f, 0.5f);
		_window.pivot = new Vector2(0.5f, 0.5f);
		_window.anchoredPosition = Vector2.zero;
		((Graphic)window.GetComponent<Image>()).color = new Color(0.03f, 0.07f, 0.06f, 0.98f);
		VerticalLayoutGroup layout = window.AddComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(8, 8, 8, 8);
		layout.spacing = 4f;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		ContentSizeFitter fitter = window.AddComponent<ContentSizeFitter>();
		fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		LayoutElement width = window.AddComponent<LayoutElement>();
		width.preferredWidth = 430f;
		RectTransform header = Row(_window, _fontSize + 10f);
		HorizontalLayoutGroup headerLayout = header.gameObject.AddComponent<HorizontalLayoutGroup>();
		headerLayout.spacing = 4f;
		headerLayout.childControlWidth = true;
		headerLayout.childControlHeight = true;
		headerLayout.childForceExpandWidth = true;
		headerLayout.childForceExpandHeight = true;
		Label(header, title, Title()).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
		AddBack(header, back);
	}

	private static RectTransform Row(Transform parent, float height)
	{
		GameObject go = new GameObject("row", new Type[1] { typeof(RectTransform) });
		go.transform.SetParent(parent, false);
		LayoutElement element = go.AddComponent<LayoutElement>();
		element.preferredHeight = height;
		element.minHeight = height;
		element.flexibleWidth = 1f;
		return (RectTransform)go.transform;
	}

	private static RectTransform Column(Transform parent)
	{
		GameObject go = new GameObject("column", new Type[2]
		{
			typeof(RectTransform),
			typeof(VerticalLayoutGroup)
		});
		go.transform.SetParent(parent, false);
		VerticalLayoutGroup layout = go.GetComponent<VerticalLayoutGroup>();
		layout.spacing = 3f;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		LayoutElement element = go.AddComponent<LayoutElement>();
		element.flexibleWidth = 1f;
		element.preferredHeight = 160f;
		return (RectTransform)go.transform;
	}

	private static RectTransform Scroll(Transform parent, float height)
	{
		GameObject go = new GameObject("scroll", new Type[3]
		{
			typeof(RectTransform),
			typeof(ScrollRect),
			typeof(RectMask2D)
		});
		go.transform.SetParent(parent, false);
		Image background = go.AddComponent<Image>();
		((Graphic)background).color = new Color(0f, 0f, 0f, 0.28f);
		LayoutElement element = go.AddComponent<LayoutElement>();
		element.preferredHeight = height;
		element.flexibleWidth = 1f;
		RectTransform viewport = (RectTransform)go.transform;
		GameObject contentGo = new GameObject("content", new Type[3]
		{
			typeof(RectTransform),
			typeof(VerticalLayoutGroup),
			typeof(ContentSizeFitter)
		});
		contentGo.transform.SetParent(go.transform, false);
		RectTransform content = (RectTransform)contentGo.transform;
		content.anchorMin = new Vector2(0f, 1f);
		content.anchorMax = new Vector2(1f, 1f);
		content.pivot = new Vector2(0.5f, 1f);
		content.anchoredPosition = Vector2.zero;
		content.sizeDelta = new Vector2(0f, 0f);
		VerticalLayoutGroup layout = contentGo.GetComponent<VerticalLayoutGroup>();
		layout.spacing = 2f;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		ContentSizeFitter fitter = contentGo.GetComponent<ContentSizeFitter>();
		fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect scroll = go.GetComponent<ScrollRect>();
		scroll.viewport = viewport;
		scroll.content = content;
		scroll.horizontal = false;
		scroll.vertical = true;
		scroll.movementType = ScrollRect.MovementType.Clamped;
		scroll.scrollSensitivity = 12f;
		return content;
	}

	private TextMeshProUGUI Label(Transform parent, string text, Color color)
	{
		GameObject go = new GameObject("label", new Type[1] { typeof(RectTransform) });
		go.transform.SetParent(parent, false);
		TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
		((TMP_Text)label).text = text;
		((TMP_Text)label).fontSize = _fontSize;
		((TMP_Text)label).color = color;
		((TMP_Text)label).alignment = TextAlignmentOptions.MidlineLeft;
		((TMP_Text)label).enableWordWrapping = false;
		((TMP_Text)label).overflowMode = TextOverflowModes.Ellipsis;
		((Graphic)label).raycastTarget = false;
		if ((UnityEngine.Object)(object)_font != (UnityEngine.Object)null)
		{
			((TMP_Text)label).font = _font;
		}
		LayoutElement element = go.AddComponent<LayoutElement>();
		element.preferredHeight = _fontSize + 4f;
		element.flexibleWidth = 1f;
		return label;
	}

	private void AddNamedRow(Transform parent, Sprite sprite, string nameText, string actionLabel, bool actionEnabled, Action onAction, string sideLabel, bool sideEnabled, Action onSide)
	{
		RectTransform row = Row(parent, _fontSize + 10f);
		HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
		layout.spacing = 4f;
		layout.childAlignment = TextAnchor.MiddleLeft;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;
		if ((UnityEngine.Object)(object)sprite != (UnityEngine.Object)null)
		{
			GameObject iconGo = new GameObject("icon", new Type[1] { typeof(RectTransform) });
			iconGo.transform.SetParent((Transform)(object)row, false);
			Image icon = iconGo.AddComponent<Image>();
			icon.sprite = sprite;
			icon.preserveAspect = true;
			((Graphic)icon).raycastTarget = false;
			LayoutElement iconLayout = iconGo.AddComponent<LayoutElement>();
			iconLayout.preferredWidth = _fontSize + 8f;
			iconLayout.preferredHeight = _fontSize + 8f;
			iconLayout.flexibleWidth = 0f;
		}
		TextMeshProUGUI name = Label(row, nameText, Title());
		name.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
		if (actionLabel != null)
		{
			AddFixed(row, actionLabel, actionEnabled, onAction);
		}
		if (sideLabel != null)
		{
			AddFixed(row, sideLabel, sideEnabled, onSide);
		}
	}

	private CommonButton AddFixed(Transform parent, string caption, bool interactable, Action onClick)
	{
		CommonButton button = AddAction(parent, caption, interactable, onClick, false);
		return button;
	}

	private CommonButton AddBack(Transform parent, Action onClick)
	{
		CommonButton source = (UnityEngine.Object)(object)_backTemplate != (UnityEngine.Object)null ? _backTemplate : _template;
		HotkeyButton hotkey = source as HotkeyButton;
		CommonButton button = CustomClassesButton.Clone(source, parent, CustomClassesButton.BackName, HotkeyStyle.Keep, hotkey != null ? hotkey.KeyId : null);
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		CustomClassesButton.Fit(button, _fontSize + 8f, ActionWidth(), false);
		CustomClassesButton.SetLabel(button, "Back");
		button.SetInteractable(true);
		if (onClick != null)
		{
			button.OnClick += delegate
			{
				onClick();
			};
		}
		return button;
	}

	private float ActionWidth()
	{
		return Mathf.Max(36f, _fontSize * 7.5f);
	}

	private CommonButton AddAction(Transform parent, string caption, bool interactable, Action onClick, bool expandWidth = true)
	{
		CommonButton button = CustomClassesButton.Clone(_template, parent, CustomClassesButton.ActionName, HotkeyStyle.None, null);
		if ((UnityEngine.Object)(object)button == (UnityEngine.Object)null)
		{
			return null;
		}
		CustomClassesButton.Fit(button, _fontSize + 8f, ActionWidth(), expandWidth);
		CustomClassesButton.SetLabel(button, caption);
		button.SetInteractable(interactable);
		if (onClick != null)
		{
			button.OnClick += delegate
			{
				onClick();
			};
		}
		return button;
	}

	private static InputFieldWrapper CloneNameInput(Transform parent)
	{
		ManageCargoTabScreen screen = null;
		ManageCargoTabScreen[] screens = Resources.FindObjectsOfTypeAll<ManageCargoTabScreen>();
		if (screens != null && screens.Length > 0)
		{
			screen = screens[0];
		}
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null)
		{
			return null;
		}
		InputFieldWrapper template = AccessTools.Field(typeof(ManageCargoTabScreen), "_inputFieldWrapper").GetValue(screen) as InputFieldWrapper;
		if ((UnityEngine.Object)(object)template == (UnityEngine.Object)null)
		{
			return null;
		}
		InputFieldWrapper input = UnityEngine.Object.Instantiate<InputFieldWrapper>(template, parent, false);
		((UnityEngine.Object)input.gameObject).name = "QmcfClassName";
		input.transform.localScale = Vector3.one;
		FieldInfo endEdit = AccessTools.Field(typeof(InputFieldWrapper), "OnEndEdit");
		if (endEdit != null)
		{
			endEdit.SetValue(input, null);
		}
		LayoutElement element = input.gameObject.GetComponent<LayoutElement>() ?? input.gameObject.AddComponent<LayoutElement>();
		element.ignoreLayout = false;
		element.preferredHeight = _fontSize + 10f;
		element.flexibleWidth = 1f;
		input.gameObject.SetActive(true);
		return input;
	}

	private static void RefreshClassSelection()
	{
		SelectClassScreen screen = UI.Get<SelectClassScreen>();
		if ((UnityEngine.Object)(object)screen == (UnityEngine.Object)null || !((Component)screen).gameObject.activeInHierarchy)
		{
			return;
		}
		AccessTools.Method(typeof(SelectClassScreen), "FreePanels").Invoke(screen, null);
		AccessTools.Method(typeof(SelectClassScreen), "OnEnable").Invoke(screen, null);
	}

	private TMP_InputField Input(Transform parent)
	{
		GameObject go = new GameObject("nameInput", new Type[2]
		{
			typeof(RectTransform),
			typeof(Image)
		});
		go.transform.SetParent(parent, false);
		((Graphic)go.GetComponent<Image>()).color = new Color(0f, 0f, 0f, 0.55f);
		LayoutElement element = go.AddComponent<LayoutElement>();
		element.preferredHeight = _fontSize + 10f;
		element.flexibleWidth = 1f;
		RectTransform viewport = go.GetComponent<RectTransform>();
		go.AddComponent<RectMask2D>();
		GameObject textGo = new GameObject("text", new Type[1] { typeof(RectTransform) });
		textGo.transform.SetParent(go.transform, false);
		RectTransform textRect = (RectTransform)textGo.transform;
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(4f, 1f);
		textRect.offsetMax = new Vector2(-4f, -1f);
		TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
		((TMP_Text)text).fontSize = _fontSize;
		((TMP_Text)text).color = Color.white;
		((TMP_Text)text).alignment = TextAlignmentOptions.MidlineLeft;
		if ((UnityEngine.Object)(object)_font != (UnityEngine.Object)null)
		{
			((TMP_Text)text).font = _font;
		}
		TMP_InputField input = go.AddComponent<TMP_InputField>();
		input.textViewport = viewport;
		input.textComponent = text;
		input.characterLimit = 32;
		input.pointSize = _fontSize;
		return input;
	}

	private static T Resolve<T>() where T : class
	{
		try
		{
			return UI.Resolve<T>();
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)(ModMain.LogTag + " resolve " + typeof(T).Name + " failed: " + ex.Message));
			return null;
		}
	}

	private static string ClassName(string classId)
	{
		if (string.IsNullOrEmpty(classId))
		{
			return "Class";
		}
		string key = "class." + classId + ".name";
		string text = Localization.Get(key, false);
		return string.IsNullOrEmpty(text) || text == key ? classId : text;
	}

	private static string PerkName(string perkId)
	{
		if (string.IsNullOrEmpty(perkId))
		{
			return "Unbound";
		}
		string key = "perk." + perkId + ".name";
		string text = Localization.Get(key, false);
		return string.IsNullOrEmpty(text) || text == key ? perkId : text;
	}

	private static Sprite ClassSprite(MercenaryClassRecord record)
	{
		MercenaryClassDescriptor descriptor = record != null ? record.ContentDescriptor as MercenaryClassDescriptor : null;
		return descriptor != null ? descriptor.SmallIcon : null;
	}

	private static Sprite PerkSprite(string perkId)
	{
		PerkRecord record = string.IsNullOrEmpty(perkId) ? null : Data.Perks.GetRecord(perkId, true);
		PerkDescriptor descriptor = record != null ? record.ContentDescriptor as PerkDescriptor : null;
		return descriptor != null ? descriptor.Icon : UnboundIcon.GetSprite();
	}

	private static Color Title()
	{
		return new Color(0.91f, 0.96f, 0.94f, 1f);
	}

	private static Color Muted()
	{
		return new Color(0.45f, 0.62f, 0.56f, 1f);
	}

	private static Color Warn()
	{
		return new Color(0.9f, 0.72f, 0.32f, 1f);
	}
}
