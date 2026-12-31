using System;
using System.Collections.Generic;

namespace Spirewise.Crystal;

public sealed class CsAnalysis
{
	public const int Cells = 121;

	public readonly double[] PGood = new double[121];

	public readonly double[] PCurse = new double[121];

	public readonly double[][] PPartial = new double[CsRules.TypeCount][];

	public int Samples;

	public double EffectiveSamples;

	public CsAnalysis()
	{
		for (int i = 0; i < PPartial.Length; i++)
		{
			PPartial[i] = new double[121];
		}
	}

	public static CsAnalysis From(CsObservation obs, List<CsParticle> ps, double[] values)
	{
		CsAnalysis csAnalysis = new CsAnalysis
		{
			Samples = ps.Count
		};
		double num = 0.0;
		double num2 = 0.0;
		foreach (CsParticle p in ps)
		{
			num += p.Weight;
			num2 += p.Weight * p.Weight;
		}
		if (num <= 0.0)
		{
			return csAnalysis;
		}
		csAnalysis.EffectiveSamples = num * num / num2;
		foreach (CsParticle p2 in ps)
		{
			double num3 = p2.Weight / num;
			for (int i = 0; i < p2.Pos.Length; i++)
			{
				CsRules.ItemDef itemDef = CsRules.Items[i];
				UInt128 item = CsSolver.Foot[i][p2.Pos[i]].Mask;
				UInt128 uInt = item & ~obs.Revealed;
				if (uInt == UInt128.Zero)
				{
					continue;
				}
				bool flag = (item & obs.Revealed) != UInt128.Zero;
				bool flag2 = values[(int)itemDef.Type] > 0.0;
				while (uInt != UInt128.Zero)
				{
					int num4 = (int)UInt128.TrailingZeroCount(uInt);
					uInt &= uInt - UInt128.One;
					if (flag2)
					{
						csAnalysis.PGood[num4] += num3;
					}
					else
					{
						csAnalysis.PCurse[num4] += num3;
					}
					if (flag)
					{
						csAnalysis.PPartial[(int)itemDef.Type][num4] += num3;
					}
				}
			}
		}
		return csAnalysis;
	}
}
