using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace Spirewise;

public static class Rewind
{
	public sealed class Snapshot
	{
		public string Path = "";

		public int Floor;

		public int Act;

		public string Room = "";

		public bool AfterRoom;

		public DateTime SavedAt;
	}

	public sealed class RunSnapshots
	{
		public long StartTime;

		public string Character = "";

		public int Ascension;

		public string Build = "";

		public List<Snapshot> Snapshots = new List<Snapshot>();
	}

	private sealed class Meta
	{
		public long StartTime { get; set; }

		public string Character { get; set; } = "";


		public int Ascension { get; set; }

		public string Build { get; set; } = "";

	}

	private const int KeepRuns = 5;

	private const int KeepPerRun = 120;

	private static readonly object Gate = new object();

	private static byte[]? _lastBytes;

	private static readonly FieldInfo? RunSaveManagerField = AccessTools.Field(typeof(SaveManager), "_runSaveManager");

	private static HashSet<long>? _rewound;

	public static string Root => Path.Combine(OS.GetUserDataDir(), "SpireWise", "rewind");

	private static string RewoundListPath => Path.Combine(OS.GetUserDataDir(), "SpireWise", "rewound_runs.json");

	private static string? GameBuild => ReleaseInfoManager.Instance.ReleaseInfo?.Version;

	public static HashSet<long> Rewound
	{
		get
		{
			if (_rewound != null)
			{
				return _rewound;
			}
			try
			{
				_rewound = (File.Exists(RewoundListPath) ? JsonSerializer.Deserialize<HashSet<long>>(File.ReadAllText(RewoundListPath)) : null);
			}
			catch
			{
				_rewound = null;
			}
			return _rewound ?? (_rewound = new HashSet<long>());
		}
	}

