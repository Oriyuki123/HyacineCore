using HyacineCore.Server.Enums.Avatar;
using HyacineCore.Server.Enums.Item;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace HyacineCore.Server.Data.Excel;

[ResourceEntity("UpgradeAvatarSubRelic.json")]
public class UpgradeAvatarSubRelicExcel : ExcelResource
{
    [JsonProperty("FAONKFODAHF")]
    public uint RelicLevel { get; set; }

    [JsonProperty("AMAPBCEEKFP")]
    [JsonConverter(typeof(StringEnumConverter))]
    public UpgradeAvatarSubRelicTypeEnum SubType { get; set; }

    [JsonProperty("GMNJOHLBFDA")]
    [JsonConverter(typeof(StringEnumConverter))]
    public RarityEnum Rarity { get; set; }


    [JsonProperty("EMLJEDBDDDM")]
    [JsonConverter(typeof(StringEnumConverter))]
    public RelicTypeEnum Type { get; set; }

    [JsonProperty("HHBEAPOCLPC")]
    public List<UpgradeAvatarSubAffixInfo> SubAffixes { get; set; } = [];

    public override int GetId()
    {
        return (int)SubType;
    }

    public override void Loaded()
    {
        GameData.UpgradeAvatarSubRelicData.TryAdd(SubType, []);
        GameData.UpgradeAvatarSubRelicData[SubType].TryAdd(Rarity, []);
        GameData.UpgradeAvatarSubRelicData[SubType][Rarity].TryAdd(RelicLevel, []);
        GameData.UpgradeAvatarSubRelicData[SubType][Rarity][RelicLevel].TryAdd(Type, this);
    }
}

public class UpgradeAvatarSubAffixInfo
{
    [JsonProperty("EAFFHGKLALP")]
    public uint AffixCount { get; set; }

    [JsonProperty("FODBMMCKAEN")]
    [JsonConverter(typeof(StringEnumConverter))]
    public AvatarPropertyTypeEnum AffixProperty { get; set; }
}