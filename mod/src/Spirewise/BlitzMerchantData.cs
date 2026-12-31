using System.Collections.Generic;

namespace Spirewise;

public sealed class BlitzMerchantData
{
	public double intercept { get; set; }

	public double asc { get; set; }

	public double hp { get; set; }

	public List<double> act { get; set; } = new List<double>();


	public Dictionary<string, double> @char { get; set; } = new Dictionary<string, double>();


	public double coop { get; set; }

	public Dictionary<string, double> pick { get; set; } = new Dictionary<string, double>();


	public Dictionary<string, double> lo90 { get; set; } = new Dictionary<string, double>();


	public Dictionary<string, double> hi90 { get; set; } = new Dictionary<string, double>();


	public Dictionary<string, double> lo90c { get; set; } = new Dictionary<string, double>();


	public Dictionary<string, double> hi90c { get; set; } = new Dictionary<string, double>();


	public double even_gap { get; set; } = 0.015;

}
