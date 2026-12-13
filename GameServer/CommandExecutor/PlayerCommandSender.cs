using HyacineCore.Server.Command;
using HyacineCore.Server.Database;
using HyacineCore.Server.Database.Account;
using HyacineCore.Server.GameServer.Game.Player;
using HyacineCore.Server.GameServer.Server.Packet.Send.Chat;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.GameServer.Command;

public class PlayerCommandSender(PlayerInstance player) : ICommandSender
{
    public PlayerInstance Player = player;

    public async ValueTask SendMsg(string msg)
    {
        await Player.SendPacket(new PacketRevcMsgScNotify((uint)Player.Uid,
            (uint)ConfigManager.Config.ServerOption.ServerProfile.Uid, msg.Replace("\n", "    ")));
    }

    public bool HasPermission(string permission)
    {
        // 空权限 = 所有玩家都能用
        if (string.IsNullOrEmpty(permission)) return true;

        var account = DatabaseHelper.Instance!.GetInstance<AccountData>(Player.Uid)!;
        var permissions = account.Permissions;
        if (string.IsNullOrWhiteSpace(permissions)) return false;

        // Permissions 是逗号分隔串，DefaultPermissions 默认 ["*"]：
        // 支持 "*"（全部）、"command.*"（前缀通配）和精确匹配
        foreach (var granted in permissions.Split(',', StringSplitOptions.RemoveEmptyEntries |
                                                       StringSplitOptions.TrimEntries))
        {
            if (granted == "*") return true;
            if (granted.EndsWith(".*", StringComparison.Ordinal))
            {
                if (permission.StartsWith(granted[..^1], StringComparison.Ordinal)) return true;
            }
            else if (granted == permission)
            {
                return true;
            }
        }

        return false;
    }

    public int GetSender()
    {
        return Player.Uid;
    }
}