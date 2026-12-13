using System.Diagnostics;
using System.Reflection;
using HyacineCore.Server.Data;
using HyacineCore.Server.Internationalization;
using HyacineCore.Server.Util;

// Builds Config/Resource.cache from Resources/ with EVERY table populated,
// including the ones the normal startup path loads lazily (FloorInfoData).
// Run from the folder that contains Config/ and Resources/.

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
Directory.SetCurrentDirectory(root);
Console.WriteLine($"[CacheBuilder] working dir: {Directory.GetCurrentDirectory()}");

var sw = Stopwatch.StartNew();

ConfigManager.LoadConfig();
Directory.CreateDirectory(ConfigManager.Config.Path.GameDataPath);
Directory.CreateDirectory(ConfigManager.Config.Path.KeyPath);
Directory.CreateDirectory(Path.Combine(ConfigManager.Config.Path.ConfigPath, "Json"));
I18NManager.LoadLanguage();
Console.WriteLine($"[CacheBuilder] config + language loaded in {sw.Elapsed.TotalSeconds:F1}s");

ResourceManager.LoadGameData();
Console.WriteLine($"[CacheBuilder] excel + config data loaded in {sw.Elapsed.TotalSeconds:F1}s");

// Everything in the cache: floors are normally lazy, load them all before saving.
ResourceManager.LoadFloorInfo();
Console.WriteLine($"[CacheBuilder] floor data loaded in {sw.Elapsed.TotalSeconds:F1}s " +
                  $"(floors: {GameData.FloorInfoData.Count})");

ResourceCache.SaveCache().Wait();
Console.WriteLine($"[CacheBuilder] cache saved in {sw.Elapsed.TotalSeconds:F1}s -> {ResourceCache.CachePath}");

// Report what went into the cache, so an empty table cannot slip through unnoticed.
var props = typeof(GameData).GetProperties(BindingFlags.Public | BindingFlags.Static)
    .Select(p => (p.Name, Value: p.GetValue(null)))
    .Where(x => x.Value != null)
    .Select(x => (x.Name, Count: x.Value is System.Collections.ICollection c ? c.Count : -1))
    .OrderBy(x => x.Name)
    .ToList();

Console.WriteLine($"[CacheBuilder] properties: {props.Count}, total entries: {props.Sum(p => Math.Max(p.Count, 0))}");
var empty = props.Where(p => p.Count == 0).ToList();
Console.WriteLine(empty.Count == 0
    ? "[CacheBuilder] no empty table"
    : "[CacheBuilder] EMPTY: " + string.Join(", ", empty.Select(e => e.Name)));
foreach (var (name, count) in props.Where(p => p.Count >= 0 && p.Count < 5))
    Console.WriteLine($"    small: {name} = {count}");