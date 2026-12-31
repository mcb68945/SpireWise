using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace Spirewise;

public static class RunHistoryStore
{
	private static readonly Dictionary<string, RunRec?> Cache = new Dictionary<string, RunRec>();

	public static List<RunRec> LoadAll(out int failed)
	{
		failed = 0;
		List<RunRec> list = new List<RunRec>();
		SaveManager instance = SaveManager.Instance;
		foreach (string allRunHistoryName in instance.GetAllRunHistoryNames())
		{
			if (!Cache.TryGetValue(allRunHistoryName, out RunRec value))
			{
				value = null;
				try
				{
					ReadSaveResult<RunHistory> readSaveResult = instance.LoadRunHistory(allRunHistoryName);
					if (readSaveResult.Success && readSaveResult.SaveData != null)
					{
						RunHistory saveData = readSaveResult.SaveData;
						ulong localId = 0uL;
						try
						{
							localId = PlatformUtil.GetLocalPlayerId(saveData.PlatformType);
						}
						catch
						{
						}
						value = Parse(JsonSerializationUtility.ToJson(saveData), localId);
					}
				}
				catch (Exception ex)
				{
					Plugin.LogError("run stats: couldn't read " + allRunHistoryName + ": " + ex.Message);
				}
				Cache[allRunHistoryName] = value;
			}
			if (value == null)
			{
				failed++;
				continue;
			}
			value.Rewound = value.Rewound || Rewind.Rewound.Contains(value.StartTime);
			list.Add(value);
		}
		return list;
	}

	public static RunRec? Parse(string json, ulong localId)
	{
		RunRec runRec2;
		using (JsonDocument jsonDocument = JsonDocument.Parse(json))
		{
			JsonElement rootElement = jsonDocument.RootElement;
			RunRec runRec = new RunRec
			{
				StartTime = Long(rootElement, "start_time"),
				Ascension = (int)Long(rootElement, "ascension"),
				Build = Str(rootElement, "build_id"),
				Win = Bool(rootElement, "win"),
				Abandoned = Bool(rootElement, "was_abandoned"),
				RunSeconds = (int)Long(rootElement, "run_time")
			};
			runRec.Date = DateTimeOffset.FromUnixTimeSeconds(runRec.StartTime).LocalDateTime;
			string text = Str(rootElement, "game_mode").ToLowerInvariant();
			bool num = Bool(rootElement, "is_custom_game") || text == "custom";
			runRec2 = runRec;
			string mode = ((!num) ? (text switch
			{
				"daily" => "Daily", 
				"blitz" => "Blitz", 
				"dread" => "Dread", 
				_ => "Standard", 
			}) : "Custom");
			runRec2.Mode = mode;
			string text2 = Str(rootElement, "killed_by_encounter");
			if (text2 == "" || text2.EndsWith("NONE"))
			{
				text2 = Str(rootElement, "killed_by_event");
			}
			runRec.KilledBy = ((runRec.Win || text2.EndsWith("NONE")) ? "" : Pretty(text2));
			if (!rootElement.TryGetProperty("players", out var value) || value.GetArrayLength() == 0)
			{
				runRec2 = null;
			}
			else
			{
				runRec.Players = value.GetArrayLength();
				JsonElement e = value[0];
				foreach (JsonElement item3 in value.EnumerateArray())
				{
					if (localId != 0L && item3.TryGetProperty("id", out var value2) && value2.ValueKind == JsonValueKind.Number && value2.GetUInt64() == localId)
					{
						e = item3;
						break;
					}
				}
				JsonElement value3;
				ulong num2 = ((e.TryGetProperty("id", out value3) && value3.ValueKind == JsonValueKind.Number) ? value3.GetUInt64() : 0);
				runRec.Character = CharKey(Str(e, "character"));
				if (e.TryGetProperty("deck", out var value4))
				{
					foreach (JsonElement item4 in value4.EnumerateArray())
					{
						runRec.Deck.Add(Str(item4, "id"));
					}
				}
				if (e.TryGetProperty("relics", out var value5))
				{
					foreach (JsonElement item5 in value5.EnumerateArray())
					{
						runRec.Relics.Add(Str(item5, "id"));
					}
				}
				if (rootElement.TryGetProperty("map_point_history", out var value6))
				{
					foreach (JsonElement item6 in value6.EnumerateArray())
					{
						foreach (JsonElement item7 in item6.EnumerateArray())
						{
							runRec.Floors++;
							JsonElement? jsonElement = null;
							if (item7.TryGetProperty("player_stats", out var value7))
							{
								foreach (JsonElement item8 in value7.EnumerateArray())
								{
									JsonElement valueOrDefault = jsonElement.GetValueOrDefault();
									if (!jsonElement.HasValue)
									{
										valueOrDefault = item8;
										jsonElement = valueOrDefault;
									}
									if (num2 != 0L && item8.TryGetProperty("player_id", out var value8) && value8.ValueKind == JsonValueKind.Number && value8.GetUInt64() == num2)
									{
										jsonElement = item8;
										break;
									}
								}
							}
							Str(item7, "map_point_type");
							if (item7.TryGetProperty("rooms", out var value9))
							{
								foreach (JsonElement item9 in value9.EnumerateArray())
								{
									string text3 = Str(item9, "room_type");
									bool flag;
									switch (text3)
									{
									case "monster":
									case "elite":
									case "boss":
										flag = true;
										break;
									default:
										flag = false;
										break;
									}
									if (flag)
									{
										List<(string Encounter, string Type, int Damage)> fights = runRec.Fights;
										string item = Str(item9, "model_id");
										int item2;
										if (jsonElement.HasValue)
										{
											JsonElement valueOrDefault2 = jsonElement.GetValueOrDefault();
											item2 = (int)Long(valueOrDefault2, "damage_taken");
										}
										else
										{
											item2 = 0;
										}
										fights.Add((item, text3, item2));
									}
								}
							}
							if (!jsonElement.HasValue || !jsonElement.GetValueOrDefault().TryGetProperty("card_choices", out var value10))
							{
								continue;
							}
							foreach (JsonElement item10 in value10.EnumerateArray())
							{
								JsonElement value11;
								string text4 = ((!item10.TryGetProperty("card", out value11)) ? "" : ((value11.ValueKind == JsonValueKind.Object) ? Str(value11, "id") : (value11.GetString() ?? "")));
								if (text4 != "")
								{
									runRec.Offers.Add((text4, Bool(item10, "was_picked")));
								}
							}
						}
					}
				}
				runRec2 = runRec;
			}
		}
		return runRec2;
	}

