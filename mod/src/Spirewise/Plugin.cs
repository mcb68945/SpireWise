using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace Spirewise;

[ModInitializer("Initialize")]
public static class Plugin
{
	public const string Id = "SpireWise";

	private static Harmony? _harmony;

	private static readonly List<string> Installed = new List<string>();

	private static readonly List<string> Skipped = new List<string>();

	private static string Version => typeof(Plugin).Assembly.GetName().Version?.ToString(3) ?? "?";

	public static void Initialize()
	{
		try
		{
			Settings.Load();
			_harmony = new Harmony("spirewise");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.CardSelection.NCardRewardSelectionScreen", "RefreshOptions", typeof(RewardPatch), "card reward labels", null, "Postfix");
			Hook("MegaCrit.Sts2.Core.Commands.CardSelectCmd", "FromDeckForRemoval", typeof(DeckScreenPatch), "removal detection", "RemovalPrefix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.CardSelection.NDeckCardSelectScreen", "_Ready", typeof(DeckScreenPatch), "removal labels", null, "DeckSelectReady");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.CardSelection.NDeckUpgradeSelectScreen", "_Ready", typeof(DeckScreenPatch), "upgrade labels", null, "UpgradeReady");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.CardSelection.NDeckTransformSelectScreen", "_Ready", typeof(DeckScreenPatch), "transform labels", null, "TransformReady");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.CardSelection.NSimpleCardSelectScreen", "_Ready", typeof(BlitzStart), "Blitz start picks", null, "ReadyPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Shops.NBlitzMerchantSlot", "FillSlot", typeof(BlitzMerchant), "Blitz merchant", null, "FillSlotPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic.NTreasureRoomRelicCollection", "InitializeRelics", typeof(TreasureLabels), "chest relics", null, "InitializePostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCard", "FillSlot", typeof(ExtraPatches), "shop cards", null, "ShopCardPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantRelic", "FillSlot", typeof(ExtraPatches), "shop relics", null, "ShopRelicPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCardRemoval", "FillSlot", typeof(ExtraPatches), "shop removal", null, "ShopRemovalPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Shops.NMerchantCardRemoval", "UpdateVisual", typeof(ExtraPatches), "shop removal refresh", null, "ShopRemovalPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteButton", "_Ready", typeof(ExtraPatches), "rest site", null, "RestButtonPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Events.NEventOptionButton", "_Ready", typeof(ExtraPatches), "ancient choices", null, "EventOptionPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.Map.NMapScreen", "Open", typeof(ExtraPatches), "win chance", null, "MapOpenPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Events.Custom.CrystalSphere.NCrystalSphereScreen", "_Ready", typeof(CrystalHelper), "crystal sphere helper", null, "ReadyPostfix");
			Hook("MegaCrit.Sts2.Core.Nodes.Screens.MainMenu.NMainMenu", "_Ready", typeof(MenuButtons), "menu buttons", null, "ReadyPostfix");
			Hook("MegaCrit.Sts2.Core.Saves.Managers.RunSaveManager", "SaveRun", typeof(Rewind), "rewind snapshots", "SaveRunPrefix", null, new Type[2]
			{
				typeof(SerializableRun),
				typeof(bool)
			});
			Hook("MegaCrit.Sts2.Core.Saves.SaveManager", "SaveRunHistory", typeof(Rewind), "rewind marking", "SaveRunHistoryPrefix");
			Settings.StartHotkey();
			ModConfigBridge.DeferredRegister();
			Log($"loaded {Version} · data {string.Join(", ", ModelStore.Versions)} · on: {string.Join(", ", Installed)}" + ((Skipped.Count > 0) ? (" · SKIPPED (game changed?): " + string.Join(", ", Skipped)) : "") + " · labels " + (Settings.Current.Enabled ? "on" : "off") + " (F7 toggles)");
		}
		catch (Exception value)
		{
			LogError($"failed to initialize, mod inactive this session: {value}");
		}
	}

	private static void Hook(string typeName, string method, Type owner, string feature, string? prefix = null, string? postfix = null, Type[]? args = null)
	{
		try
		{
			Type type = AccessTools.TypeByName(typeName);
			MethodInfo methodInfo = ((type == null) ? null : AccessTools.Method(type, method, args));
			if (methodInfo == null)
			{
				Skipped.Add(feature);
				LogError($"{feature}: {typeName}.{method} not found, feature off");
			}
			else
			{
				_harmony.Patch(methodInfo, (prefix == null) ? null : new HarmonyMethod(AccessTools.Method(owner, prefix)), (postfix == null) ? null : new HarmonyMethod(AccessTools.Method(owner, postfix)));
				Installed.Add(feature);
			}
		}
		catch (Exception ex)
		{
			Skipped.Add(feature);
			LogError($"{feature}: could not hook {typeName}.{method}: {ex.GetType().Name}: {ex.Message}");
		}
	}

	public static void Log(string msg)
	{
		GD.Print("[SpireWise] " + msg);
	}

	public static void LogError(string msg)
	{
		GD.PrintErr("[SpireWise] " + msg);
	}
}