	public static void SaveRunPrefix(SerializableRun save, bool isMultiplayer)
	{
		try
		{
			if (!isMultiplayer && save != null && !save.DailyTime.HasValue && Settings.Current.Rewind)
			{
				byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(save, JsonSerializationUtility.GetTypeInfo<SerializableRun>());
				int floor = save.MapPointHistory?.Sum((List<MapPointHistoryEntry> a) => a.Count) ?? 0;
				MapPointHistoryEntry mapPointHistoryEntry = save.MapPointHistory?.LastOrDefault((List<MapPointHistoryEntry> a) => a.Count > 0)?.LastOrDefault();
				Meta meta = new Meta
				{
					StartTime = save.StartTime,
					Character = (save.Players?.FirstOrDefault()?.CharacterId?.ToString() ?? ""),
					Ascension = save.Ascension,
					Build = (GameBuild ?? "")
				};
				string room = mapPointHistoryEntry?.MapPointType.ToString() ?? "start";
				bool after = save.PreFinishedRoom != null;
				int act = save.CurrentActIndex + 1;
				Task.Run(delegate
				{
					Write(meta, bytes, floor, act, room, after);
				});
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("rewind snapshot failed: " + ex.Message);
		}
	}

	private static void Write(Meta meta, byte[] bytes, int floor, int act, string room, bool after)
	{
		try
		{
			lock (Gate)
			{
				if (_lastBytes == null || !_lastBytes.AsSpan().SequenceEqual(bytes))
				{
					_lastBytes = bytes;
					string text = Path.Combine(Root, meta.StartTime.ToString());
					Directory.CreateDirectory(text);
					string path = Path.Combine(text, "run.json");
					if (!File.Exists(path))
					{
						File.WriteAllText(path, JsonSerializer.Serialize(meta));
					}
					int value = Directory.GetFiles(text, "*.save").Length + 1;
					string path2 = $"{value:D4}_a{act}_f{floor:D2}_{Clean(room)}_{(after ? "after" : "start")}.save";
					File.WriteAllBytes(Path.Combine(text, path2), bytes);
					Prune(text);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.LogError("rewind snapshot write failed: " + ex.Message);
		}
	}

	private static string Clean(string s)
	{
		return new string(s.Where(char.IsLetterOrDigit).ToArray());
	}

	private static void Prune(string currentDir)
	{
		List<string> list = (from f in Directory.GetFiles(currentDir, "*.save")
			orderby f
			select f).ToList();
		foreach (string item in list.Take(Math.Max(0, list.Count - 120)))
		{
			File.Delete(item);
		}
		long result;
		foreach (string item2 in (from d in Directory.GetDirectories(Root)
			orderby (!long.TryParse(Path.GetFileName(d), out result)) ? 0 : result descending
			select d).ToList().Skip(5))
		{
			Directory.Delete(item2, recursive: true);
		}
	}

	public static List<RunSnapshots> List()
	{
		List<RunSnapshots> list = new List<RunSnapshots>();
		if (!Directory.Exists(Root))
		{
			return list;
		}
		string[] directories = Directory.GetDirectories(Root);
		foreach (string text in directories)
		{
			try
			{
				Meta meta = JsonSerializer.Deserialize<Meta>(File.ReadAllText(Path.Combine(text, "run.json")));
				if (meta == null)
				{
					continue;
				}
				RunSnapshots runSnapshots = new RunSnapshots
				{
					StartTime = meta.StartTime,
					Character = meta.Character,
					Ascension = meta.Ascension,
					Build = meta.Build
				};
				foreach (string item in from f in Directory.GetFiles(text, "*.save")
					orderby f descending
					select f)
				{
					string[] p = Path.GetFileNameWithoutExtension(item).Split('_');
					if (p.Length >= 5 && !runSnapshots.Snapshots.Any((Snapshot x) => x.Act == (int.TryParse(p[1].TrimStart('a'), out var result3) ? result3 : 0) && x.Floor == (int.TryParse(p[2].TrimStart('f'), out var result4) ? result4 : 0) && x.Room == p[3] && x.AfterRoom == (p[4] == "after")))
					{
						runSnapshots.Snapshots.Add(new Snapshot
						{
							Path = item,
							Act = (int.TryParse(p[1].TrimStart('a'), out var result) ? result : 0),
							Floor = (int.TryParse(p[2].TrimStart('f'), out var result2) ? result2 : 0),
							Room = p[3],
							AfterRoom = (p[4] == "after"),
							SavedAt = File.GetLastWriteTime(item)
						});
					}
				}
				if (runSnapshots.Snapshots.Count > 0)
				{
					list.Add(runSnapshots);
				}
			}
			catch (Exception ex)
			{
				Plugin.LogError("rewind: skipping " + text + ": " + ex.Message);
			}
		}
		return list.OrderByDescending((RunSnapshots r) => r.StartTime).ToList();
	}

	public static async Task<string?> Restore(RunSnapshots run, Snapshot snap)
	{
		try
		{
			if (!string.IsNullOrEmpty(run.Build) && GameBuild != null && run.Build != GameBuild)
			{
				return Loc.F("This snapshot is from game {0}; you're on {1}. Saves don't carry across versions.", run.Build, GameBuild);
			}
			SaveManager instance = SaveManager.Instance;
			if (instance.HasRunSave)
			{
				ReadSaveResult<SerializableRun> readSaveResult = instance.LoadRunSave();
				if (readSaveResult.Success && readSaveResult.SaveData != null && readSaveResult.SaveData.StartTime != run.StartTime)
				{
					return Loc.T("You have a different run in progress. Finish or abandon it first, so it isn't overwritten.");
				}
			}
			SerializableRun serializableRun = JsonSerializer.Deserialize(File.ReadAllBytes(snap.Path), JsonSerializationUtility.GetTypeInfo<SerializableRun>());
			if (serializableRun == null)
			{
				return Loc.T("That snapshot couldn't be read.");
			}
			serializableRun.NumReloads++;
			MarkRewound(run.StartTime);
			if (!(RunSaveManagerField?.GetValue(instance) is RunSaveManager runSaveManager))
			{
				return Loc.T("The game's save system changed; Rewind can't write saves.");
			}
			lock (Gate)
			{
				_lastBytes = null;
			}
			await runSaveManager.SaveRun(serializableRun, isMultiplayer: false);
			Plugin.Log($"rewind: restored run {run.StartTime} to act {snap.Act} floor {snap.Floor} ({snap.Room}, {(snap.AfterRoom ? "after" : "start")})");
			return null;
		}
		catch (Exception ex)
		{
			Plugin.LogError($"rewind restore failed: {ex}");
			return Loc.T("Restore failed: ") + ex.Message;
		}
	}

	private static void MarkRewound(long startTime)
	{
		if (Rewound.Add(startTime))
		{
			Directory.CreateDirectory(Path.GetDirectoryName(RewoundListPath));
			File.WriteAllText(RewoundListPath, JsonSerializer.Serialize(Rewound));
		}
	}

	public static void SaveRunHistoryPrefix(RunHistory history)
	{
		try
		{
			if (history == null || !Rewound.Contains(history.StartTime))
			{
				return;
			}
			Type type = history.GetType();
			PropertyInfo property = type.GetProperty("IsCustomGame");
			if (property != null && property.CanWrite)
			{
				property.SetValue(history, true);
			}
			else
			{
				PropertyInfo property2 = type.GetProperty("GameMode");
				if ((object)property2 != null && property2.CanWrite && Enum.TryParse(property2.PropertyType, "Custom", out object result))
				{
					property2.SetValue(history, result);
				}
			}
			Plugin.Log($"rewind: run {history.StartTime} was rewound, saved to history as a custom run");
		}
		catch (Exception ex)
		{
			Plugin.LogError("rewind: couldn't mark history: " + ex.Message);
		}
	}
}
