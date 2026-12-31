using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class CharacterData
{
	[JsonPropertyName("version")]
	public string Version { get; set; } = "";


	[JsonPropertyName("runs")]
	public int Runs { get; set; }

	[JsonPropertyName("models")]
	public Dictionary<string, CardModelData> Models { get; set; } = new Dictionary<string, CardModelData>();


	[JsonPropertyName("simple")]
	public Dictionary<string, SimpleCardData> Simple { get; set; } = new Dictionary<string, SimpleCardData>();


	[JsonPropertyName("mode")]
	public string? Mode { get; set; }
}
