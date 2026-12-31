using System;

namespace Spirewise.Crystal;

public sealed class CsObservation
{
	public UInt128 Revealed = CsRules.Cleared;

	public readonly UInt128[] Seen = new UInt128[CsRules.TypeCount];

	public UInt128 SeenAny
	{
		get
		{
			UInt128 result = (byte)0;
			UInt128[] seen = Seen;
			foreach (UInt128 uInt in seen)
			{
				result |= uInt;
			}
			return result;
		}
	}

	public UInt128 RevealedEmpty => Revealed & ~SeenAny;

	public CsObservation Clone()
	{
		CsObservation csObservation = new CsObservation
		{
			Revealed = Revealed
		};
		Array.Copy(Seen, csObservation.Seen, Seen.Length);
		return csObservation;
	}
}
