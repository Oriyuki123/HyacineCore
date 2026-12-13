using HyacineCore.Server.Data;
using HyacineCore.Server.GameServer.Server.Packet.Send.ChallengePeak;
using HyacineCore.Server.Internationalization;

namespace HyacineCore.Server.Command.Command.Cmd;

/// <summary>
///     Switch the peak (末日幻影 / 峰值挑战) group the player sees. Handy when the client is stuck on
///     a group the server no longer has data for. <c>/peak 0</c> resets to "pick automatically".
/// </summary>
[CommandInfo("peak", "Game.Command.Peak.Desc", "/peak <groupId>|0", permission: "command.peak")]
public class CommandPeak : ICommand
{
    [CommandDefault]
    public async ValueTask Default(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        var manager = player.ChallengePeakManager;
        if (manager == null)
        {
            await arg.SendMsg("Challenge peak manager is not available.");
            return;
        }

        if (arg.Args.Count < 1 || !int.TryParse(arg.Args[0], out var groupId))
        {
            await arg.SendMsg(
                $"Usage: /peak <groupId> | /peak 0\nCurrent group: {manager.GetSelectedGroupId()}");
            return;
        }

        if (!manager.TrySetCurrentGroupId(groupId))
        {
            var available = string.Join(", ",
                GameData.ChallengePeakGroupConfigData.Keys.OrderBy(x => x).Take(20));
            await arg.SendMsg($"Group {groupId} does not exist. Available: {(string.IsNullOrEmpty(available) ? "-" : available)}");
            return;
        }

        var currentGroupId = manager.GetSelectedGroupId();
        await arg.Target!.SendPacket(new PacketGetChallengePeakDataScRsp(player));
        await arg.Target.SendPacket(new PacketChallengePeakGroupDataUpdateScNotify(manager.BuildGroup(currentGroupId)));

        await arg.SendMsg(groupId == 0
            ? $"Peak group reset, now showing {currentGroupId}."
            : $"Peak group switched to {groupId}.");
    }
}