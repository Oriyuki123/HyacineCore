using SqlSugar;

namespace HyacineCore.Server.Database.Gacha;

[SugarTable("Gacha")]
public class GachaData : BaseDatabaseDataHelper
{
    [SugarColumn(IsJson = true)] public List<GachaInfo> GachaHistory { get; set; } = [];

    public bool LastAvatarGachaFailed { get; set; } = false;
    public bool LastWeaponGachaFailed { get; set; } = false;
    public int LastGachaFailedCount { get; set; } = 0;
    public int LastGachaPurpleFailedCount { get; set; } = 0;
    [SugarColumn(IsJson = true)] public List<int> GachaDecideOrder { get; set; } = [];

    /// <summary>/gachaitem 指定的必出物品队列：卡池 Id -> 依次出这些物品，出完恢复随机。</summary>
    [SugarColumn(IsJson = true)] public Dictionary<int, List<int>> ForcedGachaItems { get; set; } = new();
}

public class GachaInfo
{
    public int GachaId { get; set; }
    public long Time { get; set; }
    public int ItemId { get; set; }
}