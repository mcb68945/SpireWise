using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class EventOptionValue
{
	[JsonPropertyName("value")]
	public double Value { get; set; }

	[JsonPropertyName("n")]
	public int N { get; set; }
}
