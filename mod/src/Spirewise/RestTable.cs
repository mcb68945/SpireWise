using System;
using System.Text.Json.Serialization;

namespace Spirewise;

public sealed class RestTable
{
	[JsonPropertyName("winners_smith")]
	public double?[][] WinnersSmith { get; set; } = Array.Empty<double?[]>();


	[JsonPropertyName("n")]
	public int[][] N { get; set; } = Array.Empty<int[]>();

}
