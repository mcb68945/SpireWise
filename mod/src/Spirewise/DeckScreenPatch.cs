using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace Spirewise;

public static class DeckScreenPatch
{
	private sealed class Tracker
	{
		private readonly Control _screen;

		private readonly bool _removal;

		private readonly bool _transform;

		private string? _charKey;

		private readonly Dictionary<string, double?> _scores = new Dictionary<string, double?>();

		private readonly HashSet<string> _blocked = new HashSet<string>();

		private readonly Dictionary<string, double> _upgradeValue = new Dictionary<string, double>();

		private NGridCardHolder? _highlight;

		private double _best = double.NaN;

		private SceneTree? _tree;

		private int _errors;

		private string Verb
		{
			get
			{
				if (!_removal)
				{
					if (!_transform)
					{
						return "upgrade";
					}
					return "transform";
				}
				return "remove";
			}
		}

		public Tracker(Control screen, bool removal, bool transform)
		{
			_screen = screen;
			_removal = removal;
			_transform = transform;
		}

		public void Begin()
		{
			RunContext ctx = RunContext.Current(allowBlitz: true);
			if (ctx == null)
			{
				return;
			}
			_charKey = ctx.CharKey;
			if (_transform)
			{
				ExtraData extraData = ExtraStore.Get(ctx.DataVersion, ctx.CharKey);
				if (extraData == null)
				{
					return;
				}
				foreach (string item in ctx.DeckSet)
				{
					_scores[item] = ExtraStore.Transform(extraData.Transform.GetValueOrDefault(item), ctx.DeckIds.Count, ctx.Floor);
				}
				DecisionData decisionData = DecisionStore.Get(ctx.DataVersion, ctx.CharKey);
				if (decisionData != null)
				{
					foreach (string item2 in ctx.DeckSet)
					{
						double? num = DecisionStore.Evaluate(decisionData.Upgrade.GetValueOrDefault(item2), ctx.Context, ctx.DeckIds.Count, ctx.Floor, removal: false);
						if (num.HasValue)
						{
							double valueOrDefault = num.GetValueOrDefault();
							_upgradeValue[item2] = valueOrDefault;
						}
					}
				}
			}
			else
			{
				DecisionData decisionData2 = DecisionStore.Get(ctx.DataVersion, ctx.CharKey);
				if (decisionData2 == null)
				{
					Plugin.Log($"no remove/upgrade data for {ctx.CharKey} ({ctx.DataVersion})");
					return;
				}
				Dictionary<string, DecisionModel> dictionary = (_removal ? decisionData2.Removal : decisionData2.Upgrade);
				foreach (string item3 in ctx.DeckSet)
				{
					_scores[item3] = DecisionStore.Evaluate(dictionary.GetValueOrDefault(item3), ctx.Context, ctx.DeckIds.Count, ctx.Floor, _removal);
				}
				if (_removal)
				{
					foreach (string item4 in ctx.DeckSet)
					{
						double? num = DecisionStore.Evaluate(decisionData2.Upgrade.GetValueOrDefault(item4), ctx.Context, ctx.DeckIds.Count, ctx.Floor, removal: false);
						if (num.HasValue)
						{
							double valueOrDefault2 = num.GetValueOrDefault();
							_upgradeValue[item4] = valueOrDefault2;
						}
					}
				}
				if (!_removal)
				{
					foreach (string item5 in ctx.DeckSet.Where((string id) => DrawBlock.Blocked(ctx, id)).ToList())
					{
						_scores[item5] = null;
						_blocked.Add(item5);
					}
				}
			}
			List<double> list = (from v in _scores.Values
				where v.HasValue
				select v.Value).ToList();
			_best = ((list.Count > 0) ? list.Max() : double.NaN);
			Plugin.Log($"{Verb} screen: {ctx.CharKey} floor {ctx.Floor}, " + string.Join(", ", from kv in (from kv in _scores
					where kv.Value.HasValue
					orderby kv.Value descending
					select kv).Take(4)
				select $"{kv.Key} {kv.Value.Value * 100.0:+0.0;-0.0}%"));
			_tree = _screen.GetTree();
			_tree.ProcessFrame += Tick;
		}

		private void Stop()
		{
			if (_tree != null)
			{
				_tree.ProcessFrame -= Tick;
			}
			_tree = null;
		}

