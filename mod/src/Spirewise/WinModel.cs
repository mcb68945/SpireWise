using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class WinModel
{
	[JsonPropertyName("a")]
	public double A { get; set; }

	[JsonPropertyName("hp")]
	public double Hp { get; set; }

	[JsonPropertyName("mhp")]
	public double Mhp { get; set; }

	[JsonPropertyName("gold")]
	public double Gold { get; set; }

	[JsonPropertyName("relics")]
	public double Relics { get; set; }

	[JsonPropertyName("k")]
	public double K { get; set; }

	[JsonPropertyName("fl")]
	public double Fl { get; set; }

	[JsonPropertyName("bucket")]
	public double[] Bucket { get; set; } = new double[6];


	[JsonPropertyName("deck")]
	public Dictionary<string, double> Deck { get; set; } = new Dictionary<string, double>();

}
