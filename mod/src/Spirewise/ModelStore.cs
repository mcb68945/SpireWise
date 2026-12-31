using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Spirewise;

public static class ModelStore
{
	private static readonly Dictionary<string, CharacterData?> Cache = new Dictionary<string, CharacterData>();

	private static string[]? _versions;

	public static IReadOnlyDictionary<string, double>? BetaAdj;

	public static string[] Versions => _versions ?? (_versions = (from v in (from n in Assembly.GetExecutingAssembly().GetManifestResourceNames()
			select n.Replace('\\', '/').Split('/')[0] into v
			where v.StartsWith("v")
			select v).Distinct()
		orderby ParseVersion(v)
		select v).ToArray());

	public static string PickVersion(string? gameVersion)
	{
		string[] versions = Versions;
		if (gameVersion != null && versions.Contains<string>(gameVersion))
		{
			return gameVersion;
		}
		Version g = ParseVersion(gameVersion);
		string[] array = versions.Where((string v) => ParseVersion(v).CompareTo(g) <= 0).ToArray();
		if (array.Length == 0)
		{
			return versions[^1];
		}
		return array[^1];
	}

	public static string? FindResource(string version, string file)
	{
		string file2 = file;
		string[] manifestResourceNames = Assembly.GetExecutingAssembly().GetManifestResourceNames();
		Version v = ParseVersion(version);
		foreach (string cand in Versions.Where((string x) => ParseVersion(x).CompareTo(v) <= 0).Reverse())
		{
			string text = manifestResourceNames.FirstOrDefault((string n) => n.Replace('\\', '/') == cand + "/" + file2);
			if (text != null)
			{
				return text;
			}
		}
		return null;
	}

	public static CharacterData? Get(string version, string character)
	{
		string key = version + "/" + character;
		if (Cache.TryGetValue(key, out CharacterData value))
		{
			return value;
		}
		value = null;
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = FindResource(version, character + ".json.gz");
		if (text != null)
		{
			using Stream stream = executingAssembly.GetManifestResourceStream(text);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			value = JsonSerializer.Deserialize<CharacterData>(utf8Json);
		}
		Cache[key] = value;
		return value;
	}

	internal static Version Ver(string? v)
	{
		return ParseVersion(v);
	}

	private static Version ParseVersion(string? v)
	{
		if (v != null && Version.TryParse(v.TrimStart('v').Split('-')[0], out Version result))
		{
			return result;
		}
		return new Version(0, 0);
	}

	private static double Sig(double z)
	{
		return 1.0 / (1.0 + Math.Exp(0.0 - z));
	}

	public static double Typical(CharacterData data, ICollection<string> context, int deckSize, int floor, IReadOnlyList<string>? teammates = null)
	{
		double num = 0.0;
		double num2 = 0.0;
		foreach (var (card, cardModelData2) in data.Models)
		{
			if (cardModelData2.Offers > 0)
			{
				num += (double)cardModelData2.Offers * Evaluate(data, card, context, deckSize, floor, teammates).Gain;
				num2 += (double)cardModelData2.Offers;
			}
		}
		if (!(num2 > 0.0))
		{
			return 0.0;
		}
		return num / num2;
	}

	public static Score Evaluate(CharacterData data, string card, ICollection<string> deckSet, int deckSize, int floor, IReadOnlyList<string>? teammates = null)
	{
		if (data.Models.TryGetValue(card, out CardModelData value))
		{
			int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
			double num2 = value.A + value.Bucket[num] + value.K * (double)deckSize / 10.0;
			double num3 = 0.0;
			foreach (string item in deckSet)
			{
				if (value.Delta.TryGetValue(item, out var value2))
				{
					num2 += value2;
				}
				if (value.Gamma.TryGetValue(item, out var value3))
				{
					num3 += value3;
				}
			}
			if (value.Np != null && value.Pnp != null && teammates != null)
			{
				int num4 = Math.Clamp(teammates.Count + 1, 2, 4) - 2;
				num2 += value.Np[num4];
				num3 += value.Pnp[num4];
				foreach (string teammate in teammates)
				{
					if (value.Mate != null && value.Mate.TryGetValue(teammate, out var value4))
					{
						num2 += value4;
					}
					if (value.Pmate != null && value.Pmate.TryGetValue(teammate, out var value5))
					{
						num3 += value5;
					}
				}
			}
			double num5 = value.Beta;
			double[] betaAct = value.BetaAct;
			if (betaAct != null && betaAct.Length >= 3)
			{
				num5 += ((num >= 2) ? value.BetaAct[1] : 0.0) + ((num >= 4) ? value.BetaAct[2] : 0.0);
			}
			if (BetaAdj != null && BetaAdj.TryGetValue(card, out var value6))
			{
				num5 += value6;
			}
			double num6 = Sig(num2 + num5) - Sig(num2);
			double num7 = Sig(num2 + num5 + num3) - Sig(num2);
			return new Score(num7, num7 - num6, LowData: false, Known: true);
		}
		if (data.Simple.TryGetValue(card, out SimpleCardData value7))
		{
			return new Score(value7.Value, 0.0, LowData: true, value7.Picks >= 50 && value7.Se <= 0.05);
		}
		return new Score(0.0, 0.0, LowData: true, Known: false);
	}
}
