using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class CardModelData
{
	[JsonPropertyName("a")]
	public double A { get; set; }

	[JsonPropertyName("beta")]
	public double Beta { get; set; }

	[JsonPropertyName("k")]
	public double K { get; set; }

	[JsonPropertyName("bucket")]
	public double[] Bucket { get; set; } = new double[6];


	[JsonPropertyName("delta")]
	public Dictionary<string, double> Delta { get; set; } = new Dictionary<string, double>();


	[JsonPropertyName("gamma")]
	public Dictionary<string, double> Gamma { get; set; } = new Dictionary<string, double>();


	[JsonPropertyName("value")]
	public double Value { get; set; }

	[JsonPropertyName("offers")]
	public int Offers { get; set; }

	[JsonPropertyName("beta_act")]
	public double[]? BetaAct { get; set; }

	[JsonPropertyName("np")]
	public double[]? Np { get; set; }

	[JsonPropertyName("mate")]
	public Dictionary<string, double>? Mate { get; set; }

	[JsonPropertyName("pnp")]
	public double[]? Pnp { get; set; }

	[JsonPropertyName("pmate")]
	public Dictionary<string, double>? Pmate { get; set; }
}
