using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class SimpleCardData
{
	[JsonPropertyName("value")]
	public double Value { get; set; }

	[JsonPropertyName("se")]
	public double Se { get; set; }

	[JsonPropertyName("picks")]
	public int Picks { get; set; }
}
