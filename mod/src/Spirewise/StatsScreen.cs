using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Godot;

namespace Spirewise;

public sealed class StatsScreen
{
	private sealed record Ratio(int K, int N)
	{
		public double Value
		{
			get
			{
				if (N != 0)
				{
					return (double)K / (double)N;
				}
				return 0.0;
			}
		}
	}

	private sealed record Signed(double V);

	private sealed record Dur(double Seconds);

	private static readonly Color Bg = new Color(0.07f, 0.08f, 0.1f, 0.97f);

	private const int Font = 18;

	private readonly CanvasLayer _layer;

	private readonly Label _summary;

	private readonly OptionButton _char;

	private readonly OptionButton _asc;

	private readonly OptionButton _mode;

	private readonly OptionButton _build;

	private readonly OptionButton _result;

	private readonly OptionButton _players;

	private readonly CheckBox _abandoned;

	private readonly CheckBox _rewound;

	private readonly Tree _overview;

	private readonly Tree _runs;

	private readonly Tree _cards;

	private readonly Tree _relics;

	private readonly Tree _fights;

	private readonly List<RunRec> _all;

	private List<RunRec> _shown = new List<RunRec>();

	private readonly Dictionary<Tree, (int col, bool desc)> _sort = new Dictionary<Tree, (int, bool)>();

	private readonly Dictionary<Tree, List<object[]>> _rows = new Dictionary<Tree, List<object[]>>();

	private SceneTree? _tree;

	private bool _escWasDown = true;

	public static void Open(Node host)
	{
		try
		{
			new StatsScreen(host);
		}
		catch (Exception value)
		{
			Plugin.LogError($"run stats failed to open: {value}");
		}
	}

