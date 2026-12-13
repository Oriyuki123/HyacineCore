using HyacineCore.Server.Database;
using HyacineCore.Server.Internationalization;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.Command.Command.Cmd;

/// <summary>
///     Pins one account to a fixed date so daily / activity resets can be tested without waiting.
///     The client learns the faked time from PlayerLoginScRsp and PlayerHeartBeatScRsp, so a
///     reconnect is required for it to take effect (the command kicks the player on purpose).
/// </summary>
[CommandInfo("faketime", "Game.Command.Faketime.Desc", "/faketime <yyyy-MM-dd>|off", permission: "command.faketime")]
public class CommandFaketime : ICommand
{
    [CommandMethod("off")]
    public async ValueTask Disable(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        if (player.Data.FakeTimeDate == 0)
        {
            await arg.SendMsg("Fake time is already off.");
            return;
        }

        player.Data.FakeTimeDate = 0;
        DatabaseHelper.ToSaveUidList.SafeAdd(player.Uid);

        await arg.SendMsg("Fake time disabled. Reconnect to pick up the real clock.");
        await KickAsync(arg);
    }

    [CommandDefault]
    public async ValueTask SetFakeTime(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        if (arg.Args.Count == 0)
        {
            await arg.SendMsg(ServerTimeProvider.TryGetDate(player.Data.FakeTimeDate, out var current)
                ? $"Fake time: {current:yyyy-MM-dd}"
                : "Fake time is off (using the real clock).");
            return;
        }

        if (!ServerTimeProvider.TryParseDateInput(arg.Raw, out var dateStamp) ||
            !ServerTimeProvider.TryGetDate(dateStamp, out var date))
        {
            await arg.SendMsg("Usage: /faketime <yyyy-MM-dd> | /faketime off");
            return;
        }

        player.Data.FakeTimeDate = dateStamp;
        DatabaseHelper.ToSaveUidList.SafeAdd(player.Uid);

        await arg.SendMsg($"Fake time set to {date:yyyy-MM-dd}. Reconnect to apply.");
        await KickAsync(arg);
    }

    private static async ValueTask KickAsync(CommandArg arg)
    {
        if (arg.Target == null) return;
        await arg.Target.SendPacket(new HyacineCore.Server.GameServer.Server.Packet.Send.Player.PacketPlayerKickOutScNotify());
        arg.Target.Stop();
    }
}