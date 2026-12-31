using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace Spirewise;

public static class DecisionStore
{
	private static readonly Dictionary<string, DecisionData?> Cache = new Dictionary<string, DecisionData>();

	public static DecisionData? Get(string version, string character)
	{
		string key = version + "/" + character;
		if (Cache.TryGetValue(key, out DecisionData value))
		{
			return value;
		}
		value = null;
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = ModelStore.FindResource(version, character + ".decisions.json.gz");
		if (text != null)
		{
			using Stream stream = executingAssembly.GetManifestResourceStream(text);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			value = JsonSerializer.Deserialize<DecisionData>(utf8Json);
		}
		Cache[key] = value;
		return value;
	}

	public static double? Evaluate(DecisionModel? m, ICollection<string> deckSet, int deckSize, int floor, bool removal)
	{
		if (m == null)
		{
			return null;
		}
		int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
		double num2 = m.A + m.Bucket[num] + m.K * (double)deckSize / 10.0 + (removal ? (m.Kn + m.Shop) : 0.0);
		double num3 = 0.0;
		foreach (string item in deckSet)
		{
			if (m.Delta.TryGetValue(item, out var value))
			{
				num2 += value;
			}
			if (m.Gamma.TryGetValue(item, out var value2))
			{
				num3 += value2;
			}
		}
		return Sig(num2 + m.Beta + num3) - Sig(num2);
		static double Sig(double z)
		{
			return 1.0 / (1.0 + Math.Exp(0.0 - z));
		}
	}
}
