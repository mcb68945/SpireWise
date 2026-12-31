using System.Collections.Generic;

namespace Spirewise;

public sealed class BlitzStartData
{
	public string model { get; set; } = "";


	public double calib { get; set; } = 1.0;


	public double even_gap { get; set; } = 0.015;


	public Dictionary<string, BlitzStartChar> characters { get; set; } = new Dictionary<string, BlitzStartChar>();

}
