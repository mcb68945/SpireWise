using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;

namespace Spirewise;

public static class TreasureLabels
{
	public static void InitializePostfix(object __instance)
	{
		Settings.StartHotkey();
		if (!Settings.ShowShop)
		{
			return;
		}
		NTreasureRoomRelicCollection screen = __instance as NTreasureRoomRelicCollection;
		if (screen != null)
		{
			Callable.From(delegate
			{
				Label(screen);
			}).CallDeferred();
		}
	}

	private static void Label(NTreasureRoomRelicCollection screen)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(screen))
			{
				return;
			}
			RunContext ctx = RunContext.Current(allowBlitz: true);
			ExtraData ex = ((ctx == null) ? null : ExtraStore.Get(ctx.DataVersion, ctx.CharKey));
			if (ctx == null || ex == null)
			{
				return;
			}
			IEnumerable<NTreasureRoomRelicHolder> enumerable = AccessTools.Field(typeof(NTreasureRoomRelicCollection), "_holdersInUse")?.GetValue(screen) as IEnumerable<NTreasureRoomRelicHolder>;
			List<NTreasureRoomRelicHolder> holders = (enumerable ?? Enumerable.Empty<NTreasureRoomRelicHolder>()).Where((NTreasureRoomRelicHolder h) => GodotObject.IsInstanceValid(h) && h.Relic?.Model != null).ToList();
			if (holders.Count == 0)
			{
				return;
			}
			List<double?> vals = holders.Select((NTreasureRoomRelicHolder h) => ExtraStore.Relic(ex.Relic.GetValueOrDefault(h.Relic.Model.Id.ToString()), ctx.DeckIds.Count, ctx.Floor, shop: false, ancient: false, holders.Count)).ToList();
			List<double> list = (from v in vals
				where v.HasValue
				select v.Value).ToList();
			double num = ((list.Count > 0) ? list.Average() : 0.0);
			double num2 = ((list.Count > 0) ? list.Max() : double.NaN);
			for (int j = 0; j < holders.Count; j++)
			{
				NTreasureRoomRelicHolder h2 = holders[j];
				double? num3 = vals[j];
				Control badge;
				if (num3.HasValue)
				{
					double valueOrDefault = num3.GetValueOrDefault();
					double x = ((list.Count > 1) ? (valueOrDefault - num) : valueOrDefault);
					string text = ((list.Count > 1) ? Loc.F((holders.Count == 2) ? "{0} vs other relic" : "{0} vs avg relic", Badges.Pct(x)) : Loc.F("{0} win", Badges.Pct(valueOrDefault)));
					badge = Badges.Attach(h2, text, Badges.Tone(x), list.Count > 1 && valueOrDefault == num2, 0f, 20, 210f, screen, null, ctx.Blitz ? Loc.T("standard-mode data") : null);
				}
				else
				{
					badge = Badges.Attach(h2, Loc.T("no data"), Badges.Muted, highlight: false, 0f, 20, 160f, screen);
				}
				Callable.From(delegate
				{
					Place(h2, badge);
				}).CallDeferred();
			}
			Plugin.Log("chest: " + string.Join(", ", holders.Select(delegate(NTreasureRoomRelicHolder h, int i)
			{
				DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(1, 2);
				defaultInterpolatedStringHandler.AppendFormatted(h.Relic.Model.Id);
				defaultInterpolatedStringHandler.AppendLiteral(" ");
				double? num4 = vals[i];
				object value;
				if (num4.HasValue)
				{
					double valueOrDefault2 = num4.GetValueOrDefault();
					value = (valueOrDefault2 * 100.0).ToString("+0.0;-0.0") + "%";
				}
				else
				{
					value = "n/a";
				}
				defaultInterpolatedStringHandler.AppendFormatted((string?)value);
				return defaultInterpolatedStringHandler.ToStringAndClear();
			})));
		}
		catch (Exception ex2)
		{
			Plugin.LogError("chest labels: " + ex2.GetType().Name + ": " + ex2.Message);
		}
	}

	private static void Place(Control holder, Control badge)
	{
		if (GodotObject.IsInstanceValid(holder) && GodotObject.IsInstanceValid(badge))
		{
			Rect2 globalRect = holder.GetGlobalRect();
			Vector2 size = badge.GetGlobalRect().Size;
			badge.GlobalPosition = new Vector2(globalRect.GetCenter().X - size.X / 2f, globalRect.End.Y + 6f);
		}
	}
}
