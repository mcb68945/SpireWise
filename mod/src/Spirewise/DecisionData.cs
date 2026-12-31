using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class DecisionData
{
	[JsonPropertyName("removal")]
	public Dictionary<string, DecisionModel> Removal { get; set; } = new Dictionary<string, DecisionModel>();


	[JsonPropertyName("upgrade")]
	public Dictionary<string, DecisionModel> Upgrade { get; set; } = new Dictionary<string, DecisionModel>();


	[JsonPropertyName("doors")]
	public DoorsModel? Doors { get; set; }
}
