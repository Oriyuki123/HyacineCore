using System.Reflection;
using HyacineCore.Server.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// Lints Resource/ExcelOutput against the compiled Excel classes and reports *every*
// enum value that the server cannot parse (the normal loader stops at the first one per file).
var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var excelDir = Path.Combine(root, "Resources", "ExcelOutput");

var failures = new SortedDictionary<string, int>(StringComparer.Ordinal);
var dupes = new List<string>();

var settings = new JsonSerializerSettings();
settings.Error += (_, e) =>
{
    var msg = e.ErrorContext.Error.Message.Replace("\r", " ").Replace("\n", " ");
    var line = e.ErrorContext.Path + " | " + msg;
    failures[line] = failures.TryGetValue(line, out var c) ? c + 1 : 1;
    e.ErrorContext.Handled = true;
};

var asm = Assembly.Load("Common");
var types = asm.GetTypes().Where(t => t.IsSubclassOf(typeof(ExcelResource))).ToArray();
Console.WriteLine($"excel classes: {types.Length}");

foreach (var cls in types)
{
    var attr = (ResourceEntity?)Attribute.GetCustomAttribute(cls, typeof(ResourceEntity));
    if (attr == null) continue;
    foreach (var fileName in attr.FileName)
    {
        var path = Path.Combine(excelDir, fileName);
        if (!File.Exists(path))
        {
            if (!attr.IsOptional(fileName)) Console.WriteLine($"  MISSING {fileName}");
            continue;
        }

        var json = File.ReadAllText(path);
        try
        {
            var token = JToken.Parse(json);
            var items = token is JArray arr ? arr : token is JObject o ? o.Properties().Select(p => p.Value) : [];
            foreach (var item in items)
                try
                {
                    _ = JsonConvert.DeserializeObject(item.ToString(), cls, settings);
                }
                catch (Exception e)
                {
                    dupes.Add($"{fileName}: {e.Message}");
                }
        }
        catch (Exception e)
        {
            Console.WriteLine($"  PARSE-FAIL {fileName}: {e.Message}");
        }
    }
}

Console.WriteLine($"enum/convert issues: {failures.Count}");
foreach (var (k, v) in failures) Console.WriteLine($"  [{v}] {k}");
Console.WriteLine($"hard exceptions: {dupes.Count}");
foreach (var d in dupes.Distinct().Take(50)) Console.WriteLine("  " + d);
