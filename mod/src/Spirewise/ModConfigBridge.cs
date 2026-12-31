using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;

namespace Spirewise;

internal static class ModConfigBridge
{
	private const string ModId = "SpireWise";

	private static bool _available;

	private static bool _registered;

	private static Type? _apiType;

	private static Type? _entryType;

	private static Type? _configTypeEnum;

	internal static void DeferredRegister()
	{
		if (Engine.GetMainLoop() is SceneTree sceneTree)
		{
			sceneTree.ProcessFrame += OnNextFrame;
		}
	}

	private static void OnNextFrame()
	{
		if (Engine.GetMainLoop() is SceneTree sceneTree)
		{
			sceneTree.ProcessFrame -= OnNextFrame;
		}
		try
		{
			Type[] source = AppDomain.CurrentDomain.GetAssemblies().SelectMany(delegate(Assembly a)
			{
				try
				{
					return a.GetTypes();
				}
				catch
				{
					return Type.EmptyTypes;
				}
			}).ToArray();
			_apiType = source.FirstOrDefault((Type t) => t.FullName == "ModConfig.ModConfigApi");
			_entryType = source.FirstOrDefault((Type t) => t.FullName == "ModConfig.ConfigEntry");
			_configTypeEnum = source.FirstOrDefault((Type t) => t.FullName == "ModConfig.ConfigType");
			_available = _apiType != null && _entryType != null && _configTypeEnum != null;
		}
		catch
		{
			_available = false;
		}
		if (_available)
		{
			Register();
		}
		else
		{
			Plugin.Log("ModConfig not installed: using F7 and spirewise_settings.json for settings");
		}
	}

	private static void Register()
	{
		if (_registered)
		{
			return;
		}
		_registered = true;
		try
		{
			Settings.Data s = Settings.Current;
			Array array = BuildEntries(new(string, string, string, bool, Action<bool>)[8]
			{
				("enabled", "Enable SpireWise labels", "Master switch for every SpireWise label (same as F7).", s.Enabled, delegate(bool v)
				{
					Settings.SetEnabled(v);
				}),
				("cardRewards", "Card rewards", "Win-chance gain on each card reward.", s.CardRewards, delegate(bool v)
				{
					s.CardRewards = v;
				}),
				("removeUpgrade", "Remove / upgrade / transform", "Rank your deck on removal, upgrade and transform screens.", s.RemoveUpgrade, delegate(bool v)
				{
					s.RemoveUpgrade = v;
				}),
				("shop", "Shop", "Win-chance gain on cards and relics for sale.", s.Shop, delegate(bool v)
				{
					s.Shop = v;
				}),
				("restSite", "Rest sites", "What winning A10 players chose (Smith vs Rest) at your HP.", s.RestSite, delegate(bool v)
				{
					s.RestSite = v;
				}),
				("ancients", "Ancient choices", "Win-chance gain for each Ancient relic option.", s.Ancients, delegate(bool v)
				{
					s.Ancients = v;
				}),
				("winChance", "Win chance on map", "Estimated chance this run wins, shown on the map.", s.WinChance, delegate(bool v)
				{
					s.WinChance = v;
				}),
				("crystalSphere", "Crystal Sphere helper", "Heatmap, item outlines and best next reveal in the Crystal Sphere event.", s.CrystalSphere, delegate(bool v)
				{
					s.CrystalSphere = v;
				})
			});
			Dictionary<string, string> dictionary = new Dictionary<string, string> { ["en"] = "SpireWise" };
			MethodInfo methodInfo = (from m in _apiType.GetMethods(BindingFlags.Static | BindingFlags.Public)
				where m.Name == "Register"
				orderby m.GetParameters().Length descending
				select m).First();
			if (methodInfo.GetParameters().Length == 4)
			{
				methodInfo.Invoke(null, new object[4] { "SpireWise", "SpireWise", dictionary, array });
			}
			else
			{
				methodInfo.Invoke(null, new object[3] { "SpireWise", "SpireWise", array });
			}
			s.Enabled = GetValue("enabled", s.Enabled);
			s.CardRewards = GetValue("cardRewards", s.CardRewards);
			s.RemoveUpgrade = GetValue("removeUpgrade", s.RemoveUpgrade);
			s.Shop = GetValue("shop", s.Shop);
			s.RestSite = GetValue("restSite", s.RestSite);
			s.Ancients = GetValue("ancients", s.Ancients);
			s.WinChance = GetValue("winChance", s.WinChance);
			s.CrystalSphere = GetValue("crystalSphere", s.CrystalSphere);
			Settings.Save();
			Plugin.Log("registered with ModConfig (Settings > Mod Settings > SpireWise)");
		}
		catch (Exception ex)
		{
			Plugin.LogError("ModConfig registration failed, using own settings: " + ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static T GetValue<T>(string key, T fallback)
	{
		if (!_available)
		{
			return fallback;
		}
		try
		{
			object obj = _apiType.GetMethod("GetValue", BindingFlags.Static | BindingFlags.Public)?.MakeGenericMethod(typeof(T)).Invoke(null, new object[2] { "SpireWise", key });
			return (T)((obj != null) ? ((object)(T)obj) : ((object)fallback));
		}
		catch
		{
			return fallback;
		}
	}

	private static Array BuildEntries((string key, string label, string desc, bool value, Action<bool> set)[] toggles)
	{
		Array array = Array.CreateInstance(_entryType, toggles.Length);
		for (int i = 0; i < toggles.Length; i++)
		{
			(string key, string label, string desc, bool value, Action<bool> set) t = toggles[i];
			object obj = Activator.CreateInstance(_entryType);
			Set(obj, "Key", t.key);
			Set(obj, "Label", Loc.T(t.label));
			Set(obj, "Description", Loc.T(t.desc));
			Set(obj, "Type", Enum.Parse(_configTypeEnum, "Toggle"));
			Set(obj, "DefaultValue", t.value);
			Set(obj, "OnChanged", (Action<object>)delegate(object v)
			{
				t.set(Convert.ToBoolean(v));
				Settings.Save();
			});
			array.SetValue(obj, i);
		}
		return array;
	}

	private static void Set(object o, string name, object v)
	{
		o.GetType().GetProperty(name)?.SetValue(o, v);
	}
}
