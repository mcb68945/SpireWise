using System;
using System.Collections.Generic;

namespace Spirewise.Crystal;

public static class CsRules
{
	public readonly record struct ItemDef(CsType Type, int W, int H);

	public const int N = 11;

	public static readonly ItemDef[] Items = new ItemDef[15]
	{
		new ItemDef(CsType.Relic, 4, 4),
		new ItemDef(CsType.PotionCommon, 1, 3),
		new ItemDef(CsType.PotionCommon, 1, 3),
		new ItemDef(CsType.PotionRare, 2, 2),
		new ItemDef(CsType.CardCommon, 2, 2),
		new ItemDef(CsType.CardUncommon, 2, 2),
		new ItemDef(CsType.CardRare, 2, 2),
		new ItemDef(CsType.Curse, 2, 2),
		new ItemDef(CsType.GoldSmall, 1, 1),
		new ItemDef(CsType.GoldSmall, 1, 1),
		new ItemDef(CsType.GoldSmall, 1, 1),
		new ItemDef(CsType.GoldSmall, 1, 1),
		new ItemDef(CsType.GoldSmall, 1, 1),
		new ItemDef(CsType.GoldBig, 2, 1),
		new ItemDef(CsType.GoldBig, 2, 1)
	};

	public static readonly int TypeCount = Enum.GetValues<CsType>().Length;

	public static readonly UInt128 Cleared = MakeCleared();

	public static int Index(int x, int y)
	{
		return x * 11 + y;
	}

	public static UInt128 Bit(int x, int y)
	{
		return UInt128.One << Index(x, y);
	}

	public static bool Has(UInt128 m, int x, int y)
	{
		return (m & Bit(x, y)) != UInt128.Zero;
	}

	public static int PopCount(UInt128 m)
	{
		return (int)UInt128.PopCount(m);
	}

	private static UInt128 MakeCleared()
	{
		List<(int, int)> list = new List<(int, int)>
		{
			(0, 0),
			(10, 0),
			(10, 10),
			(0, 10)
		};
		for (int i = 0; i < 2; i++)
		{
			List<(int, int)> list2 = new List<(int, int)>(list);
			foreach (var item5 in list)
			{
				int item = item5.Item1;
				int item2 = item5.Item2;
				for (int j = -1; j <= 1; j += 2)
				{
					if (item + j >= 0 && item + j < 11)
					{
						list2.Add((item + j, item2));
					}
				}
			}
			foreach (var item6 in list)
			{
				int item3 = item6.Item1;
				int item4 = item6.Item2;
				for (int k = -1; k <= 1; k += 2)
				{
					if (item4 + k >= 0 && item4 + k < 11)
					{
						list2.Add((item3, item4 + k));
					}
				}
			}
			list = list2;
		}
		UInt128 result = (byte)0;
		foreach (var (x, y) in list)
		{
			result |= Bit(x, y);
		}
		return result;
	}

	public static (int X, int Y, UInt128 Mask)[] Footprints(int w, int h)
	{
		List<(int, int, UInt128)> list = new List<(int, int, UInt128)>();
		for (int i = 0; i + w <= 11; i++)
		{
			for (int j = 0; j + h <= 11; j++)
			{
				UInt128 item = (byte)0;
				for (int k = 0; k < w; k++)
				{
					for (int l = 0; l < h; l++)
					{
						item |= Bit(i + k, j + l);
					}
				}
				list.Add((i, j, item));
			}
		}
		return list.ToArray();
	}

	public static UInt128 BigArea(int x, int y)
	{
		UInt128 result = (byte)0;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				if (x + i >= 0 && x + i < 11 && y + j >= 0 && y + j < 11)
				{
					result |= Bit(x + i, y + j);
				}
			}
		}
		return result;
	}
}
