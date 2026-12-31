using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Spirewise;

public sealed class RunContext
{
	public string CharKey = "";

	public string DataVersion = "";

	public string? GameVersion;

	public List<string> DeckIds = new List<string>();

	public List<bool> DeckUpgraded = new List<bool>();

	public HashSet<string> DeckSet = new HashSet<string>();

	public HashSet<string> Context = new HashSet<string>();

	public int Floor;

	public bool Blitz;

	public bool Dread;

	public int Ascension;

	public int Players;

	public List<string>? Mates;

	public int Hp;

	public int MaxHp;

	public int Gold;

	public int Relics;

	private static string? _lastMode;

	public static bool IsStandardRun(object state)
	{
		string text = "Standard";
		bool flag = false;
		try
		{
			Type type = state.GetType();
			text = type.GetProperty("GameMode")?.GetValue(state)?.ToString() ?? "Standard";
			object obj = type.GetProperty("IsCustomGame")?.GetValue(state);
			flag = obj is bool && (bool)obj;
		}
		catch
		{
		}
		bool flag2 = (text == "Standard" || text == "Dread") && !flag;
		string text2 = text + (flag ? "/custom" : "");
		if (text2 != _lastMode)
		{
			_lastMode = text2;
			if (!flag2)
			{
				Plugin.Log(text + (flag ? " (custom)" : "") + " run: SpireWise's data only covers standard A10 runs, so labels are off for this run");
			}
		}
		return flag2;
	}

	public static string CharKeyOf(string id)
	{
		string text;
		if (!id.Contains('.'))
		{
			text = id;
		}
		else
		{
			int num = id.IndexOf('.') + 1;
			text = id.Substring(num, id.Length - num);
		}
		return text.ToLowerInvariant();
	}

	public static bool IsBlitzRun(object state)
	{
		try
		{
			Type type = state.GetType();
			int result;
			if (type.GetProperty("GameMode")?.GetValue(state)?.ToString() == "Blitz")
			{
				object obj = type.GetProperty("IsCustomGame")?.GetValue(state);
				result = ((!(obj is bool) || !(bool)obj) ? 1 : 0);
			}
			else
			{
				result = 0;
			}
			return (byte)result != 0;
		}
		catch
		{
			return false;
		}
	}

	public static RunContext? Current(bool allowBlitz = false)
	{
		RunState runState = RunManager.Instance.DebugOnlyGetState();
		if (runState == null)
		{
			return null;
		}
		bool flag = allowBlitz && IsBlitzRun(runState);
		if (!flag && !IsStandardRun(runState))
		{
			return null;
		}
		Player me = LocalContext.GetMe(runState.Players);
		if (me == null)
		{
			return null;
		}
		RunContext runContext = new RunContext
		{
			CharKey = CharKeyOf(me.Character.Id.ToString()),
			GameVersion = ReleaseInfoManager.Instance.ReleaseInfo?.Version,
			Floor = runState.TotalFloor,
			Blitz = flag,
			Dread = (runState.GetType().GetProperty("GameMode")?.GetValue(runState)?.ToString() == "Dread"),
			Ascension = runState.AscensionLevel,
			Players = runState.Players.Count
		};
		runContext.DataVersion = ModelStore.PickVersion(runContext.GameVersion);
		if (flag)
		{
			int num = Math.Clamp(runState.CurrentActIndex, 0, 2);
			int num2 = Math.Clamp(runState.TotalFloor - 1 - 8 * num, 0, 7);
			runContext.Floor = num * 17 + 1 + 2 * num2;
		}
		runContext.DeckIds = me.Deck.Cards.Select((CardModel c) => c.Id.ToString()).ToList();
		runContext.DeckUpgraded = me.Deck.Cards.Select((CardModel c) => c.IsUpgraded).ToList();
		try
		{
			runContext.Hp = me.Creature.CurrentHp;
			runContext.MaxHp = me.Creature.MaxHp;
			runContext.Gold = me.Gold;
			runContext.Relics = me.Relics.Count;
		}
		catch
		{
		}
		runContext.DeckSet = new HashSet<string>(runContext.DeckIds);
		runContext.Context = new HashSet<string>(runContext.DeckSet);
		try
		{
			foreach (RelicModel relic in me.Relics)
			{
				runContext.Context.Add(relic.Id.ToString());
			}
		}
		catch
		{
		}
		int players = runContext.Players;
		if (players >= 2 && players <= 4)
		{
			runContext.Mates = (from p in runState.Players
				where !LocalContext.IsMe(p)
				select CharKeyOf(p.Character.Id.ToString())).ToList();
		}
		return runContext;
	}
}
