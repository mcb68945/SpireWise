using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace Spirewise;

public static class Settings
{
	public sealed class Data
	{
		public bool Enabled { get; set; } = true;


		public bool CardRewards { get; set; } = true;


		public bool RemoveUpgrade { get; set; } = true;


		public bool Shop { get; set; } = true;


		public bool RestSite { get; set; } = true;


		public bool Ancients { get; set; } = true;


		public bool WinChance { get; set; } = true;


		public bool Rewind { get; set; } = true;


		public bool CrystalSphere { get; set; } = true;


		public int CrystalGoal { get; set; }
	}

	private static bool _wasDown;

	private static bool _hooked;

	public static Data Current { get; private set; } = new Data();


	private static string PathOnDisk => Path.Combine(OS.GetUserDataDir(), "spirewise_settings.json");

	public static bool ShowRewards
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.CardRewards;
			}
			return false;
		}
	}

	public static bool ShowRemoveUpgrade
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.RemoveUpgrade;
			}
			return false;
		}
	}

	public static bool ShowShop
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.Shop;
			}
			return false;
		}
	}

	public static bool ShowRestSite
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.RestSite;
			}
			return false;
		}
	}

	public static bool ShowAncients
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.Ancients;
			}
			return false;
		}
	}

	public static bool ShowCrystal
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.CrystalSphere;
			}
			return false;
		}
	}

	public static bool ShowWinChance
	{
		get
		{
			if (Current.Enabled)
			{
				return Current.WinChance;
			}
			return false;
		}
	}

	public static void Load()
	{
		try
		{
			if (File.Exists(PathOnDisk))
			{
				Current = JsonSerializer.Deserialize<Data>(File.ReadAllText(PathOnDisk)) ?? new Data();
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("settings load failed, using defaults: " + ex.Message);
			Current = new Data();
		}
	}

	public static void Save()
	{
		try
		{
			File.WriteAllText(PathOnDisk, JsonSerializer.Serialize(Current, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex)
		{
			Plugin.LogError("settings save failed: " + ex.Message);
		}
	}

	public static void Toggle()
	{
		SetEnabled(!Current.Enabled);
	}

	public static void SetEnabled(bool on)
	{
		Current.Enabled = on;
		Save();
		Badges.SetAllVisible(Current.Enabled);
		Plugin.Log("labels " + (Current.Enabled ? "on" : "off"));
	}

	public static void StartHotkey()
	{
		if (!_hooked && Engine.GetMainLoop() is SceneTree sceneTree)
		{
			sceneTree.ProcessFrame += OnFrame;
			_hooked = true;
		}
	}

	private static void OnFrame()
	{
		try
		{
			bool num = Input.IsKeyPressed(Key.F7);
			if (num && !_wasDown)
			{
				Toggle();
			}
			_wasDown = num;
		}
		catch
		{
		}
	}
}
