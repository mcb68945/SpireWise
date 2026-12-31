using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Debug;

namespace Spirewise;

/// <summary>
/// Cards whose numbers changed in a beta patch. A card is flagged ("changed in v0.11x") instead of scored when the game
/// is at or past that patch and the data file used for it predates the patch. Once newer data ships, the flag goes away.
/// </summary>
public static class PatchChanges
{
	private static readonly Version V114 = new Version(0, 114, 0);

	private static readonly Version V115 = new Version(0, 115, 0);

	private static readonly HashSet<string> Changed114 = new HashSet<string>(StringComparer.Ordinal)
	{
		"CARD.MY_SHINIES", "CARD.OPTIMISM", "CARD.GROWTH", "CARD.ARROW_STAB", "CARD.FLORESCENCE", "CARD.THE_SHOT", "CARD.TUNE", "CARD.TWIN_SHOT", "CARD.MYTHIC_FORM", "CARD.CHO_READY",
		"CARD.UPROOT", "CARD.HEAVY_SHOT", "CARD.PUNCH_OF_JOY", "CARD.MOTIF", "CARD.EXPLOSIVE_ARROWS", "CARD.LULLABY", "CARD.WAH_HAMMER", "CARD.REPEAT_SHOT", "CARD.WAH_SYMPHONY", "CARD.RECALL",
		"CARD.TRICK_SHOT", "CARD.VIOLENT_CHORD", "CARD.HARMONIC_SHIELD", "CARD.SONG_PATH", "CARD.VITRIOL", "CARD.CHO_FIRM", "CARD.CHO_BARBS", "CARD.BOUNCE", "CARD.SORROWFUL_STRIKE", "CARD.ARCHERY",
		"CARD.MELODIC_SHOT", "CARD.WAH_KI", "CARD.SELF_DEPRECATE", "CARD.KI_REST", "CARD.JEST", "CARD.SERRATED_ARROWS", "CARD.CHO_CHORUS", "CARD.QUIETUS", "CARD.WAH_CHO_KI", "CARD.QUIVER",
		"CARD.KI_VERSE", "CARD.SHOW_OFF", "CARD.SIMPLETON", "CARD.ALL_IS_WELL", "CARD.HONING", "CARD.THE_HIEROPHANT", "CARD.THE_EMPEROR", "CARD.THE_TOWER", "CARD.TEMPERANCE", "CARD.THE_SUN",
		"CARD.THE_HERMIT", "CARD.DEATH"
	};

	// v0.115.0 beta (2026-12-11): Necrobinder and Fool balance changes
	private static readonly HashSet<string> Changed115 = new HashSet<string>(StringComparer.Ordinal)
	{
		"CARD.FEAR", "CARD.DEATH_MARCH", "CARD.SCULPTING_STRIKE", "CARD.BLIGHT_STRIKE", "CARD.SOW",
		"CARD.SHOW_OFF", "CARD.LOCKED_IN", "CARD.STEADY_CADENCE", "CARD.HARMONIC_SHIELD", "CARD.TUNE", "CARD.VIOLENT_CHORD",
		"CARD.CHO_CHORUS", "CARD.YAH", "CARD.OPTIMISM", "CARD.DISLIKE_YOU", "CARD.KI_VERSE", "CARD.COMPOST", "CARD.SIMPLETON",
		"CARD.ANGUISH", "CARD.GROWTH", "CARD.LULLABY", "CARD.ARROW_STAB", "CARD.EPIC_RETRIEVAL", "CARD.TIMBER", "CARD.CODA",
		"CARD.TWIN_SHOT", "CARD.BLOSSOM_SHOT", "CARD.TRICK_SHOT", "CARD.NAIL", "CARD.HOBBLING_SHOT"
	};

	private static readonly Dictionary<string, bool> StaleFile = new Dictionary<string, bool>();

	/// <summary>The latest patch that changed this card, or null.</summary>
	private static Version? ChangedIn(string? cardId)
	{
		if (cardId == null)
		{
			return null;
		}
		if (Changed115.Contains(cardId))
		{
			return V115;
		}
		if (Changed114.Contains(cardId))
		{
			return V114;
		}
		return null;
	}

	public static string LabelFor(string? cardId)
	{
		return Loc.T((ChangedIn(cardId) == V115) ? "changed in v0.115" : "changed in v0.114");
	}

	private static bool Stale(string file, Version patch)
	{
		string key = file + "@" + patch;
		if (StaleFile.TryGetValue(key, out var value))
		{
			return value;
		}
		try
		{
			string text = ReleaseInfoManager.Instance.ReleaseInfo?.Version;
			if (ModelStore.Ver(text) < patch)
			{
				value = false;
			}
			else
			{
				string? text2 = ModelStore.FindResource(ModelStore.PickVersion(text), file);
				value = ModelStore.Ver(((text2 != null) ? text2.Replace('\\', '/').Split('/')[0] : null) ?? "") < patch;
			}
		}
		catch
		{
			value = false;
		}
		StaleFile[key] = value;
		return value;
	}

	public static bool IsChanged(string? cardId, string? charKey)
	{
		Version? v = ChangedIn(cardId);
		if (v != null && charKey != null)
		{
			return Stale(charKey + ".json.gz", v);
		}
		return false;
	}

	public static bool IsChangedIn(string? cardId, string file)
	{
		Version? v = ChangedIn(cardId);
		if (v != null)
		{
			return Stale(file, v);
		}
		return false;
	}
}
