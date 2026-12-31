using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;

namespace Spirewise;

/// <summary>Dread card-reward correction (pipeline/model_blitz_cards.py on Dread runs): added to the standard pick effect, like Blitz.</summary>
public static class DreadCards
{
	private sealed class FileData
	{
		public Dictionary<string, CharData> characters { get; set; } = new Dictionary<string, CharData>();

	}

	private sealed class CharData
	{
		public Dictionary<string, double> d { get; set; } = new Dictionary<string, double>();

	}

	private static Dictionary<string, CharData>? _chars;

	private static bool _loaded;

	public static IReadOnlyDictionary<string, double>? For(RunContext ctx)
	{
		if (!_loaded)
		{
			_loaded = true;
			try
			{
				string text = ModelStore.FindResource(ctx.DataVersion, "dread_cards_adj.json.gz");
				if (text != null)
				{
					using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(text);
					using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
					_chars = JsonSerializer.Deserialize<FileData>(utf8Json)?.characters;
				}
			}
			catch (Exception ex)
			{
				Plugin.LogError("Dread card data: " + ex.GetType().Name + ": " + ex.Message);
			}
		}
		if (_chars == null || !_chars.TryGetValue(ctx.CharKey, out CharData value))
		{
			return null;
		}
		return value.d;
	}
}
