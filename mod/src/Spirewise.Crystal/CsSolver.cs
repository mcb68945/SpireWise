using System;
using System.Collections.Generic;

namespace Spirewise.Crystal;

public sealed class CsSolver
{
	public static readonly (int X, int Y, UInt128 Mask)[][] Foot = BuildFoot();

	private static readonly int[] CopiesAfter = BuildCopiesAfter();

	private static (int, int, UInt128)[][] BuildFoot()
	{
		(int, int, UInt128)[][] array = new(int, int, UInt128)[CsRules.Items.Length][];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = CsRules.Footprints(CsRules.Items[i].W, CsRules.Items[i].H);
		}
		return array;
	}

	private static int[] BuildCopiesAfter()
	{
		int[] array = new int[CsRules.Items.Length];
		for (int i = 0; i < array.Length; i++)
		{
			for (int j = i + 1; j < array.Length; j++)
			{
				if (CsRules.Items[j].Type == CsRules.Items[i].Type)
				{
					array[i]++;
				}
			}
		}
		return array;
	}

	private static int CoverLowerBound(UInt128 cells, int w, int h)
	{
		if (cells == UInt128.Zero)
		{
			return 0;
		}
		Span<int> span = stackalloc int[121];
		Span<int> span2 = stackalloc int[121];
		int num = 0;
		while (cells != UInt128.Zero)
		{
			int num2 = (int)UInt128.TrailingZeroCount(cells);
			cells &= cells - UInt128.One;
			int num3 = num2 / 11;
			int num4 = num2 % 11;
			bool flag = true;
			for (int i = 0; i < num; i++)
			{
				if (Math.Abs(span[i] - num3) < w && Math.Abs(span2[i] - num4) < h)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				span[num] = num3;
				span2[num] = num4;
				num++;
			}
		}
		return num;
	}

	public static List<CsParticle> Sample(CsObservation obs, int count, Random rng, int maxTries = 0)
	{
		if (maxTries <= 0)
		{
			maxTries = count * 20;
		}
		List<CsParticle> list = new List<CsParticle>(count);
		UInt128 revealedEmpty = obs.RevealedEmpty;
		UInt128[] array = new UInt128[CsRules.TypeCount];
		UInt128 seenAny = obs.SeenAny;
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = seenAny & ~obs.Seen[i];
		}
		int[] array2 = new int[121];
		UInt128[] array3 = new UInt128[CsRules.TypeCount];
		for (int j = 0; j < maxTries; j++)
		{
			if (list.Count >= count)
			{
				break;
			}
			UInt128 cleared = CsRules.Cleared;
			Array.Copy(obs.Seen, array3, array3.Length);
			int[] array4 = new int[CsRules.Items.Length];
			double num = 1.0;
			bool flag = true;
			for (int k = 0; k < CsRules.Items.Length && flag; k++)
			{
				int type = (int)CsRules.Items[k].Type;
				int num2 = CopiesAfter[k];
				int w = CsRules.Items[k].W;
				int h = CsRules.Items[k].H;
				bool flag2 = array3[type] != UInt128.Zero;
				(int, int, UInt128)[] array5 = Foot[k];
				int num3 = 0;
				int num4 = 0;
				UInt128 uInt = revealedEmpty | array[type];
				for (int l = 0; l < array5.Length; l++)
				{
					UInt128 item = array5[l].Item3;
					if (!((item & cleared) != UInt128.Zero))
					{
						num3++;
						if (!((item & uInt) != UInt128.Zero) && (!flag2 || CoverLowerBound(array3[type] & ~item, w, h) <= num2))
						{
							array2[num4++] = l;
						}
					}
				}
				if (num4 == 0)
				{
					flag = false;
					break;
				}
				int num5 = (array4[k] = array2[rng.Next(num4)]);
				num *= (double)num4 / (double)num3;
				cleared |= array5[num5].Item3;
				array3[type] &= ~array5[num5].Item3;
			}
			if (flag)
			{
				list.Add(new CsParticle(array4, num));
			}
		}
		return list;
	}

	public static double LogPrior(int[] pos)
	{
		UInt128 cleared = CsRules.Cleared;
		double num = 0.0;
		for (int i = 0; i < pos.Length; i++)
		{
			(int, int, UInt128)[] array = Foot[i];
			int num2 = 0;
			for (int j = 0; j < array.Length; j++)
			{
				if ((array[j].Item3 & cleared) == UInt128.Zero)
				{
					num2++;
				}
			}
			if (num2 == 0)
			{
				return double.NegativeInfinity;
			}
			num -= Math.Log(num2);
			cleared |= array[pos[i]].Item3;
		}
		return num;
	}

	public static List<CsParticle> SamplePosterior(CsObservation obs, int count, Random rng, int sweeps = 3)
	{
		List<CsParticle> list = Sample(obs, count, rng);
		if (list.Count == 0)
		{
			return list;
		}
		double num = 0.0;
		foreach (CsParticle item3 in list)
		{
			num += item3.Weight;
		}
		List<CsParticle> list2 = new List<CsParticle>(count);
		double num2 = num / (double)count;
		double num3 = rng.NextDouble() * num2;
		double num4 = 0.0;
		int i = 0;
		for (int j = 0; j < count; j++)
		{
			for (double num5 = num3 + (double)j * num2; i < list.Count - 1 && num4 + list[i].Weight < num5; i++)
			{
				num4 += list[i].Weight;
			}
			list2.Add(new CsParticle((int[])list[i].Pos.Clone(), 1.0));
		}
		UInt128 revealedEmpty = obs.RevealedEmpty;
		UInt128 seenAny = obs.SeenAny;
		UInt128[] array = new UInt128[CsRules.TypeCount];
		for (int k = 0; k < array.Length; k++)
		{
			array[k] = seenAny & ~obs.Seen[k];
		}
		int num6 = CsRules.Items.Length;
		int[] array2 = new int[121];
		foreach (CsParticle item4 in list2)
		{
			int[] pos = item4.Pos;
			double num7 = LogPrior(pos);
			for (int l = 0; l < sweeps * num6; l++)
			{
				int num8 = rng.Next(num6);
				int type = (int)CsRules.Items[num8].Type;
				UInt128 cleared = CsRules.Cleared;
				UInt128 zero = UInt128.Zero;
				for (int m = 0; m < num6; m++)
				{
					if (m != num8)
					{
						UInt128 item = Foot[m][pos[m]].Mask;
						cleared |= item;
						if (CsRules.Items[m].Type == (CsType)type)
						{
							zero |= item;
						}
					}
				}
				UInt128 uInt = obs.Seen[type] & ~zero;
				UInt128 uInt2 = revealedEmpty | array[type] | cleared;
				(int, int, UInt128)[] array3 = Foot[num8];
				int num9 = 0;
				for (int n = 0; n < array3.Length; n++)
				{
					UInt128 item2 = array3[n].Item3;
					if (!((item2 & uInt2) != UInt128.Zero) && !((uInt & ~item2) != UInt128.Zero))
					{
						array2[num9++] = n;
					}
				}
				if (num9 <= 1)
				{
					continue;
				}
				int num10 = pos[num8];
				pos[num8] = array2[rng.Next(num9)];
				if (pos[num8] != num10)
				{
					double num11 = LogPrior(pos);
					if (num11 >= num7 || rng.NextDouble() < Math.Exp(num11 - num7))
					{
						num7 = num11;
					}
					else
					{
						pos[num8] = num10;
					}
				}
			}
		}
		return list2;
	}
}
