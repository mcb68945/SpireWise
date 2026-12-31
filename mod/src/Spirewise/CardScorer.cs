using System.Collections.Generic;
using System.Linq;

namespace Spirewise;

public static class CardScorer
{
	private static readonly Dictionary<string, double> Cache = new Dictionary<string, double>();

	public static Score Score(RunContext ctx, string id)
	{
		if (PatchChanges.IsChanged(id, ctx.CharKey))
		{
			return new Score(0.0, 0.0, LowData: true, Known: false, Changed: true);
		}
		ModelStore.BetaAdj = (ctx.Blitz ? BlitzCards.For(ctx) : (ctx.Dread ? DreadCards.For(ctx) : null));
		try
		{
			return ScoreInner(ctx, id);
		}
		finally
		{
			ModelStore.BetaAdj = null;
		}
	}

	private static Score ScoreInner(RunContext ctx, string id)
	{
		CharacterData characterData = ModelStore.Get(ctx.DataVersion, ctx.CharKey);
		if (characterData == null)
		{
			return default(Score);
		}
		CharacterData characterData2 = ((ctx.Mates != null) ? ModelStore.Get(ctx.DataVersion, ctx.CharKey + ".coop") : null);
		if (characterData2 != null && characterData2.Models.ContainsKey(id))
		{
			Score score = ModelStore.Evaluate(characterData2, id, ctx.Context, ctx.DeckIds.Count, ctx.Floor, ctx.Mates);
			return score with
			{
				Gain = score.Gain - Typical(ctx, characterData2, ctx.Mates)
			};
		}
		Score score2 = ModelStore.Evaluate(characterData, id, ctx.Context, ctx.DeckIds.Count, ctx.Floor);
		if (score2.Known && characterData.Models.ContainsKey(id))
		{
			score2 = score2 with
			{
				Gain = score2.Gain - Typical(ctx, characterData, null)
			};
		}
		else if (score2.Known)
		{
			score2 = score2 with
			{
				Gain = score2.Gain - SimpleTypical(characterData)
			};
		}
		if (characterData2 == null || !score2.Known)
		{
			return score2;
		}
		return score2 with
		{
			LowData = true
		};
	}

	private static double Typical(RunContext ctx, CharacterData data, IReadOnlyList<string>? mates)
	{
		string key = $"{data.GetHashCode()}|{ctx.Blitz}|{ctx.Floor}|{ctx.DeckIds.Count}|{string.Join(",", ctx.Context.OrderBy((string x) => x))}|{((mates == null) ? "" : string.Join(",", mates))}";
		lock (Cache)
		{
			if (Cache.TryGetValue(key, out var value))
			{
				return value;
			}
			if (Cache.Count > 64)
			{
				Cache.Clear();
			}
			return Cache[key] = ModelStore.Typical(data, ctx.Context, ctx.DeckIds.Count, ctx.Floor, mates);
		}
	}

	private static double SimpleTypical(CharacterData data)
	{
		double num = 0.0;
		double num2 = 0.0;
		foreach (CardModelData value in data.Models.Values)
		{
			num += (double)value.Offers * value.Value;
			num2 += (double)value.Offers;
		}
		if (!(num2 > 0.0))
		{
			return 0.0;
		}
		return num / num2;
	}
}
