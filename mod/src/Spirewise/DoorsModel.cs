using System;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class DoorsModel
{
	[JsonPropertyName("n")]
	public int N { get; set; }

	[JsonPropertyName("a")]
	public double A { get; set; }

	[JsonPropertyName("k")]
	public double K { get; set; }

	[JsonPropertyName("kb")]
	public double Kb { get; set; }

	[JsonPropertyName("r")]
	public double R { get; set; }

	[JsonPropertyName("r_n")]
	public double RN { get; set; }

	[JsonPropertyName("r_b")]
	public double RB { get; set; }

	[JsonPropertyName("r_f")]
	public double RF { get; set; }

	[JsonPropertyName("bucket")]
	public double[] Bucket { get; set; } = new double[6];


	public double RemoveMinusUpgrade(int deckSize, int basics, int floor)
	{
		int num = Math.Min((Math.Max(1, floor) - 1) / 9, 5);
		double num2 = A + Bucket[num] + K * (double)deckSize / 10.0 + Kb * (double)basics;
		double num3 = R + RN * (double)deckSize / 10.0 + RB * (double)basics + RF * (double)floor / 10.0;
		return 1.0 / (1.0 + Math.Exp(0.0 - (num2 + num3))) - 1.0 / (1.0 + Math.Exp(0.0 - num2));
	}
}
