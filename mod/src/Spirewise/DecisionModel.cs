using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class DecisionModel
{
	[JsonPropertyName("a")]
	public double A { get; set; }

	[JsonPropertyName("beta")]
	public double Beta { get; set; }

	[JsonPropertyName("k")]
	public double K { get; set; }

	[JsonPropertyName("kn")]
	public double Kn { get; set; }

	[JsonPropertyName("shop")]
	public double Shop { get; set; }

	[JsonPropertyName("ancient")]
	public double Ancient { get; set; }

	[JsonPropertyName("bucket")]
	public double[] Bucket { get; set; } = new double[6];


	[JsonPropertyName("delta")]
	public Dictionary<string, double> Delta { get; set; } = new Dictionary<string, double>();


	[JsonPropertyName("gamma")]
	public Dictionary<string, double> Gamma { get; set; } = new Dictionary<string, double>();

}
