namespace HyacineCore.Server.Enums;

public enum GachaTypeEnum
{
    Unknown = 0,
    Newbie = 1,
    Normal = 2,
    AvatarUp = 11,
    WeaponUp = 12,
    // 4.7 members ported from the reference repo
    CollaborationAvatarUp = 5,
    CollaborationWeaponUp = 6,
}

public static class GachaTypeEnumExtensions
{
    public static int GetCostItemId(this GachaTypeEnum type)
    {
        return type switch
        {
            GachaTypeEnum.Newbie or GachaTypeEnum.Normal => 101,
            GachaTypeEnum.AvatarUp or GachaTypeEnum.WeaponUp => 102,
            _ => 0
        };
    }
}