using System;
using System.Collections.Generic;
using System.Linq;

namespace Spirewise.Crystal;

public static class CsAdvisor
{
	public static double Progress = 1.5;

	public static readonly UInt128 AllCells = (UInt128.One << 121) - UInt128.One;

	public static List<CsMove> Rank(CsObservation obs, List<CsParticle> ps, int revealsLeft, double[] values)
	{
		List<CsMove> list = new List<CsMove>();
		if (ps.Count == 0 || revealsLeft <= 0)
		{
			return list;
		}
		double num = 0.0;
		foreach (CsParticle p in ps)
		{
			num += p.Weight;
		}
		UInt128 uInt = ~obs.Revealed & AllCells;
		for (int i = 0; i < 11; i++)
		{
			for (int j = 0; j < 11; j++)
			{
				UInt128 uInt2 = CsRules.BigArea(i, j) & uInt;
				if (uInt2 != UInt128.Zero)
				{
					list.Add(new CsMove(Big: true, i, j, Score(obs, ps, num, uInt2, revealsLeft, values)));
				}
				UInt128 uInt3 = CsRules.Bit(i, j) & uInt;
				if (uInt3 != UInt128.Zero)
				{
					list.Add(new CsMove(Big: false, i, j, Score(obs, ps, num, uInt3, revealsLeft, values)));
				}
			}
		}
		list.Sort((CsMove a, CsMove b) => b.Score.CompareTo(a.Score));
		return list;
	}

	private static double Score(CsObservation obs, List<CsParticle> ps, double sw, UInt128 area, int revealsLeft, double[] values)
	{
		double num = 0.0;
		foreach (CsParticle p in ps)
		{
			double num2 = 0.0;
			for (int i = 0; i < p.Pos.Length; i++)
			{
				UInt128 item = CsSolver.Foot[i][p.Pos[i]].Mask;
				UInt128 uInt = item & ~obs.Revealed;
				if (uInt == UInt128.Zero)
				{
					continue;
				}
				UInt128 uInt2 = uInt & area;
				if (!(uInt2 == UInt128.Zero))
				{
					double num3 = values[(int)CsRules.Items[i].Type];
					UInt128 uInt3 = uInt & ~area;
					if (uInt3 == UInt128.Zero)
					{
						num2 += num3;
					}
					else if (revealsLeft > 1 && RevealsToFinish(uInt3) <= revealsLeft - 1)
					{
						num2 += Progress * num3 * (double)CsRules.PopCount(uInt2) / (double)CsRules.PopCount(item);
					}
				}
			}
			num += p.Weight * num2;
		}
		return num / sw;
	}

	public static int RevealsToFinish(UInt128 cells)
	{
		int num = 99;
		int num2 = -1;
		int num3 = 99;
		int num4 = -1;
		while (cells != UInt128.Zero)
		{
			int num5 = (int)UInt128.TrailingZeroCount(cells);
			cells &= cells - UInt128.One;
			int val = num5 / 11;
			int val2 = num5 % 11;
			num = Math.Min(num, val);
			num2 = Math.Max(num2, val);
			num3 = Math.Min(num3, val2);
			num4 = Math.Max(num4, val2);
		}
		int num6 = (num2 - num) / 3 + 1;
		int num7 = (num4 - num3) / 3 + 1;
		return num6 * num7;
	}

	public static List<CsMove> RankLookahead(CsObservation obs, List<CsParticle> ps, int revealsLeft, double[] values, int topK = 12)
	{
		List<CsMove> list = Rank(obs, ps, revealsLeft, values);
		if (revealsLeft <= 1 || list.Count == 0)
		{
			return list;
		}
		double num = 0.0;
		foreach (CsParticle p in ps)
		{
			num += p.Weight;
		}
		List<CsMove> list2 = new List<CsMove>();
		foreach (CsMove item2 in list.Take(topK))
		{
			UInt128 uInt = (item2.Big ? CsRules.BigArea(item2.X, item2.Y) : CsRules.Bit(item2.X, item2.Y)) & ~obs.Revealed & AllCells;
			Dictionary<string, (CsObservation, List<CsParticle>, double, double)> dictionary = new Dictionary<string, (CsObservation, List<CsParticle>, double, double)>();
			foreach (CsParticle p2 in ps)
			{
				UInt128[] array = new UInt128[CsRules.TypeCount];
				double num2 = 0.0;
				for (int i = 0; i < p2.Pos.Length; i++)
				{
					UInt128 item = CsSolver.Foot[i][p2.Pos[i]].Mask;
					int type = (int)CsRules.Items[i].Type;
					array[type] |= item & uInt;
					UInt128 uInt2 = item & ~obs.Revealed;
					if (uInt2 != UInt128.Zero && (uInt2 & ~uInt) == UInt128.Zero)
					{
						num2 += values[type];
					}
				}
				string key = string.Join(",", array);
				if (!dictionary.TryGetValue(key, out var value))
				{
					CsObservation csObservation = obs.Clone();
					csObservation.Revealed |= uInt;
					for (int j = 0; j < array.Length; j++)
					{
						csObservation.Seen[j] |= array[j];
					}
					value = (csObservation, new List<CsParticle>(), 0.0, 0.0);
				}
				value.Item2.Add(p2);
				value.Item3 += p2.Weight;
				value.Item4 += p2.Weight * num2;
				dictionary[key] = value;
			}
			double num3 = 0.0;
			foreach (var value2 in dictionary.Values)
			{
				List<CsMove> list3 = Rank(value2.Item1, value2.Item2, revealsLeft - 1, values);
				double num4 = ((list3.Count > 0) ? list3[0].Score : 0.0);
				num3 += value2.Item4 / num + value2.Item3 / num * num4;
			}
			list2.Add(item2 with
			{
				Score = num3
			});
		}
		list2.Sort((CsMove a, CsMove b) => b.Score.CompareTo(a.Score));
		return list2;
	}
}
