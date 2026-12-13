using Newtonsoft.Json;

namespace HyacineCore.Server.Data.Excel;

[ResourceEntity("PetConfig.json")]
public class PetExcel : ExcelResource
{
    public int PetID { get; set; }
    public int PetItemID { get; set; }
    public int SummonUnitID { get; set; }

    // 4.7 keeps this table's column names obfuscated, so accept the obfuscated spellings too.
    [JsonProperty("PBLDLDIEFNC")]
    private int PetIDObfuscated
    {
        set => PetID = value;
    }

    [JsonProperty("HHDHIDNHCBI")]
    private int PetItemIDObfuscated
    {
        set => PetItemID = value;
    }

    [JsonProperty("FNBGMDDOHEA")]
    private int SummonUnitIDObfuscated
    {
        set => SummonUnitID = value;
    }

    public override int GetId()
    {
        return PetID;
    }

    public override void Loaded()
    {
        GameData.PetData.TryAdd(PetID, this);
    }
}