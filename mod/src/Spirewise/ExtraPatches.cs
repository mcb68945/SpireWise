using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Spirewise;

public static class ExtraPatches
{
	private static readonly FieldInfo? CostLabelField = AccessTools.Field(typeof(NMerchantSlot), "_costLabel");

	private const string WinLabelName = "SpireWise_WinChance";

	private static void Safe(string what, Action a)
	{
		try
		{
			a();
		}
		catch (Exception ex)
		{
			Plugin.LogError($"{what} labels failed: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public static void ShopCardPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowShop)
		{
			Safe("shop card", delegate
			{
				ShopCard(__instance2);
			});
		}
	}

	private static void ShopCard(object instance)
	{
		NMerchantCard slot = (NMerchantCard)instance;
		if (!(AccessTools.Field(typeof(NMerchantCard), "_cardEntry")?.GetValue(slot) is MerchantCardEntry merchantCardEntry))
		{
			return;
		}
		CardModel cardModel = merchantCardEntry.CreationResult?.Card;
		RunContext runContext = RunContext.Current();
		if (cardModel == null || runContext == null)
		{
			return;
		}
		Score score = CardScorer.Score(runContext, cardModel.Id.ToString());
		if (!score.Known)
		{
			if (!score.Changed)
			{
				slot.GetNodeOrNull("SpireWise_Badge")?.QueueFree();
				return;
			}
			PanelContainer changed = Badges.Attach(slot, PatchChanges.LabelFor(cardModel.Id.ToString()), Badges.Muted, highlight: false, 120f, 20, 170f);
			Callable.From(delegate
			{
				PlaceBelowCost(slot, changed);
			}).CallDeferred();
		}
		else
		{
			bool flag = DrawBlock.Blocked(runContext, cardModel.Id.ToString());
			PanelContainer badge = Badges.Attach(slot, Loc.F(score.LowData ? "{0} vs avg (low data)" : "{0} vs avg", Badges.Pct(score.Gain)), flag ? Badges.Muted : Badges.Tone(score.Gain), highlight: false, 120f, 20, 170f, null, null, flag ? Loc.T("Fiddle blocks its draw") : null);
			Callable.From(delegate
			{
				PlaceBelowCost(slot, badge);
			}).CallDeferred();
		}
	}

	public static void ShopRelicPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowShop)
		{
			Safe("shop relic", delegate
			{
				ShopRelic(__instance2);
			});
		}
	}

	private static void ShopRelic(object instance)
	{
		NMerchantRelic slot = (NMerchantRelic)instance;
		if (!(AccessTools.Field(typeof(NMerchantRelic), "_relicEntry")?.GetValue(slot) is MerchantRelicEntry { Model: not null } merchantRelicEntry))
		{
			return;
		}
		RunContext runContext = RunContext.Current();
		ExtraData extraData = ((runContext == null) ? null : ExtraStore.Get(runContext.DataVersion, runContext.CharKey));
		if (runContext == null || extraData == null)
		{
			return;
		}
		double? num = ExtraStore.Relic(extraData.Relic.GetValueOrDefault(merchantRelicEntry.Model.Id.ToString()), runContext.DeckIds.Count, runContext.Floor, shop: true, ancient: false, 3);
		if (!num.HasValue)
		{
			slot.GetNodeOrNull("SpireWise_Badge")?.QueueFree();
			return;
		}
		PanelContainer badge = Badges.Attach(slot, Loc.F("{0} win", Badges.Pct(num.Value)), Badges.Tone(num.Value), highlight: false, 70f, 20, 150f);
		Callable.From(delegate
		{
			PlaceBelowCost(slot, badge);
		}).CallDeferred();
	}

