using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace CustomizableClasses;

internal static class ClassCatalog
{
	internal const string UnboundId = "qmcf_unbound";

	internal const string EntryPrefix = "qmcf_class|";

	internal const string ClassIdPrefix = "qmcf_c";

	private static readonly FieldInfo PurchasedPerksField = AccessTools.Field(typeof(MagnumProgression), "_purchasedPerks");

	private static readonly FieldInfo LocalizationDbField = AccessTools.Field(typeof(Localization), "db");

	internal static bool IsCustomClass(string id)
	{
		return !string.IsNullOrEmpty(id) && id.StartsWith(ClassIdPrefix, StringComparison.Ordinal);
	}

	internal static int SlotIndex(MagnumProjectParameterType type)
	{
		switch (type)
		{
		case MagnumProjectParameterType.Perk0:
			return 0;
		case MagnumProjectParameterType.Perk1:
			return 1;
		case MagnumProjectParameterType.Perk2:
			return 2;
		case MagnumProjectParameterType.Perk3:
			return 3;
		case MagnumProjectParameterType.Perk4:
			return 4;
		case MagnumProjectParameterType.Perk5:
			return 5;
		default:
			return -1;
		}
	}

	internal static List<int> UnboundSlots(MagnumProject project, int perkCount)
	{
		List<int> list = new List<int>();
		if (project == null || project.AppliedModifications == null || project.IsInDevelopment && project.AppliedModifications.Count == 0)
		{
			return list;
		}
		foreach (KeyValuePair<string, string> applied in project.AppliedModifications)
		{
			if (applied.Value != UnboundId)
			{
				continue;
			}
			MagnumProjectParameter parameter = Data.MagnumProjectParameters.GetRecord(applied.Key, true);
			int index = parameter != null ? SlotIndex(parameter.ParameterType) : -1;
			if (index >= 0 && index < perkCount && !list.Contains(index))
			{
				list.Add(index);
			}
		}
		list.Sort();
		return list;
	}

	internal static bool IsAssigned(Mercenaries mercenaries, string classId)
	{
		if (mercenaries == null || string.IsNullOrEmpty(classId))
		{
			return false;
		}
		if (mercenaries.Values != null)
		{
			foreach (Mercenary mercenary in mercenaries.Values)
			{
				if (mercenary != null && mercenary.MercClassId == classId)
				{
					return true;
				}
			}
		}
		if (mercenaries.MutatedQuasimorph != null && mercenaries.MutatedQuasimorph.MercClassId == classId)
		{
			return true;
		}
		return mercenaries.ChangedMercenary != null && mercenaries.ChangedMercenary.MercClassId == classId;
	}

	internal static void Restore(State state)
	{
		if (state == null)
		{
			return;
		}
		MagnumProgression progression = state.Get<MagnumProgression>();
		Mercenaries mercenaries = state.Get<Mercenaries>();
		List<string> perks = GetPerkList(progression);
		if (perks == null)
		{
			return;
		}
		int restored = 0;
		foreach (string entry in perks)
		{
			if (TryParse(entry, out string classId, out string baseId, out List<string> perkIds, out string name) && EnsureRecord(classId, baseId, perkIds, name, mercenaries))
			{
				restored++;
			}
		}
		if (restored > 0)
		{
			Debug.Log((object)(ModMain.LogTag + " restored " + restored + " custom class(es)."));
		}
	}

	internal static string Create(MagnumProgression progression, Mercenaries mercenaries, string baseId, List<string> perkIds, string name)
	{
		MercenaryClassRecord baseRecord = Data.MercenaryClasses.GetRecord(baseId, true);
		if (baseRecord == null)
		{
			throw new InvalidOperationException("Base class '" + baseId + "' is missing.");
		}
		string classId = NewId();
		EnsureRecord(classId, baseId, perkIds, name, mercenaries);
		List<string> perks = GetPerkList(progression);
		if (perks != null)
		{
			perks.Add(Format(classId, baseId, perkIds, name));
		}
		return classId;
	}

	internal static bool TryDelete(MagnumProgression progression, Mercenaries mercenaries, string classId)
	{
		if (!IsCustomClass(classId) || IsAssigned(mercenaries, classId))
		{
			return false;
		}
		Data.MercenaryClasses.RemoveRecord(classId);
		if (mercenaries != null && mercenaries.UnlockedClasses != null)
		{
			mercenaries.UnlockedClasses.Remove(classId);
		}
		List<string> perks = GetPerkList(progression);
		if (perks != null)
		{
			perks.RemoveAll((string entry) => TryParse(entry, out string id, out _, out _, out _) && id == classId);
		}
		return true;
	}

