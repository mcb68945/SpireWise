using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace Spirewise;

public static class RewardPatch
{
	private const string BannerName = "SpireWise_Banner";

	public static void Postfix(object __instance)
	{
		Settings.StartHotkey();
		if (!Settings.ShowRewards)
		{
			return;
		}
		try
		{
			Annotate(__instance);
		}
		catch (Exception ex)
		{
			Plugin.LogError("reward labels failed: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static void Annotate(object instance)
	{
		NCardRewardSelectionScreen nCardRewardSelectionScreen = (NCardRewardSelectionScreen)instance;
		RunContext ctx = RunContext.Current(allowBlitz: true);
		if (ctx == null)
		{
			return;
		}
		if (ModelStore.Get(ctx.DataVersion, ctx.CharKey) == null)
		{
			Plugin.Log($"no data for {ctx.CharKey} ({ctx.DataVersion})");
			return;
		}
		bool flag = ctx.Mates != null;
		CharacterData characterData = (flag ? ModelStore.Get(ctx.DataVersion, ctx.CharKey + ".coop") : null);
		if (!(AccessTools.Field(typeof(NCardRewardSelectionScreen), "_cardRow")?.GetValue(nCardRewardSelectionScreen) is Control control))
		{
			Plugin.Log("card row not found (game changed?)");
			return;
		}
		List<(NGridCardHolder, string, Score)> list = (from h in control.GetChildren().OfType<NGridCardHolder>()
			where !h.IsQueuedForDeletion() && h.CardModel != null
			select (holder: h, id: h.CardModel.Id.ToString(), score: Eval(h.CardModel.Id.ToString()))).ToList();
		List<(NGridCardHolder, string, Score)> list2 = list.Where<(NGridCardHolder, string, Score)>(((NGridCardHolder holder, string id, Score score) s) => s.score.Known && !DrawBlock.Blocked(ctx, s.id)).ToList();
		double num = ((list2.Count > 0) ? list2.Max<(NGridCardHolder, string, Score)>(((NGridCardHolder holder, string id, Score score) s) => s.score.Gain) : double.NaN);
		foreach (var item4 in list)
		{
			NGridCardHolder item = item4.Item1;
			string item2 = item4.Item2;
			Score item3 = item4.Item3;
			string text = (item3.Known ? Loc.F("{0} vs avg card", Badges.Pct(item3.Gain)) : (item3.Changed ? PatchChanges.LabelFor(item2) : Loc.T("no data")));
			bool flag2 = item3.Known && DrawBlock.Blocked(ctx, item2);
			string text2 = ((!item3.Known) ? null : (flag2 ? Loc.T("Fiddle blocks its draw") : (item3.LowData ? Loc.T("low data") : ((Math.Abs(item3.Synergy) >= 0.003) ? Loc.F(flag ? "{0} from team+deck" : "{0} from your deck", Badges.Pct(item3.Synergy)) : null))));
			Badges.Attach(item, text, (!item3.Known || flag2) ? Badges.Muted : Badges.Tone(item3.Gain), detail: text2, detailColor: (item3.LowData || flag2) ? Badges.Muted : Badges.Tone(item3.Synergy), highlight: item3.Known && !flag2 && list2.Count > 1 && item3.Gain == num, y: 235f, fontSize: 26, width: 230f, scope: nCardRewardSelectionScreen, cardId: item2);
		}
		List<string> list3 = new List<string>();
		list3.Add(ctx.Blitz ? Loc.T("SpireWise · Blitz: standard A10 card data + Blitz correction") : (ctx.Dread ? Loc.T((DreadCards.For(ctx) != null) ? "SpireWise · Dread: standard A10 card data + Dread correction" : "SpireWise · Dread: standard-mode A10 data, not Dread-specific yet") : Loc.F("SpireWise · A10 data · {0}", ctx.DataVersion)));
		List<string> list4 = list3;
		if (!ctx.Blitz && ctx.GameVersion != null && ctx.GameVersion != ctx.DataVersion)
		{
			list4.Add(Loc.F("(game {0})", ctx.GameVersion));
		}
		if (!ctx.Blitz && ctx.Ascension != 10)
		{
			list4.Add(Loc.F("· you're on A{0}", ctx.Ascension));
		}
		if (flag && characterData != null)
		{
			list4.Add(Loc.F("· co-op model ({0}p with {1})", ctx.Players, string.Join(Loc.Zh ? "、" : ", ", ctx.Mates.Select(Loc.CharName))));
		}
		else if (ctx.Players > 1)
		{
			list4.Add(Loc.T("· solo model (no co-op data for this team size)"));
		}
		list4.Add(Loc.T("· F7 hides"));
		string headline = "";
		AttachBanner(nCardRewardSelectionScreen, headline, string.Join(" ", list4));
		Plugin.Log($"{ctx.CharKey} floor {ctx.Floor} deck {ctx.DeckIds.Count}: " + string.Join(", ", list.Select<(NGridCardHolder, string, Score), string>(((NGridCardHolder holder, string id, Score score) s) => $"{s.id} {s.score.Gain * 100.0:+0.0;-0.0}%")));
		Score Eval(string id)
		{
			return CardScorer.Score(ctx, id);
		}
	}

	private static void AttachBanner(Control screen, string headline, string note)
	{
		screen.GetNodeOrNull("SpireWise_Banner")?.QueueFree();
		Label label = new Label
		{
			Name = "SpireWise_Banner",
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore,
			Text = (string.IsNullOrEmpty(headline) ? note : (headline + "\n" + note)),
			Visible = Settings.Current.Enabled
		};
		label.AddThemeFontSizeOverride("font_size", 22);
		Loc.Font(label);
		label.AddThemeColorOverride("font_color", string.IsNullOrEmpty(headline) ? Badges.Muted : Badges.Gold);
		label.AddThemeConstantOverride("outline_size", 6);
		label.AddThemeColorOverride("font_outline_color", Colors.Black);
		screen.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
		Vector2 size = screen.GetViewportRect().Size;
		label.Size = new Vector2(1000f, 60f);
		label.Position = new Vector2(size.X / 2f - 500f, size.Y * 0.905f);
	}
}