	public static void ShopRemovalPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowShop)
		{
			Safe("shop removal", delegate
			{
				ShopRemoval(__instance2);
			});
		}
	}

	private static void ShopRemoval(object instance)
	{
		Control slot = instance as Control;
		if (slot == null)
		{
			return;
		}
		if (CostLabelField?.GetValue(slot) is Control { Visible: false })
		{
			Badges.Remove(slot);
			return;
		}
		RunContext runContext = RunContext.Current(allowBlitz: true);
		DecisionData decisionData = ((runContext == null) ? null : DecisionStore.Get(runContext.DataVersion, runContext.CharKey));
		if (runContext == null || decisionData == null)
		{
			return;
		}
		double num = double.NegativeInfinity;
		string text = null;
		bool flag = false;
		Dictionary<string, (double?, double?)> dictionary = new Dictionary<string, (double?, double?)>();
		for (int i = 0; i < runContext.DeckIds.Count; i++)
		{
			string text2 = runContext.DeckIds[i];
			if (!dictionary.TryGetValue(text2, out var value))
			{
				value = (dictionary[text2] = (DecisionStore.Evaluate(decisionData.Removal.GetValueOrDefault(text2), runContext.Context, runContext.DeckIds.Count, runContext.Floor, removal: true), DecisionStore.Evaluate(decisionData.Upgrade.GetValueOrDefault(text2), runContext.Context, runContext.DeckIds.Count, runContext.Floor, removal: false)));
			}
			double? num2;
			(num2, _) = value;
			if (!num2.HasValue)
			{
				continue;
			}
			double valueOrDefault = num2.GetValueOrDefault();
			bool flag2 = i < runContext.DeckUpgraded.Count && runContext.DeckUpgraded[i];
			double num3;
			if (flag2)
			{
				num2 = value.Item2;
				if (num2.HasValue)
				{
					double valueOrDefault2 = num2.GetValueOrDefault();
					if (valueOrDefault2 > 0.0)
					{
						num3 = valueOrDefault - valueOrDefault2;
						goto IL_018c;
					}
				}
			}
			num3 = valueOrDefault;
			goto IL_018c;
			IL_018c:
			double num4 = num3;
			if (num4 > num)
			{
				num = num4;
				text = text2;
				flag = flag2;
			}
		}
		Badges.Remove(slot);
		if (text != null)
		{
			string text3 = text.Split('.').Last().Replace('_', ' ');
			text3 = ((Loc.Zh ? Loc.GameName(text) : null) ?? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text3.ToLowerInvariant())) + (flag ? "+" : "");
			PanelContainer badge = Badges.Attach(slot, Loc.F("{0} win", Badges.Pct(num)), Badges.Tone(num), highlight: false, 70f, 20, 190f, null, null, Loc.F("removing {0}", text3), Badges.Muted);
			Callable.From(delegate
			{
				PlaceBelowCost(slot, badge);
			}).CallDeferred();
			Plugin.Log($"shop removal: best {text}{(flag ? "+" : "")} {num * 100.0:+0.0;-0.0}%");
		}
	}

	private static void PlaceBelowCost(Control slot, Control badge)
	{
		try
		{
			if (GodotObject.IsInstanceValid(slot) && GodotObject.IsInstanceValid(badge) && CostLabelField?.GetValue(slot) is Control control && GodotObject.IsInstanceValid(control))
			{
				Rect2 globalRect = control.GetGlobalRect();
				Vector2 size = badge.GetGlobalRect().Size;
				badge.GlobalPosition = new Vector2(globalRect.GetCenter().X - size.X / 2f, globalRect.End.Y + 6f);
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("shop label placement failed: " + ex.Message);
		}
	}

	public static void RestButtonPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowRestSite)
		{
			Safe("rest site", delegate
			{
				RestButton(__instance2);
			});
		}
	}

	private static void RestButton(object instance)
	{
		NRestSiteButton nRestSiteButton = (NRestSiteButton)instance;
		bool flag = nRestSiteButton.Option is SmithRestSiteOption;
		bool flag2 = nRestSiteButton.Option is HealRestSiteOption;
		if (!flag && !flag2)
		{
			return;
		}
		RunContext runContext = RunContext.Current();
		ExtraData extraData = ((runContext == null) ? null : ExtraStore.Get(runContext.DataVersion, runContext.CharKey));
		if (runContext != null && extraData != null)
		{
			var (num, num2) = ExtraStore.WinnersSmith(extraData.Rest, runContext.Hp, runContext.MaxHp, runContext.Floor);
			if (num.HasValue && num2 >= 30)
			{
				double num3 = (flag ? num.Value : (1.0 - num.Value));
				Badges.Attach(nRestSiteButton, Loc.F(flag ? "winners smithed {0:0}%\nat {1}% HP here" : "winners rested {0:0}%\nat {1}% HP here", num3 * 100.0, runContext.Hp * 100 / Math.Max(1, runContext.MaxHp)), (num3 >= 0.5) ? Badges.Good : Badges.Muted, num3 >= 0.5, 185f, 18, 210f);
			}
		}
	}

	public static void EventOptionPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowAncients)
		{
			Safe("ancient", delegate
			{
				AncientOptions(__instance2);
			});
		}
		if (Settings.ShowRemoveUpgrade)
		{
			Safe("doors", delegate
			{
				DoorsOptions(__instance2);
			});
		}
		if (Settings.ShowAncients)
		{
			Safe("event", delegate
			{
				EventOptions(__instance2);
			});
		}
	}

	private static void EventOptions(object instance)
	{
		NEventOptionButton nEventOptionButton = (NEventOptionButton)instance;
		string text = nEventOptionButton.Option?.TextKey ?? "";
		if (text == "" || nEventOptionButton.Event is AncientEventModel || text.StartsWith("DOORS_OF_LIGHT_AND_DARK.") || nEventOptionButton.GetParent() == null)
		{
			return;
		}
		RunContext runContext = RunContext.Current();
		EventData data = ((runContext == null) ? null : EventStore.Get(runContext.DataVersion));
		if (runContext == null || data == null)
		{
			return;
		}
		EventOptionValue value;
		List<(NEventOptionButton, EventOptionValue)> list = (from b in nEventOptionButton.GetParent().GetChildren().OfType<NEventOptionButton>()
			select (b: b, v: data.Options.TryGetValue(b.Option?.TextKey ?? "", out value) ? value : null)).ToList();
		List<(NEventOptionButton, EventOptionValue)> list2 = list.Where<(NEventOptionButton, EventOptionValue)>(((NEventOptionButton b, EventOptionValue v) o) => o.v != null).ToList();
		if (list2.Count == 0)
		{
			return;
		}
		double num = list2.Max<(NEventOptionButton, EventOptionValue)>(((NEventOptionButton b, EventOptionValue v) o) => o.v.Value);
		foreach (var item3 in list)
		{
			NEventOptionButton item = item3.Item1;
			EventOptionValue item2 = item3.Item2;
			if (item2 == null)
			{
				continue;
			}
			PanelContainer badge = Badges.Attach(item, Badges.Pct(item2.Value), Badges.Tone(item2.Value), list2.Count > 1 && item2.Value == num && num >= 0.005, 0f, 20, 96f);
			NEventOptionButton target = item;
			Callable.From(delegate
			{
				if (GodotObject.IsInstanceValid(badge))
				{
					badge.Position = new Vector2(target.Size.X - badge.Size.X - 16f, Math.Max(0f, (target.Size.Y - badge.Size.Y) / 2f));
				}
			}).CallDeferred();
		}
		if (nEventOptionButton == list.Last().Item1)
		{
			Plugin.Log("event " + text.Substring(0, Math.Max(0, text.IndexOf(".pages."))) + ": " + string.Join(", ", list2.Select<(NEventOptionButton, EventOptionValue), string>(((NEventOptionButton b, EventOptionValue v) o) => $"{o.b.Option.TextKey.Split('.').Last()} {o.v.Value * 100.0:+0.0;-0.0}%")));
		}
	}

	private static void DoorsOptions(object instance)
	{
		NEventOptionButton nEventOptionButton = (NEventOptionButton)instance;
		if (!(nEventOptionButton.Option?.TextKey ?? "").StartsWith("DOORS_OF_LIGHT_AND_DARK.") || nEventOptionButton.GetParent() == null)
		{
			return;
		}
		RunContext ctx = RunContext.Current();
		if (ctx == null)
		{
			return;
		}
		double? num = null;
		double? num2 = null;
		double num3;
		DecisionData data;
		if (ctx.GameVersion == ctx.DataVersion)
		{
			DoorsModel doorsModel = DecisionStore.Get(ctx.DataVersion, ctx.CharKey)?.Doors;
			if (doorsModel == null)
			{
				return;
			}
			int basics = ctx.DeckIds.Count((string id) => id.StartsWith("CARD.STRIKE_") || id.StartsWith("CARD.DEFEND_"));
			num3 = doorsModel.RemoveMinusUpgrade(ctx.DeckIds.Count, basics, ctx.Floor);
		}
		else
		{
			data = DecisionStore.Get(ctx.DataVersion, ctx.CharKey);
			if (data == null)
			{
				return;
			}
			num = Best(removal: true);
			num2 = Best(removal: false);
			if (!num.HasValue || !num2.HasValue)
			{
				return;
			}
			num3 = num.Value - num2.Value;
		}
		foreach (NEventOptionButton item in nEventOptionButton.GetParent().GetChildren().OfType<NEventOptionButton>())
		{
			string obj = item.Option?.TextKey ?? "";
			bool flag = obj.EndsWith(".DARK");
			bool flag2 = obj.EndsWith(".LIGHT");
			if (!flag && !flag2)
			{
				continue;
			}
			double num4 = ((!num.HasValue) ? (flag ? num3 : (0.0 - num3)) : (flag ? num.Value : num2.Value));
			bool flag3 = (flag ? (num3 > 0.0) : (num3 < 0.0));
			PanelContainer badge = Badges.Attach(item, Badges.Pct(num4), Badges.Tone(num4), flag3 && num4 > 0.0, 0f, 20, 96f);
			NEventOptionButton target = item;
			Callable.From(delegate
			{
				if (GodotObject.IsInstanceValid(badge))
				{
					badge.Position = new Vector2(target.Size.X - badge.Size.X - 16f, Math.Max(0f, (target.Size.Y - badge.Size.Y) / 2f));
				}
			}).CallDeferred();
		}
		Plugin.Log($"doors: {ctx.CharKey} floor {ctx.Floor}, deck {ctx.DeckIds.Count}: remove vs upgrade {num3 * 100.0:+0.0;-0.0}%" + (num.HasValue ? $" (best remove {num.Value * 100.0:+0.0;-0.0}%, best upgrade {num2.Value * 100.0:+0.0;-0.0}%)" : ""));
		double? Best(bool removal)
		{
			double num5 = (from id in ctx.DeckSet
				select DecisionStore.Evaluate((removal ? data.Removal : data.Upgrade).GetValueOrDefault(id), ctx.Context, ctx.DeckIds.Count, ctx.Floor, removal) into v
				where v.HasValue
				select v.Value).DefaultIfEmpty(double.NaN).Max();
			if (double.IsNaN(num5))
			{
				return null;
			}
			return num5;
		}
	}

	private static void AncientOptions(object instance)
	{
		NEventOptionButton nEventOptionButton = (NEventOptionButton)instance;
		if (!(nEventOptionButton.Event is AncientEventModel) || nEventOptionButton.Option?.Relic == null || nEventOptionButton.GetParent() == null)
		{
			return;
		}
		RunContext ctx = RunContext.Current();
		ExtraData ex = ((ctx == null) ? null : ExtraStore.Get(ctx.DataVersion, ctx.CharKey));
		if (ctx == null || ex == null)
		{
			return;
		}
		List<NEventOptionButton> options = (from b in nEventOptionButton.GetParent().GetChildren().OfType<NEventOptionButton>()
			where b.Option?.Relic != null
			select b).ToList();
		List<(NEventOptionButton b, double? v)> list = options.Select((NEventOptionButton b) => (b: b, v: ExtraStore.Relic(ex.Relic.GetValueOrDefault(b.Option.Relic.Id.ToString()), ctx.DeckIds.Count, ctx.Floor, shop: false, ancient: true, options.Count))).ToList();
		double num = (from x in list
			where x.v.HasValue
			select x.v.Value).DefaultIfEmpty(double.NaN).Max();
		foreach (var item3 in list)
		{
			NEventOptionButton item = item3.b;
			double? item2 = item3.v;
			if (!item2.HasValue)
			{
				item.GetNodeOrNull("SpireWise_Badge")?.QueueFree();
				continue;
			}
			PanelContainer badge = Badges.Attach(item, Badges.Pct(item2.Value), Badges.Tone(item2.Value), item2.Value == num && num > 0.0, 0f, 20, 96f);
			NEventOptionButton target = item;
			Callable.From(delegate
			{
				if (GodotObject.IsInstanceValid(badge))
				{
					badge.Position = new Vector2(target.Size.X - badge.Size.X - 16f, Math.Max(0f, (target.Size.Y - badge.Size.Y) / 2f));
				}
			}).CallDeferred();
		}
	}

	public static void MapOpenPostfix(object __instance)
	{
		object __instance2 = __instance;
		Settings.StartHotkey();
		if (Settings.ShowWinChance)
		{
			Safe("win chance", delegate
			{
				MapWinChance(__instance2);
			});
		}
	}

	private static void MapWinChance(object instance)
	{
		NMapScreen nMapScreen = (NMapScreen)instance;
		RunContext runContext = RunContext.Current();
		ExtraData extraData = ((runContext == null) ? null : ExtraStore.Get(runContext.DataVersion, runContext.CharKey));
		if (runContext == null || extraData?.Win == null || runContext.Dread)
		{
			return;
		}
		double? num = ExtraStore.WinChance(extraData.Win, runContext.DeckSet, runContext.DeckIds.Count, runContext.Hp, runContext.MaxHp, runContext.Gold, runContext.Relics, runContext.Floor);
		if (!num.HasValue)
		{
			return;
		}
		foreach (Node item in (from c in nMapScreen.GetChildren()
			where c.Name.ToString().Contains("SpireWise_WinChance") || (c is Control control && control.HasMeta("sw_win"))
			select c).ToList())
		{
			nMapScreen.RemoveChild(item);
			item.QueueFree();
		}
		PanelContainer panelContainer = Badges.Attach(nMapScreen, Loc.F("Win chance {0:0}%", num.Value * 100.0), Badges.Gold, highlight: false, 0f, 22, 190f, null, null, (runContext.Ascension != 10) ? Loc.F("A10 model · you're on A{0}", runContext.Ascension) : Loc.T("A10 model"), Badges.Muted);
		panelContainer.Name = "SpireWise_WinChance";
		panelContainer.SetMeta("sw_win", true);
		Vector2 size = nMapScreen.GetViewportRect().Size;
		panelContainer.Position = new Vector2(size.X * 0.012f, size.Y * 0.76f);
		Plugin.Log($"win chance {num.Value * 100.0:0.0}% (floor {runContext.Floor}, {runContext.Hp}/{runContext.MaxHp} HP, {runContext.Gold} gold, {runContext.Relics} relics, deck {runContext.DeckIds.Count})");
	}
}