	internal static List<CustomClassInfo> ListSaved(MagnumProgression progression)
	{
		List<CustomClassInfo> list = new List<CustomClassInfo>();
		List<string> perks = GetPerkList(progression);
		if (perks == null)
		{
			return list;
		}
		foreach (string entry in perks)
		{
			if (TryParse(entry, out string classId, out string baseId, out List<string> perkIds, out string name))
			{
				list.Add(new CustomClassInfo(classId, baseId, perkIds, name));
				SetClassName(classId, string.IsNullOrEmpty(name) ? classId : name);
			}
		}
		return list;
	}

	internal static List<string> GetPerkList(MagnumProgression progression)
	{
		return progression != null ? PurchasedPerksField.GetValue(progression) as List<string> : null;
	}

	private static bool EnsureRecord(string classId, string baseId, List<string> perkIds, string name, Mercenaries mercenaries)
	{
		MercenaryClassRecord baseRecord = Data.MercenaryClasses.GetRecord(baseId, true);
		if (baseRecord == null || perkIds == null || perkIds.Count == 0)
		{
			Debug.LogWarning((object)(ModMain.LogTag + " skipped custom class " + classId + " because '" + baseId + "' is missing."));
			return false;
		}
		if (Data.MercenaryClasses.GetRecord(classId, true) == null)
		{
			MercenaryClassRecord created = baseRecord.Clone(classId);
			created.PerkIds = new List<string>(perkIds);
			Data.MercenaryClasses.AddRecord(classId, created);
		}
		if (mercenaries != null && mercenaries.UnlockedClasses != null && !mercenaries.UnlockedClasses.Contains(classId))
		{
			mercenaries.UnlockedClasses.Add(classId);
		}
		SetClassName(classId, string.IsNullOrEmpty(name) ? classId : name);
		return true;
	}

	private static string NewId()
	{
		string id;
		do
		{
			id = ClassIdPrefix + Guid.NewGuid().ToString("N").Substring(0, 8);
		}
		while (Data.MercenaryClasses.GetRecord(id, true) != null);
		return id;
	}

	private static string Format(string classId, string baseId, List<string> perkIds, string name)
	{
		return EntryPrefix + classId + "|" + baseId + "|" + string.Join(",", perkIds.ToArray()) + "|" + Uri.EscapeDataString(name ?? string.Empty);
	}

	private static bool TryParse(string entry, out string classId, out string baseId, out List<string> perkIds, out string name)
	{
		classId = null;
		baseId = null;
		perkIds = null;
		name = null;
		if (string.IsNullOrEmpty(entry) || !entry.StartsWith(EntryPrefix, StringComparison.Ordinal))
		{
			return false;
		}
		string[] parts = entry.Split(new char[1] { '|' });
		if (parts.Length < 5 || !IsCustomClass(parts[1]) || string.IsNullOrEmpty(parts[2]))
		{
			return false;
		}
		classId = parts[1];
		baseId = parts[2];
		perkIds = new List<string>(parts[3].Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
		name = Uri.UnescapeDataString(parts[4]);
		return perkIds.Count > 0;
	}

	private static void SetClassName(string classId, string name)
	{
		Localization instance = Singleton<Localization>.Instance;
		if (instance == null)
		{
			return;
		}
		Dictionary<Localization.Lang, Dictionary<string, string>> db = LocalizationDbField.GetValue(instance) as Dictionary<Localization.Lang, Dictionary<string, string>>;
		if (db == null)
		{
			return;
		}
		string key = "class." + classId + ".name";
		foreach (KeyValuePair<Localization.Lang, Dictionary<string, string>> item in db)
		{
			item.Value[key] = name;
		}
	}

	internal sealed class CustomClassInfo
	{
		internal readonly string ClassId;

		internal readonly string BaseId;

		internal readonly List<string> PerkIds;

		internal readonly string Name;

		internal CustomClassInfo(string classId, string baseId, List<string> perkIds, string name)
		{
			ClassId = classId;
			BaseId = baseId;
			PerkIds = perkIds;
			Name = name;
		}
	}
}