	private StatsScreen(Node host)
	{
		_all = RunHistoryStore.LoadAll(out var failed);
		Plugin.Log($"run stats: {_all.Count} runs loaded" + ((failed > 0) ? $", {failed} unreadable" : ""));
		_layer = new CanvasLayer
		{
			Layer = 90,
			Name = "SpireWise_RunStats"
		};
		host.AddChild(_layer, forceReadableName: false, Node.InternalMode.Disabled);
		Control control = FullRect(new Control
		{
			MouseFilter = Control.MouseFilterEnum.Stop
		});
		Loc.Theme(control);
		_layer.AddChild(control, forceReadableName: false, Node.InternalMode.Disabled);
		control.AddChild(FullRect(new ColorRect
		{
			Color = new Color(0f, 0f, 0f, 0.6f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		}), forceReadableName: false, Node.InternalMode.Disabled);
		PanelContainer panelContainer = new PanelContainer();
		panelContainer.AddThemeStyleboxOverride("panel", Box(Bg, Badges.Gold));
		panelContainer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		panelContainer.OffsetLeft = 60f;
		panelContainer.OffsetTop = 50f;
		panelContainer.OffsetRight = -60f;
		panelContainer.OffsetBottom = -50f;
		control.AddChild(panelContainer, forceReadableName: false, Node.InternalMode.Disabled);
		VBoxContainer vBoxContainer = new VBoxContainer();
		vBoxContainer.AddThemeConstantOverride("separation", 10);
		panelContainer.AddChild(vBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		HBoxContainer hBoxContainer = new HBoxContainer();
		hBoxContainer.AddChild(Text("SpireWise · Run Stats", 28, Badges.Gold), forceReadableName: false, Node.InternalMode.Disabled);
		hBoxContainer.AddChild(new Control
		{
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
		}, forceReadableName: false, Node.InternalMode.Disabled);
		hBoxContainer.AddChild(Btn("Export CSV", Export), forceReadableName: false, Node.InternalMode.Disabled);
		hBoxContainer.AddChild(Btn("Close  (Esc)", Close), forceReadableName: false, Node.InternalMode.Disabled);
		vBoxContainer.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		HFlowContainer hFlowContainer = new HFlowContainer();
		hFlowContainer.AddThemeConstantOverride("h_separation", 14);
		_char = Opt(hFlowContainer, "Character", new string[1] { "All" }.Concat((from x in _all.Select((RunRec r) => r.Character).Distinct()
			orderby x
			select x).Select(RunHistoryStore.Pretty)));
		_asc = Opt(hFlowContainer, "Ascension", new string[1] { "All" }.Concat(from x in _all.Select((RunRec r) => r.Ascension).Distinct()
			orderby x descending
			select x into a
			select "A" + a));
		_mode = Opt(hFlowContainer, "Mode", new string[1] { "All" }.Concat(from x in _all.Select((RunRec r) => r.Mode).Distinct()
			orderby x
			select x));
		_build = Opt(hFlowContainer, "Version", new string[1] { "All" }.Concat(from x in (from r in _all
				select r.Build into b
				where b != ""
				select b).Distinct()
			orderby x descending
			select x));
		_result = Opt(hFlowContainer, "Result", new string[3] { "All", "Wins", "Losses" });
		_players = Opt(hFlowContainer, "Players", new string[3] { "All", "Solo", "Co-op" });
		_abandoned = Check(hFlowContainer, "Include abandoned", on: false);
		_rewound = Check(hFlowContainer, "Include rewound", on: false);
		vBoxContainer.AddChild(hFlowContainer, forceReadableName: false, Node.InternalMode.Disabled);
		_summary = Text("", 20, Colors.White);
		_summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vBoxContainer.AddChild(_summary, forceReadableName: false, Node.InternalMode.Disabled);
		TabContainer tabContainer = new TabContainer
		{
			SizeFlagsVertical = Control.SizeFlags.ExpandFill
		};
		tabContainer.AddThemeFontSizeOverride("font_size", 18);
		vBoxContainer.AddChild(tabContainer, forceReadableName: false, Node.InternalMode.Disabled);
		_overview = Table(tabContainer, "By character", "Character", "Runs", "Wins", "Win %", "Highest win", "Avg floor", "Avg time");
		_runs = Table(tabContainer, "Runs", "Date", "Character", "Asc", "Mode", "Players", "Result", "Floor", "Killed by", "Time", "Rewound");
		_cards = Table(tabContainer, "Cards", "Card", "Offered", "Picked", "Pick %", "Runs ending with it", "Your win % with it", "A10 players: vs avg card");
		_relics = Table(tabContainer, "Relics", "Relic", "Runs", "Wins", "Your win %");
		_fights = Table(tabContainer, "Encounters", "Encounter", "Type", "Fights", "Avg damage", "Max damage", "Deaths");
		if (_all.Count == 0)
		{
			_summary.Text = Loc.T("No finished runs found in this profile's history yet.");
		}
		Refresh();
		_tree = host.GetTree();
		_tree.ProcessFrame += Poll;
	}

	private void Refresh()
	{
		string ch = Sel(_char);
		string asc = Sel(_asc);
		string mode = Sel(_mode);
		string build = Sel(_build);
		string res = Sel(_result);
		string pl = Sel(_players);
		_shown = (from r in _all
			where (ch == "All" || RunHistoryStore.Pretty(r.Character) == ch) && (asc == "All" || "A" + r.Ascension == asc) && (mode == "All" || r.Mode == mode) && (build == "All" || r.Build == build) && (res == "All" || res == "Wins" == r.Win) && (pl == "All" || pl == "Solo" == (r.Players == 1)) && (_abandoned.ButtonPressed || !r.Abandoned) && (_rewound.ButtonPressed || !r.Rewound)
			orderby r.StartTime descending
			select r).ToList();
		int count = _shown.Count;
		int num = _shown.Count((RunRec r) => r.Win);
		Label summary = _summary;
		object text;
		if (count == 0)
		{
			text = ((_all.Count == 0) ? _summary.Text : Loc.T("No runs match these filters."));
		}
		else
		{
			string text2 = Loc.F("{0} runs · {1} wins · {2} win rate · average floor {3:0.0} · total time {4}", count, num, Pct(num, count), _shown.Average((RunRec r) => r.Floors), Time(((IEnumerable<RunRec>)_shown).Sum((Func<RunRec, long>)((RunRec r) => r.RunSeconds))));
			int num2 = _all.Count((RunRec r) => r.Rewound);
			text = text2 + ((num2 > 0 && !_rewound.ButtonPressed) ? Loc.F(" · {0} rewound run(s) hidden", num2) : "");
		}
		summary.Text = (string)text;
		_rows[_overview] = (from r in _shown
			group r by r.Character).Select(delegate(IGrouping<string, RunRec> g)
		{
			object[] obj = new object[7]
			{
				RunHistoryStore.Pretty(g.Key),
				g.Count(),
				g.Count((RunRec r) => r.Win),
				Rt(g.Count((RunRec r) => r.Win), g.Count()),
				null,
				null,
				null
			};
			int num5 = (from r in g
				where r.Win
				select r.Ascension).DefaultIfEmpty(-1).Max();
			obj[4] = ((num5 >= 0) ? ("A" + num5) : "-");
			obj[5] = Math.Round(g.Average((RunRec r) => r.Floors), 1);
			obj[6] = new Dur(((IEnumerable<RunRec>)g).Average((Func<RunRec, double>)((RunRec r) => r.RunSeconds)));
			return obj;
		}).ToList();
		_rows[_runs] = _shown.Select((RunRec r) => new object[10]
		{
			r.Date,
			RunHistoryStore.Pretty(r.Character),
			r.Ascension,
			Loc.T(r.Mode),
			r.Players,
			Loc.T(r.Win ? "Win" : (r.Abandoned ? "Abandoned" : "Loss")),
			r.Floors,
			r.KilledBy,
			new Dur(r.RunSeconds),
			r.Rewound ? Loc.T("yes") : ""
		}).ToList();
		List<object[]> list = new List<object[]>();
		foreach (var g2 in from x in _shown.SelectMany((RunRec r) => r.Offers.Select(((string Card, bool Picked) o) => (r: r, o: o)))
			group x by x.o.Card)
		{
			if (!IsBasic(g2.Key))
			{
				int num3 = g2.Count();
				int num4 = g2.Count(((RunRec r, (string Card, bool Picked) o) x) => x.o.Picked);
				List<RunRec> list2 = _shown.Where((RunRec r) => r.Deck.Contains(g2.Key)).ToList();
				list.Add(new object[7]
				{
					RunHistoryStore.Pretty(g2.Key),
					num3,
					num4,
					Rt(num4, num3),
					list2.Count,
					(list2.Count > 0) ? Rt(list2.Count((RunRec r) => r.Win), list2.Count) : new Ratio(0, 0),
					A10VsTypical(g2.Key, g2.First().Item1)
				});
			}
		}
		_rows[_cards] = list;
		_rows[_relics] = (from t in _shown.SelectMany((RunRec r) => from x in r.Relics.Distinct()
				select (r: r, x: x))
			group t by t.x into g
			select new object[4]
			{
				RunHistoryStore.Pretty(g.Key),
				g.Count(),
				g.Count(((RunRec r, string x) t) => t.r.Win),
				Rt(g.Count(((RunRec r, string x) t) => t.r.Win), g.Count())
			}).ToList();
		_rows[_fights] = (from t in _shown.SelectMany((RunRec r) => r.Fights.Select(((string Encounter, string Type, int Damage) f) => (r: r, f: f)))
			group t by t.f.Encounter into g
			select new object[6]
			{
				RunHistoryStore.Pretty(g.Key),
				Loc.T(Cap(g.First().f.Type)),
				g.Count(),
				Math.Round(g.Average(((RunRec r, (string Encounter, string Type, int Damage) f) t) => t.f.Damage), 1),
				g.Max(((RunRec r, (string Encounter, string Type, int Damage) f) t) => t.f.Damage),
				g.Count(((RunRec r, (string Encounter, string Type, int Damage) f) t) => !t.r.Win && !t.r.Abandoned && RunHistoryStore.Pretty(g.Key) == t.r.KilledBy)
			}).ToList();
		Tree[] array = new Tree[5] { _overview, _runs, _cards, _relics, _fights };
		foreach (Tree t2 in array)
		{
			Fill(t2);
		}
	}

	private static bool IsBasic(string id)
	{
		if (!id.StartsWith("CARD.STRIKE_"))
		{
			return id.StartsWith("CARD.DEFEND_");
		}
		return true;
	}

	private static object A10VsTypical(string card, RunRec r)
	{
		try
		{
			CharacterData characterData = ModelStore.Get(ModelStore.PickVersion(r.Build), r.Character);
			if (characterData == null || !characterData.Models.TryGetValue(card, out CardModelData value))
			{
				return "";
			}
			double num = ((IEnumerable<CardModelData>)characterData.Models.Values).Sum((Func<CardModelData, double>)((CardModelData x) => x.Offers));
			double num2 = ((num > 0.0) ? (characterData.Models.Values.Sum((CardModelData x) => (double)x.Offers * x.Value) / num) : 0.0);
			return new Signed(value.Value - num2);
		}
		catch
		{
			return "";
		}
	}

	private Tree Table(TabContainer tabs, string title, params string[] cols)
	{
		Tree t = new Tree
		{
			Name = Loc.T(title),
			Columns = cols.Length,
			ColumnTitlesVisible = true,
			HideRoot = true,
			SelectMode = Tree.SelectModeEnum.Row
		};
		t.AddThemeFontSizeOverride("font_size", 18);
		t.AddThemeFontSizeOverride("title_button_font_size", 18);
		for (int i = 0; i < cols.Length; i++)
		{
			t.SetColumnTitle(i, Loc.T(cols[i]));
			t.SetColumnExpand(i, expand: true);
			t.SetColumnExpandRatio(i, (i != 0) ? 1 : 3);
			t.SetColumnClipContent(i, enable: true);
		}
		_sort[t] = ((!(title == "Runs")) ? 1 : 0, true);
		t.ColumnTitleClicked += delegate(long column, long _)
		{
			var (num, flag) = _sort[t];
			_sort[t] = ((int)column, num != column || !flag);
			Fill(t);
		};
		tabs.AddChild(t, forceReadableName: false, Node.InternalMode.Disabled);
		return t;
	}

	private void Fill(Tree t)
	{
		t.Clear();
		TreeItem parent = t.CreateItem();
		if (!_rows.TryGetValue(t, out List<object[]> value))
		{
			return;
		}
		(int, bool) tuple = _sort[t];
		var (c, _) = tuple;
		foreach (object[] item in tuple.Item2 ? value.OrderByDescending((object[] r) => SortKey(r[c])) : value.OrderBy((object[] r) => SortKey(r[c])))
		{
			TreeItem treeItem = t.CreateItem(parent);
			for (int i = 0; i < item.Length; i++)
			{
				treeItem.SetText(i, Show(item[i]));
				if (item[i] is Signed signed)
				{
					treeItem.SetCustomColor(i, Badges.Tone(signed.V));
				}
				if (item[i] is string text && text == Loc.T("Win"))
				{
					treeItem.SetCustomColor(i, Badges.Good);
				}
			}
		}
	}

	private static IComparable SortKey(object o)
	{
		if (!(o is Ratio ratio))
		{
			if (!(o is Signed signed))
			{
				if (!(o is Dur dur))
				{
					if (!(o is DateTime dateTime))
					{
						if (!(o is int num))
						{
							if (!(o is long num2))
							{
								if (o is double num3)
								{
									return num3;
								}
								return o?.ToString() ?? "";
							}
							return (double)num2;
						}
						return (double)num;
					}
					return dateTime;
				}
				return dur.Seconds;
			}
			return signed.V;
		}
		return (ratio.N == 0) ? (-1.0) : ratio.Value;
	}

	private static string Show(object o)
	{
		if (!(o is Ratio ratio))
		{
			if (!(o is Signed signed))
			{
				if (!(o is Dur dur))
				{
					if (!(o is DateTime dateTime))
					{
						if (o is double num)
						{
							return num.ToString("0.#", CultureInfo.InvariantCulture);
						}
						return o?.ToString() ?? "";
					}
					return dateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
				}
				return Time((long)dur.Seconds);
			}
			return Badges.Pct(signed.V);
		}
		return (ratio.N == 0) ? "-" : $"{ratio.Value * 100.0:0}%";
	}

	private static Ratio Rt(int k, int n)
	{
		return new Ratio(k, n);
	}

	private static string Pct(int k, int n)
	{
		if (n != 0)
		{
			return $"{100.0 * (double)k / (double)n:0}%";
		}
		return "-";
	}

	private static string Cap(string s)
	{
		if (s.Length != 0)
		{
			char reference = char.ToUpperInvariant(s[0]);
			return string.Concat(new ReadOnlySpan<char>(ref reference), s.Substring(1, s.Length - 1));
		}
		return s;
	}

	private static string Time(long sec)
	{
		if (sec >= 3600)
		{
			return $"{sec / 3600}h {sec % 3600 / 60:00}m";
		}
		return $"{sec / 60}m {sec % 60:00}s";
	}

	private void Export()
	{
		try
		{
			string text = Path.Combine(OS.GetUserDataDir(), "SpireWise", "exports", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
			Directory.CreateDirectory(text);
			Dictionary<Tree, string> obj = new Dictionary<Tree, string>
			{
				[_runs] = "runs.csv",
				[_cards] = "cards.csv",
				[_relics] = "relics.csv",
				[_fights] = "encounters.csv"
			};
			Tree key = _overview;
			obj[key] = "by_character.csv";
			foreach (KeyValuePair<Tree, string> item in obj)
			{
				item.Deconstruct(out key, out var value);
				Tree t = key;
				string path = value;
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.AppendLine(string.Join(",", from i in Enumerable.Range(0, t.Columns)
					select Csv(t.GetColumnTitle(i))));
				foreach (object[] item2 in _rows[t])
				{
					stringBuilder.AppendLine(string.Join(",", item2.Select((object v) => Csv(CsvValue(v)))));
				}
				File.WriteAllText(Path.Combine(text, path), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			}
			Plugin.Log($"run stats: exported {_shown.Count} runs to {text}");
			// The game's mod rules (v0.115) forbid launching programs, so show the folder instead of opening it.
			_summary.Text = Loc.T("Exported CSV files to: ") + text;
		}
		catch (Exception ex)
		{
			Plugin.LogError("run stats export failed: " + ex.Message);
			_summary.Text = Loc.T("Export failed: ") + ex.Message;
		}
	}

	private static string CsvValue(object o)
	{
		if (!(o is Ratio ratio))
		{
			if (!(o is Signed { V: var v }))
			{
				if (!(o is Dur dur))
				{
					if (!(o is DateTime dateTime))
					{
						if (o is double num)
						{
							return num.ToString(CultureInfo.InvariantCulture);
						}
						return o?.ToString() ?? "";
					}
					return dateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
				}
				return ((long)dur.Seconds).ToString(CultureInfo.InvariantCulture);
			}
			return v.ToString("0.####", CultureInfo.InvariantCulture);
		}
		return (ratio.N == 0) ? "" : ratio.Value.ToString("0.###", CultureInfo.InvariantCulture);
	}

	private static string Csv(string s)
	{
		if (s.IndexOfAny(new char[3] { ',', '"', '\n' }) < 0)
		{
			return s;
		}
		return "\"" + s.Replace("\"", "\"\"") + "\"";
	}

	private void Poll()
	{
		if (!GodotObject.IsInstanceValid(_layer))
		{
			Stop();
			return;
		}
		bool flag = Input.IsKeyPressed(Key.Escape);
		if (flag && !_escWasDown)
		{
			Close();
		}
		_escWasDown = flag;
	}

	private void Close()
	{
		Stop();
		if (GodotObject.IsInstanceValid(_layer))
		{
			_layer.QueueFree();
		}
	}

	private void Stop()
	{
		if (_tree != null)
		{
			_tree.ProcessFrame -= Poll;
		}
		_tree = null;
	}

	internal static T FullRect<T>(T c) where T : Control
	{
		c.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		return c;
	}

	internal static StyleBoxFlat Box(Color bg, Color border)
	{
		StyleBoxFlat styleBoxFlat = new StyleBoxFlat();
		styleBoxFlat.BgColor = bg;
		styleBoxFlat.BorderColor = border;
		styleBoxFlat.ContentMarginLeft = 22f;
		styleBoxFlat.ContentMarginRight = 22f;
		styleBoxFlat.ContentMarginTop = 16f;
		styleBoxFlat.ContentMarginBottom = 16f;
		styleBoxFlat.SetBorderWidthAll(2);
		styleBoxFlat.SetCornerRadiusAll(12);
		return styleBoxFlat;
	}

	internal static Label Text(string s, int size, Color color)
	{
		Label label = new Label();
		label.Text = Loc.T(s);
		label.AddThemeFontSizeOverride("font_size", size);
		Loc.Font(label);
		label.AddThemeColorOverride("font_color", color);
		return label;
	}

	internal static Button Btn(string s, Action onPress)
	{
		Button button = new Button();
		button.Text = Loc.T(s);
		button.FocusMode = Control.FocusModeEnum.None;
		button.AddThemeFontSizeOverride("font_size", 18);
		Loc.Font(button);
		button.Pressed += onPress;
		return button;
	}

	private OptionButton Opt(Container parent, string label, IEnumerable<string> items)
	{
		HBoxContainer hBoxContainer = new HBoxContainer();
		hBoxContainer.AddChild(Text(label, 18, Badges.Muted), forceReadableName: false, Node.InternalMode.Disabled);
		OptionButton optionButton = new OptionButton
		{
			FocusMode = Control.FocusModeEnum.None
		};
		optionButton.AddThemeFontSizeOverride("font_size", 18);
		foreach (string item in items)
		{
			optionButton.AddItem(Loc.T(item));
			optionButton.SetItemMetadata(optionButton.ItemCount - 1, item);
		}
		optionButton.Selected = 0;
		optionButton.ItemSelected += delegate
		{
			Refresh();
		};
		hBoxContainer.AddChild(optionButton, forceReadableName: false, Node.InternalMode.Disabled);
		parent.AddChild(hBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		return optionButton;
	}

	private CheckBox Check(Container parent, string label, bool on)
	{
		CheckBox checkBox = new CheckBox
		{
			Text = Loc.T(label),
			ButtonPressed = on,
			FocusMode = Control.FocusModeEnum.None
		};
		checkBox.AddThemeFontSizeOverride("font_size", 18);
		checkBox.Toggled += delegate
		{
			Refresh();
		};
		parent.AddChild(checkBox, forceReadableName: false, Node.InternalMode.Disabled);
		return checkBox;
	}

	private static string Sel(OptionButton o)
	{
		if (o.Selected >= 0)
		{
			return o.GetItemMetadata(o.Selected).AsString();
		}
		return "All";
	}
}
