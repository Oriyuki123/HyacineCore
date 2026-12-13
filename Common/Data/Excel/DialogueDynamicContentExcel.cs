namespace HyacineCore.Server.Data.Excel;

[ResourceEntity("DialogueDynamicContent.json", OptionalFileNames = "DialogueDynamicContent.json")]
public class DialogueDynamicContentExcel : ExcelResource
{
    public int DynamicContentID { get; set; }
    public int ArgID { get; set; }
    public int DynamicParamType { get; set; }
    public List<int> DynamicParamList { get; set; } = [];

    public override int GetId()
    {
        return DynamicContentID;
    }

    public override void Loaded()
    {
        if (GameData.DialogueDynamicContentData.TryGetValue(DynamicContentID, out var value))
            value.Add(ArgID, this);
        else
            GameData.DialogueDynamicContentData.Add(DynamicContentID,
                new Dictionary<int, DialogueDynamicContentExcel> { { ArgID, this } });
    }
}
