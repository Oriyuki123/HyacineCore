using System.Diagnostics;
using HyacineCore.Server.Data;
using HyacineCore.Server.Util;

// Probes the lazy floor loader against the real 4.7 RuntimeFloor data.
var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
Directory.SetCurrentDirectory(root);
ConfigManager.LoadConfig();

foreach (var (plane, floor) in new[] { (10000, 10000000), (10001, 10001001), (20000, 20000001) })
{
    var sw = Stopwatch.StartNew();
    var info = ResourceManager.EnsureFloorLoaded(plane, floor);
    sw.Stop();
    if (info == null)
    {
        Console.WriteLine($"P{plane}_F{floor}: NOT FOUND ({sw.ElapsedMilliseconds}ms)");
        continue;
    }

    var anchors = info.Groups.Values.Sum(g => g.AnchorList.Count);
    Console.WriteLine($"P{plane}_F{floor}: {sw.ElapsedMilliseconds}ms groups={info.Groups.Count} " +
                      $"anchors={anchors} startGroup={info.StartGroupID} startAnchor={info.StartAnchorID} " +
                      $"teleports={info.CachedTeleports.Count}");
    var anchor = info.GetAnchorInfo(info.StartGroupID, info.StartAnchorID);
    Console.WriteLine($"   spawn anchor: {(anchor == null ? "NULL" : $"({anchor.PosX:F1},{anchor.PosY:F1},{anchor.PosZ:F1})")}");
}

var second = Stopwatch.StartNew();
ResourceManager.EnsureFloorLoaded(201, 20101);
Console.WriteLine($"cached reload: {second.ElapsedMilliseconds}ms, floors in memory={GameData.FloorInfoData.Count}");
