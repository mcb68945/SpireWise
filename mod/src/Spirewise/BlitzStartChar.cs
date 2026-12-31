using System.Collections.Generic;

namespace Spirewise;

public sealed class BlitzStartChar
{
	public int starts { get; set; }

	public double a { get; set; }

	public List<double> tier { get; set; } = new List<double>();


	public double coop { get; set; }

	public Dictionary<string, double> b { get; set; } = new Dictionary<string, double>();


	public Dictionary<string, double> pairs { get; set; } = new Dictionary<string, double>();

}
