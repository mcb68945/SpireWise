using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class EventData
{
	[JsonPropertyName("version")]
	public string Version { get; set; } = "";


	[JsonPropertyName("options")]
	public Dictionary<string, EventOptionValue> Options { get; set; } = new Dictionary<string, EventOptionValue>();

}
