using System;
using System.Collections.Generic;

namespace Spirewise;

public sealed class RunRec
{
	public long StartTime;

	public DateTime Date;

	public string Character = "";

	public int Ascension;

	public string Mode = "Standard";

	public string Build = "";

	public bool Win;

	public bool Abandoned;

	public bool Rewound;

	public int Floors;

	public int Players;

	public int RunSeconds;

	public string KilledBy = "";

	public List<string> Deck = new List<string>();

	public List<string> Relics = new List<string>();

	public List<(string Encounter, string Type, int Damage)> Fights = new List<(string, string, int)>();

	public List<(string Card, bool Picked)> Offers = new List<(string, bool)>();
}
