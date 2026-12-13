using HyacineCore.Server.Internationalization;
using HyacineCore.Server.Util;

namespace HyacineCore.Server.Command.Command.Cmd;

/// <summary>
///     Inspect / reload the version-overlay watermark without restarting the server.
///     The text lives in <c>Config/ServerConfig.json</c> → <c>ServerOption.Watermark</c>.
/// </summary>
[CommandInfo("watermark", "Game.Command.Watermark.Desc",
    "/watermark | /watermark reload", permission: "command.watermark")]
public class CommandWatermark : ICommand
{
    [CommandMethod("reload")]
    public async ValueTask Reload(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        ConfigManager.LoadConfig();
        await player.SendWatermarkAsync();
        await arg.SendMsg("Watermark config reloaded and pushed to the client.");
        await ShowStatus(arg, player);
    }

    [CommandDefault]
    public async ValueTask Default(CommandArg arg)
    {
        var player = arg.Target?.Player;
        if (player == null)
        {
            await arg.SendMsg(I18NManager.Translate("Game.Command.Notice.PlayerNotFound"));
            return;
        }

        await ShowStatus(arg, player);
    }

    private static async ValueTask ShowStatus(CommandArg arg,
        HyacineCore.Server.GameServer.Game.Player.PlayerInstance player)
    {
        var option = ConfigManager.Config.ServerOption.Watermark;
        if (option == null)
        {
            await arg.SendMsg("Watermark section is missing from Config/ServerConfig.json.");
            return;
        }

        var name = string.IsNullOrWhiteSpace(player.Data.Name) ? "（未命名）" : player.Data.Name;
        var line1 = (string.IsNullOrWhiteSpace(option.Line1) ? "{nickname} · UID:{uid}" : option.Line1)
            .Replace("{nickname}", name).Replace("{uid}", player.Uid.ToString());
        var line2 = (string.IsNullOrWhiteSpace(option.Line2) ? "{serverName} | {version}" : option.Line2)
            .Replace("{serverName}", ConfigManager.Config.GameServer.GameServerName)
            .Replace("{version}", "WIN" + GameConstants.GAME_VERSION)
            .Replace("{serverId}", ConfigManager.Config.GameServer.GameServerId.ToString());

        await arg.SendMsg($"Enabled: {option.Enabled}, FontSize: {option.FontSize}, Gradient: {option.Gradient}\n" +
                          $"模板 Line1: {option.Line1}\n模板 Line2: {option.Line2}\n" +
                          "当前渲染：\n" + line1 + "\n" + line2 + "\n" +
                          "（改 Config/ServerConfig.json 后 /watermark reload 即可生效）");
    }
}