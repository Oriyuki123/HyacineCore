using HyacineCore.Server.Enums.Avatar;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace HyacineCore.Server.Data.Excel;

[ResourceEntity("UpgradeAvatarEquipment.json")]
public class UpgradeAvatarEquipmentExcel : ExcelResource
{
    [JsonProperty("NBFOFKGNNIO")] public uint EquipmentId { get; set; }

    [JsonProperty("LKLNGCCIMEM")]
    [JsonConverter(typeof(StringEnumConverter))]
    public AvatarBaseTypeEnum BaseType { get; set; }

    public override int GetId()
    {
        return (int)BaseType;
    }

    public override void Loaded()
    {
        GameData.UpgradeAvatarEquipmentData.TryAdd(BaseType, this);
    }
}