	public static string CharKey(string id)
	{
		string text;
		if (!id.Contains('.'))
		{
			text = id;
		}
		else
		{
			int num = id.IndexOf('.') + 1;
			text = id.Substring(num, id.Length - num);
		}
		return text.ToLowerInvariant();
	}

	public static string Pretty(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return "";
		}
		if (Loc.Zh)
		{
			string text = Loc.GameName(id);
			if (text != null)
			{
				return text;
			}
		}
		string text2;
		if (!id.Contains('.'))
		{
			text2 = id;
		}
		else
		{
			int num = id.IndexOf('.') + 1;
			text2 = id.Substring(num, id.Length - num);
		}
		string text3 = text2;
		string text4 = string.Join(" ", text3.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(delegate(string w)
		{
			if (w.Length != 0)
			{
				char reference = char.ToUpperInvariant(w[0]);
				return string.Concat(new ReadOnlySpan<char>(ref reference), w.Substring(1, w.Length - 1).ToLowerInvariant());
			}
			return w;
		}));
		if (!Loc.Zh)
		{
			return text4;
		}
		return Loc.T(text4);
	}

	private static string Str(JsonElement e, string k)
	{
		if (e.TryGetProperty(k, out var value))
		{
			return value.ValueKind switch
			{
				JsonValueKind.String => value.GetString() ?? "", 
				JsonValueKind.Number => value.ToString(), 
				_ => "", 
			};
		}
		return "";
	}

	private static long Long(JsonElement e, string k)
	{
		if (!e.TryGetProperty(k, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var value2))
		{
			return 0L;
		}
		return value2;
	}

	private static bool Bool(JsonElement e, string k)
	{
		if (e.TryGetProperty(k, out var value))
		{
			return value.ValueKind == JsonValueKind.True;
		}
		return false;
	}
}
