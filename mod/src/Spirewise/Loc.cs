using System.Collections.Generic;
using System.Globalization;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace Spirewise;

public static class Loc
{
	private static readonly Dictionary<string, string> Tables = new Dictionary<string, string>
	{
		["CARD"] = "cards",
		["RELIC"] = "relics",
		["CHARACTER"] = "characters",
		["ENCOUNTER"] = "encounters",
		["POTION"] = "potions",
		["ENCHANTMENT"] = "enchantments",
		["EVENT"] = "events",
		["MONSTER"] = "monsters"
	};

	private static readonly string[] FontSlots = new string[3] { "font", "normal_font", "title_button_font" };

	public static bool Zh
	{
		get
		{
			try
			{
				return LocManager.Instance?.Language == "zhs";
			}
			catch
			{
				return false;
			}
		}
	}

	public static string T(string en)
	{
		if (!Zh || !LocZh.Map.TryGetValue(en, out string value))
		{
			return en;
		}
		return value;
	}

	public static string F(string en, params object?[] args)
	{
		return string.Format(CultureInfo.InvariantCulture, T(en), args);
	}

	public static string? GameName(string id)
	{
		int num = id.IndexOf('.');
		if (num <= 0 || !Tables.TryGetValue(id.Substring(0, num), out string value))
		{
			return null;
		}
		try
		{
			string table = value;
			string text = id;
			int num2 = num + 1;
			string text2 = LocString.GetIfExists(table, text.Substring(num2, text.Length - num2) + ".title")?.GetFormattedText();
			return string.IsNullOrWhiteSpace(text2) ? null : text2;
		}
		catch
		{
			return null;
		}
	}

	public static string CharName(string key)
	{
		if (!Zh)
		{
			return key;
		}
		return GameName("CHARACTER." + key.ToUpperInvariant()) ?? key;
	}

	private static Font? ZhFont(bool bold)
	{
		if (!Zh)
		{
			return null;
		}
		try
		{
			return FontManager.GetSubstituteFont("zhs", bold ? FontType.Bold : FontType.Regular);
		}
		catch
		{
			return null;
		}
	}

	public static void Font(Control c, bool bold = false)
	{
		Font font = ZhFont(bold);
		if (font != null)
		{
			string[] fontSlots = FontSlots;
			foreach (string text in fontSlots)
			{
				c.AddThemeFontOverride(text, font);
			}
		}
	}

	public static void Theme(Control root)
	{
		Font font = ZhFont(bold: false);
		if (font != null)
		{
			root.Theme = new Theme
			{
				DefaultFont = font
			};
		}
	}
}
