using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Spirewise;

public static class EventStore
{
	private static readonly Dictionary<string, EventData?> Cache = new Dictionary<string, EventData>();

	public static EventData? Get(string version)
	{
		string version2 = version;
		if (Cache.TryGetValue(version2, out EventData value))
		{
			return value;
		}
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		List<string> source = (from n in executingAssembly.GetManifestResourceNames()
			select n.Replace('\\', '/') into n
			where n.EndsWith("/events.json.gz")
			select n).ToList();
		string pick = source.FirstOrDefault((string n) => n == version2 + "/events.json.gz") ?? source.OrderByDescending((string n) => n).FirstOrDefault();
		value = null;
		if (pick != null)
		{
			string name = executingAssembly.GetManifestResourceNames().First((string n) => n.Replace('\\', '/') == pick);
			using Stream stream = executingAssembly.GetManifestResourceStream(name);
			using GZipStream utf8Json = new GZipStream(stream, CompressionMode.Decompress);
			value = JsonSerializer.Deserialize<EventData>(utf8Json);
		}
		return Cache[version2] = value;
	}
}
