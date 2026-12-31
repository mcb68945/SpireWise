using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace Spirewise;

public static class ExtraStore
{
	private static readonly Dictionary<string, ExtraData?> Cache = new Dictionary<string, ExtraData>();

	private static double Sig(double z)
	{
		return 1.0 / (1.0 + Math.Exp(0.0 - z));
	}

	public static ExtraData? Get(string version, string character)
	{
		string key = version + "/" + character;
		if (Cache.TryGetValue(key, out ExtraData value))
		{
			return value;
		}
		value = null;
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = ModelStore.FindResource(version, character + ".extra.json.gz");
		if (text != null)
		{
			using Stream stream = executingAssembly.GetManifestResourceStream(text);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			value = JsonSerializer.Deserialize<ExtraData>(utf8Json);
		}
		Cache[key] = value;
		return value;
	}

	public static double? Relic(DecisionModel? m, int deckSize, int floor, bool shop, bool ancient, int offered)
	{
		if (m == null)
		{
			return null;
		}
		int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
		double num2 = m.A + m.Bucket[num] + m.K * (double)deckSize / 10.0 + (shop ? m.Shop : 0.0) + (ancient ? m.Ancient : 0.0) + m.Kn * (double)offered;
		return Sig(num2 + m.Beta) - Sig(num2);
	}

	public static double? Transform(DecisionModel? m, int deckSize, int floor)
	{
		if (m == null)
		{
			return null;
		}
		int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
		double num2 = m.A + m.Bucket[num] + m.K * (double)deckSize / 10.0 + m.Kn;
		return Sig(num2 + m.Beta) - Sig(num2);
	}

	public static (double? share, int n) WinnersSmith(RestTable? t, int hp, int maxHp, int floor)
	{
		if (t == null || maxHp <= 0 || t.WinnersSmith.Length < 3)
		{
			return (share: null, n: 0);
		}
		int num = ((floor > 17) ? ((floor <= 34) ? 1 : 2) : 0);
		int num2 = Math.Clamp(hp * 10 / maxHp, 0, 9);
		return (share: t.WinnersSmith[num][num2], n: t.N[num][num2]);
	}

	public static double? WinChance(WinModel? w, ICollection<string> deckSet, int deckSize, int hp, int maxHp, int gold, int relics, int floor)
	{
		if (w == null || maxHp <= 0)
		{
			return null;
		}
		int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
		double num2 = w.A + w.Hp * Math.Clamp((double)hp / (double)maxHp, 0.0, 1.0) + w.Mhp * (double)maxHp / 100.0 + w.Gold * (double)gold / 100.0 + w.Relics * (double)relics + w.K * (double)deckSize / 10.0 + w.Fl * (double)floor / 10.0 + w.Bucket[num];
		foreach (string item in deckSet)
		{
			if (w.Deck.TryGetValue(item, out var value))
			{
				num2 += value;
			}
		}
		return Sig(num2);
	}
}
