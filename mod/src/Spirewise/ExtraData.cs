using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class ExtraData
{
	[JsonPropertyName("relic")]
	public Dictionary<string, DecisionModel> Relic { get; set; } = new Dictionary<string, DecisionModel>();


	[JsonPropertyName("transform")]
	public Dictionary<string, DecisionModel> Transform { get; set; } = new Dictionary<string, DecisionModel>();


	[JsonPropertyName("rest")]
	public RestTable? Rest { get; set; }

	[JsonPropertyName("win")]
	public WinModel? Win { get; set; }
}