		private void Tick()
		{
			try
			{
				if (!GodotObject.IsInstanceValid(_screen) || !_screen.IsInsideTree())
				{
					Stop();
				}
				else
				{
					if (!(AccessTools.Field(typeof(NCardGridSelectionScreen), "_grid")?.GetValue(_screen) is NCardGrid nCardGrid))
					{
						return;
					}
					List<NGridCardHolder> list = nCardGrid.CurrentlyDisplayedCardHolders.ToList();
					if (_highlight == null || !GodotObject.IsInstanceValid(_highlight))
					{
						double num = double.NegativeInfinity;
						foreach (NGridCardHolder item in list)
						{
							double? num2 = Score(item);
							if (num2.HasValue)
							{
								double valueOrDefault = num2.GetValueOrDefault();
								if (valueOrDefault > num + 1E-09)
								{
									num = valueOrDefault;
									_highlight = item;
								}
							}
						}
						if (num <= 0.0)
						{
							_highlight = null;
						}
					}
					{
						foreach (NGridCardHolder item2 in list)
						{
							string text = item2.CardModel?.Id.ToString();
							Control nodeOrNull = item2.GetNodeOrNull<Control>("SpireWise_Badge");
							CardModel cardModel = item2.CardModel;
							string text2 = text + ((cardModel != null && cardModel.IsUpgraded) ? "+" : "") + ((item2 == _highlight) ? "*" : "");
							if (nodeOrNull != null && nodeOrNull.HasMeta("sw_id") && (string)nodeOrNull.GetMeta("sw_id") == text2)
							{
								continue;
							}
							if (text == null)
							{
								nodeOrNull?.QueueFree();
								continue;
							}
							Control control;
							if (_blocked.Contains(text))
							{
								control = Badges.Attach(item2, Loc.T("Fiddle blocks draw"), Badges.Muted, highlight: false, 150f, 20, 190f, _screen, text);
							}
							else if (PatchChanges.IsChanged(text, _charKey))
							{
								control = Badges.Attach(item2, PatchChanges.LabelFor(text), Badges.Muted, highlight: false, 150f, 20, 190f, _screen, text);
							}
							else
							{
								double? num2 = Score(item2);
								if (num2.HasValue)
								{
									double valueOrDefault2 = num2.GetValueOrDefault();
									control = Badges.Attach(item2, Loc.F(_removal ? "remove {0}" : (_transform ? "transform {0}" : "upgrade {0}"), Badges.Pct(valueOrDefault2)), Badges.Tone(valueOrDefault2), item2 == _highlight, 150f, 22, 190f, _screen, text);
								}
								else
								{
									control = Badges.Attach(item2, Loc.T("no data"), Badges.Muted, highlight: false, 150f, 20, 190f, _screen, text);
								}
							}
							control.SetMeta("sw_id", text2);
						}
						return;
					}
				}
			}
			catch (Exception ex)
			{
				if (++_errors == 1)
				{
					Plugin.LogError("deck screen labels: " + ex.GetType().Name + ": " + ex.Message);
				}
				if (_errors > 30)
				{
					Stop();
				}
			}
			double? Score(NGridCardHolder h)
			{
				string text3 = h.CardModel?.Id.ToString();
				if (text3 == null || PatchChanges.IsChanged(text3, _charKey) || !_scores.TryGetValue(text3, out var value) || !value.HasValue)
				{
					return null;
				}
				if ((_removal || _transform) && h.CardModel.IsUpgraded && _upgradeValue.TryGetValue(text3, out var value2) && value2 > 0.0)
				{
					return value.Value - value2;
				}
				return value.Value;
			}
		}
	}

	private static ulong _removalPendingUntil;

	public static void RemovalPrefix()
	{
		_removalPendingUntil = Time.GetTicksMsec() + 5000;
	}

	public static void DeckSelectReady(object __instance)
	{
		bool num = Time.GetTicksMsec() < _removalPendingUntil;
		_removalPendingUntil = 0uL;
		if (num)
		{
			Start(__instance, removal: true);
		}
	}

	public static void UpgradeReady(object __instance)
	{
		Start(__instance, removal: false);
	}

	public static void TransformReady(object __instance)
	{
		Start(__instance, removal: false, transform: true);
	}

	private static void Start(object instance, bool removal, bool transform = false)
	{
		Settings.StartHotkey();
		if (!Settings.ShowRemoveUpgrade)
		{
			return;
		}
		try
		{
			new Tracker((Control)instance, removal, transform).Begin();
		}
		catch (Exception ex)
		{
			Plugin.LogError($"{(removal ? "removal" : "upgrade")} labels failed: {ex.GetType().Name}: {ex.Message}");
		}
	}
}
