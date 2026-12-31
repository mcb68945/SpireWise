using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Events.Custom.CrystalSphereEvent;
using Spirewise.Crystal;

namespace Spirewise;

public static class CrystalHelper
{
	private sealed class View
	{
		public Node Screen;

		public CrystalSphereMinigame Game;

		public Control Root;

		public ColorRect[] Tint = new ColorRect[121];

		public Label[] Pct = new Label[121];

		public Control Outlines;

		public Panel Best;

		public Label Status;

		public Button GoalButton;

		public string Signature = "";

		public int Generation;

		public bool Busy;
	}

	private sealed class Result
	{
		public CsAnalysis A;

		public CsMove Best;

		public List<(CsType type, UInt128 mask, double p)> Footprints = new List<(CsType, UInt128, double)>();

		public bool Inconsistent;
	}

	private const float Cell = 57f;

	private const int N = 11;

	private static readonly Color Good = new Color(0.35f, 0.95f, 0.45f);

	private static readonly Color Bad = new Color(1f, 0.3f, 0.25f);

	private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);

	private static readonly Color OutlineColor = new Color(0.45f, 0.85f, 1f);

	private static View? _view;

	private static bool _hooked;

	public static void ReadyPostfix(object __instance)
	{
		try
		{
			if (!Settings.ShowCrystal)
			{
				return;
			}
			Control screen = (Control)__instance;
			CrystalSphereMinigame crystalSphereMinigame = AccessTools.Field(__instance.GetType(), "_entity")?.GetValue(__instance) as CrystalSphereMinigame;
			Control control = AccessTools.Field(__instance.GetType(), "_cellContainer")?.GetValue(__instance) as Control;
			if (crystalSphereMinigame == null || control == null)
			{
				Plugin.LogError("crystal sphere: screen fields not found");
				return;
			}
			_view = Build(screen, crystalSphereMinigame, control);
			if (!_hooked && Engine.GetMainLoop() is SceneTree sceneTree)
			{
				sceneTree.ProcessFrame += OnFrame;
				_hooked = true;
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("crystal sphere helper failed: " + ex.Message);
		}
	}

	private static View Build(Control screen, CrystalSphereMinigame game, Control cells)
	{
		View v = new View
		{
			Screen = screen,
			Game = game
		};
		Control control = new Control
		{
			Name = "SpireWiseCrystal",
			MouseFilter = Control.MouseFilterEnum.Ignore,
			ZIndex = 50,
			Position = Vector2.One * -627f * 0.5f,
			Size = new Vector2(627f, 627f)
		};
		cells.AddChild(control, forceReadableName: false, Node.InternalMode.Disabled);
		v.Root = control;
		for (int i = 0; i < 11; i++)
		{
			for (int j = 0; j < 11; j++)
			{
				int num = CsRules.Index(i, j);
				ColorRect colorRect = new ColorRect
				{
					MouseFilter = Control.MouseFilterEnum.Ignore,
					Position = new Vector2(i, j) * 57f + Vector2.One * 3f,
					Size = Vector2.One * 51f,
					Color = Colors.Transparent
				};
				control.AddChild(colorRect, forceReadableName: false, Node.InternalMode.Disabled);
				v.Tint[num] = colorRect;
				Label label = new Label
				{
					MouseFilter = Control.MouseFilterEnum.Ignore,
					Position = new Vector2(i, j) * 57f,
					Size = Vector2.One * 57f,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				};
				label.AddThemeFontSizeOverride("font_size", 15);
				label.AddThemeConstantOverride("outline_size", 5);
				label.AddThemeColorOverride("font_outline_color", Colors.Black);
				control.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
				v.Pct[num] = label;
			}
		}
		v.Outlines = new Control
		{
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		control.AddChild(v.Outlines, forceReadableName: false, Node.InternalMode.Disabled);
		v.Best = new Panel
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Visible = false
		};
		v.Best.AddThemeStyleboxOverride("panel", Box(Gold, 5, 0.12f));
		control.AddChild(v.Best, forceReadableName: false, Node.InternalMode.Disabled);
		VBoxContainer vBoxContainer = new VBoxContainer
		{
			Position = new Vector2(645f, 0f),
			CustomMinimumSize = new Vector2(250f, 0f)
		};
		vBoxContainer.AddThemeConstantOverride("separation", 8);
		control.AddChild(vBoxContainer, forceReadableName: false, Node.InternalMode.Disabled);
		Label label2 = new Label
		{
			Text = "SpireWise",
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		Style(label2, 22, Gold);
		vBoxContainer.AddChild(label2, forceReadableName: false, Node.InternalMode.Disabled);
		v.GoalButton = new Button
		{
			FocusMode = Control.FocusModeEnum.None,
			CustomMinimumSize = new Vector2(230f, 40f)
		};
		v.GoalButton.AddThemeFontSizeOverride("font_size", 18);
		Loc.Font(v.GoalButton);
		v.GoalButton.Pressed += delegate
		{
			Settings.Current.CrystalGoal = (Settings.Current.CrystalGoal + 1) % Enum.GetValues<CsValues.Goal>().Length;
			Settings.Save();
			v.Signature = "";
		};
		vBoxContainer.AddChild(v.GoalButton, forceReadableName: false, Node.InternalMode.Disabled);
		v.Status = new Label
		{
			MouseFilter = Control.MouseFilterEnum.Ignore,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			CustomMinimumSize = new Vector2(250f, 0f)
		};
		Style(v.Status, 17, Colors.White);
		vBoxContainer.AddChild(v.Status, forceReadableName: false, Node.InternalMode.Disabled);
		UpdateGoalText(v);
		return v;
	}

	private static void OnFrame()
	{
		View v = _view;
		if (v == null)
		{
			return;
		}
		try
		{
			if (!GodotObject.IsInstanceValid(v.Root) || !v.Root.IsInsideTree())
			{
				_view = null;
				return;
			}
			v.Root.Visible = Settings.ShowCrystal && v.Game.DivinationCount > 0;
			if (!v.Root.Visible || v.Busy)
			{
				return;
			}
			CsObservation obs = Observe(v.Game);
			int left = v.Game.DivinationCount;
			CsValues.Goal goal = (CsValues.Goal)Settings.Current.CrystalGoal;
			string text = $"{obs.Revealed}|{string.Join(",", obs.Seen)}|{left}|{goal}";
			if (text == v.Signature)
			{
				return;
			}
			v.Signature = text;
			v.Busy = true;
			int gen = ++v.Generation;
			UpdateGoalText(v);
			v.Status.Text = Loc.T("Thinking…");
			Task.Run(delegate
			{
				Result r = null;
				try
				{
					r = Compute(obs, left, goal);
				}
				catch (Exception ex2)
				{
					Plugin.LogError("crystal sphere solve failed: " + ex2.Message);
				}
				Callable.From(delegate
				{
					v.Busy = false;
					if (r != null && gen == v.Generation && GodotObject.IsInstanceValid(v.Root))
					{
						Apply(v, obs, r);
					}
				}).CallDeferred();
			});
		}
		catch (Exception ex)
		{
			Plugin.LogError("crystal sphere frame: " + ex.Message);
			_view = null;
		}
	}

	private static CsObservation Observe(CrystalSphereMinigame game)
	{
		CsObservation csObservation = new CsObservation();
		for (int i = 0; i < 11; i++)
		{
			for (int j = 0; j < 11; j++)
			{
				CrystalSphereCell crystalSphereCell = game.cells[i, j];
				if (crystalSphereCell.IsHidden)
				{
					continue;
				}
				csObservation.Revealed |= CsRules.Bit(i, j);
				if (crystalSphereCell.Item != null)
				{
					CsType? csType = TypeOf(crystalSphereCell.Item);
					if (csType.HasValue)
					{
						CsType valueOrDefault = csType.GetValueOrDefault();
						csObservation.Seen[(int)valueOrDefault] |= CsRules.Bit(i, j);
					}
				}
			}
		}
		return csObservation;
	}

	private static CsType? TypeOf(CrystalSphereItem item)
	{
		CrystalSphereItem item2 = item;
		switch (item2.GetType().Name)
		{
		case "CrystalSphereRelic":
			return CsType.Relic;
		case "CrystalSphereCurse":
			return CsType.Curse;
		case "CrystalSphereGold":
		{
			object obj = F("_isBig");
			return (obj is bool && (bool)obj) ? CsType.GoldBig : CsType.GoldSmall;
		}
		case "CrystalSpherePotion":
			return (!(F("_rarity")?.ToString() == "Rare")) ? CsType.PotionCommon : CsType.PotionRare;
		case "CrystalSphereCardReward":
		{
			string text = F("_rarity")?.ToString();
			return (text == "Rare") ? CsType.CardRare : ((!(text == "Uncommon")) ? CsType.CardCommon : CsType.CardUncommon);
		}
		default:
			return null;
		}
		object? F(string f)
		{
			return AccessTools.Field(item2.GetType(), f)?.GetValue(item2);
		}
	}

	private static Result Compute(CsObservation obs, int left, CsValues.Goal goal)
	{
		double[] values = CsValues.For(goal);
		Random rng = new Random();
		List<CsParticle> list = CsSolver.SamplePosterior(obs, 600, rng, 2);
		Result result = new Result();
		if (list.Count == 0)
		{
			result.Inconsistent = true;
			return result;
		}
		result.A = CsAnalysis.From(obs, list, values);
		List<CsMove> list2 = ((left <= 3) ? CsAdvisor.RankLookahead(obs, list, left, values) : CsAdvisor.Rank(obs, list, left, values));
		if (list2.Count > 0)
		{
			result.Best = list2[0];
		}
		double num = 0.0;
		foreach (CsParticle item2 in list)
		{
			num += item2.Weight;
		}
		Dictionary<(CsType, UInt128), double> dictionary = new Dictionary<(CsType, UInt128), double>();
		foreach (CsParticle item3 in list)
		{
			for (int i = 0; i < item3.Pos.Length; i++)
			{
				UInt128 item = CsSolver.Foot[i][item3.Pos[i]].Mask;
				if (!((item & obs.Revealed) == UInt128.Zero) && !((item & ~obs.Revealed) == UInt128.Zero))
				{
					(CsType, UInt128) key = (CsRules.Items[i].Type, item);
					dictionary[key] = dictionary.GetValueOrDefault(key) + item3.Weight / num;
				}
			}
		}
		foreach (KeyValuePair<(CsType, UInt128), double> item4 in from kv in dictionary
			where kv.Value >= 0.15
			orderby kv.Value descending
			select kv)
		{
			result.Footprints.Add((item4.Key.Item1, item4.Key.Item2, item4.Value));
		}
		return result;
	}

	private static void Apply(View v, CsObservation obs, Result r)
	{
		foreach (Node child in v.Outlines.GetChildren())
		{
			child.QueueFree();
		}
		if (r.Inconsistent)
		{
			v.Status.Text = Loc.T("Can't read this board.");
			v.Best.Visible = false;
			return;
		}
		CsAnalysis a = r.A;
		for (int i = 0; i < 11; i++)
		{
			for (int j = 0; j < 11; j++)
			{
				int num = CsRules.Index(i, j);
				bool num2 = !CsRules.Has(obs.Revealed, i, j);
				double num3 = a.PGood[num];
				double num4 = a.PCurse[num];
				if (!num2)
				{
					v.Tint[num].Color = Colors.Transparent;
					v.Pct[num].Text = "";
					continue;
				}
				Color c = ((num4 > 0.3 && num4 > num3 * 0.6) ? Bad : Good);
				float a2 = (float)Math.Clamp(Math.Max(num3, num4) * 0.55, 0.04, 0.55);
				v.Tint[num].Color = new Color(c, a2);
				v.Pct[num].Text = $"{num3 * 100.0:F0}";
				v.Pct[num].AddThemeColorOverride("font_color", (num4 > 0.3) ? Bad.Lightened(0.3f) : Colors.White);
			}
		}
		foreach (var footprint in r.Footprints)
		{
			CsType item = footprint.type;
			UInt128 item2 = footprint.mask;
			double item3 = footprint.p;
			(int, int, int, int) tuple = Bounds(item2);
			int item4 = tuple.Item1;
			int item5 = tuple.Item2;
			int item6 = tuple.Item3;
			int item7 = tuple.Item4;
			bool flag = item3 >= 0.97;
			Color c2 = ((item == CsType.Curse) ? Bad : OutlineColor);
			Panel panel = new Panel
			{
				MouseFilter = Control.MouseFilterEnum.Ignore,
				Position = new Vector2(item4, item5) * 57f,
				Size = new Vector2(item6 - item4 + 1, item7 - item5 + 1) * 57f
			};
			panel.AddThemeStyleboxOverride("panel", Box(new Color(c2, flag ? 1f : ((float)(0.25 + 0.6 * item3))), flag ? 4 : 2, 0f));
			v.Outlines.AddChild(panel, forceReadableName: false, Node.InternalMode.Disabled);
			if (flag)
			{
				UInt128 uInt = item2 & ~obs.Revealed;
				while (uInt != UInt128.Zero)
				{
					int num5 = (int)UInt128.TrailingZeroCount(uInt);
					uInt &= uInt - UInt128.One;
					ColorRect node = new ColorRect
					{
						MouseFilter = Control.MouseFilterEnum.Ignore,
						Color = new Color(c2, 0.9f),
						Position = new Vector2(num5 / 11, num5 % 11) * 57f + Vector2.One * 21.5f,
						Size = Vector2.One * 14f
					};
					v.Outlines.AddChild(node, forceReadableName: false, Node.InternalMode.Disabled);
				}
			}
		}
		CsMove best = r.Best;
		if (best.Big)
		{
			int num6 = Math.Max(0, best.X - 1);
			int num7 = Math.Max(0, best.Y - 1);
			int num8 = Math.Min(10, best.X + 1);
			int num9 = Math.Min(10, best.Y + 1);
			v.Best.Position = new Vector2(num6, num7) * 57f;
			v.Best.Size = new Vector2(num8 - num6 + 1, num9 - num7 + 1) * 57f;
		}
		else
		{
			v.Best.Position = new Vector2(best.X, best.Y) * 57f;
			v.Best.Size = Vector2.One * 57f;
		}
		v.Best.Visible = true;
		string text = (best.Big ? Loc.T("big tool (3×3)") : Loc.T("small tool (1 cell)"));
		bool flag2 = v.Game.CrystalSphereTool == CrystalSphereMinigame.CrystalSphereToolType.Big;
		List<string> list = new List<string>();
		list.Add(Loc.F("Best next: {0}, gold box", text));
		List<string> list2 = list;
		if (flag2 != best.Big)
		{
			list2.Add(Loc.T("Switch tools first!"));
		}
		list2.Add(Loc.F("Curse risk in box: {0}", $"{CurseRisk(a, obs, best) * 100.0:F0}%"));
		list2.Add(Loc.T("Numbers: % chance a hidden cell holds a good item. Blue outlines: items you've partly uncovered; dots mark cells still needed."));
		v.Status.Text = string.Join("\n", list2);
	}

	private static double CurseRisk(CsAnalysis a, CsObservation obs, CsMove m)
	{
		double num = 0.0;
		UInt128 uInt = (m.Big ? CsRules.BigArea(m.X, m.Y) : CsRules.Bit(m.X, m.Y)) & ~obs.Revealed & CsAdvisor.AllCells;
		while (uInt != UInt128.Zero)
		{
			int num2 = (int)UInt128.TrailingZeroCount(uInt);
			uInt &= uInt - UInt128.One;
			num = Math.Max(num, a.PCurse[num2]);
		}
		return num;
	}

	private static (int, int, int, int) Bounds(UInt128 mask)
	{
		int num = 11;
		int num2 = 11;
		int num3 = -1;
		int num4 = -1;
		while (mask != UInt128.Zero)
		{
			int num5 = (int)UInt128.TrailingZeroCount(mask);
			mask &= mask - UInt128.One;
			int val = num5 / 11;
			int val2 = num5 % 11;
			num = Math.Min(num, val);
			num2 = Math.Min(num2, val2);
			num3 = Math.Max(num3, val);
			num4 = Math.Max(num4, val2);
		}
		return (num, num2, num3, num4);
	}

	private static void UpdateGoalText(View v)
	{
		string text = (CsValues.Goal)Settings.Current.CrystalGoal switch
		{
			CsValues.Goal.Relic => Loc.T("Relic"), 
			CsValues.Goal.RareCard => Loc.T("Rare card"), 
			_ => Loc.T("Balanced"), 
		};
		v.GoalButton.Text = Loc.F("Go for: {0}", text);
	}

	private static StyleBoxFlat Box(Color border, int width, float fill)
	{
		return new StyleBoxFlat
		{
			BgColor = new Color(border, fill),
			BorderColor = border,
			BorderWidthLeft = width,
			BorderWidthRight = width,
			BorderWidthTop = width,
			BorderWidthBottom = width
		};
	}

	private static void Style(Label l, int size, Color c)
	{
		l.AddThemeFontSizeOverride("font_size", size);
		l.AddThemeColorOverride("font_color", c);
		l.AddThemeConstantOverride("outline_size", 6);
		l.AddThemeColorOverride("font_outline_color", Colors.Black);
		Loc.Font(l);
	}
}
